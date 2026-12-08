using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PFE.DataMapping.Generator
{
    /// <summary>
    /// Registers every ECS system marked <c>[UpdateSystem]</c> into <c>SystemRegistry</c>.
    /// Once per assembly it emits a <c>RuntimeInitializeOnLoadMethod(SubsystemRegistration)</c>
    /// bootstrap holding one <c>SystemRegistry.Add</c> call per system, so the runtime
    /// never has to scan assemblies with reflection.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class SystemRegistrationGenerator : IIncrementalGenerator
    {
        private const string UPDATE_SYSTEM_ATTRIBUTE = "PFE.Core.ECS.Attributes.UpdateSystemAttribute";
        private const string SYSTEM_INTERFACE = "PFE.Core.ECS.ISystem";
        private const string REGISTRY = "global::PFE.Core.ECS.SystemRegistry";
        private const string UPDATE_STAGE = "global::PFE.Core.ECS.WorldUpdateStage";
        private const string GENERATED_NAMESPACE = "PFE.Core.ECS.Generated";

        // Indexes of the UpdateSystemAttribute constructor parameters: (stage, order)
        private const int STAGE_ARGUMENT = 0;
        private const int ORDER_ARGUMENT = 1;

        // ---- diagnostics ------------------------------------------------------------------

        private const string CATEGORY = "PFE.ECS";

        private static readonly DiagnosticDescriptor NOT_A_SYSTEM_RULE = new(
            id: "PFE101",
            title: "[UpdateSystem] type must implement ISystem",
            messageFormat: "'{0}' is marked [UpdateSystem] but does not implement ISystem",
            category: CATEGORY,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        private static readonly DiagnosticDescriptor NOT_CONSTRUCTIBLE_RULE = new(
            id: "PFE102",
            title: "[UpdateSystem] system must be constructible",
            messageFormat: "'{0}' is marked [UpdateSystem] but is abstract, static or has no public/internal parameterless constructor; the generated bootstrap cannot create it",
            category: CATEGORY,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        private static readonly DiagnosticDescriptor NOT_REACHABLE_RULE = new(
            id: "PFE103",
            title: "[UpdateSystem] system must be a non-generic public or internal type",
            messageFormat: "'{0}' is marked [UpdateSystem] but is generic or not reachable from the generated bootstrap (it and its containing types must be public or internal)",
            category: CATEGORY,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        // ---- model carried between phases (no symbols, so the pipeline can cache it) ------

        private sealed class SystemModel : IEquatable<SystemModel>
        {
            public string FullName;      // global::-qualified type name, null when invalid
            public string Stage;         // emitted WorldUpdateStage expression, e.g. "global::PFE.Core.ECS.WorldUpdateStage.Systems"
            public int Order;
            public DiagnosticDescriptor Error;
            public string DisplayName;
            public Location Location;

            public bool Equals(SystemModel other)
                => other != null
                   && FullName == other.FullName
                   && Stage == other.Stage
                   && Order == other.Order
                   && Error == other.Error
                   && DisplayName == other.DisplayName
                   && Equals(Location, other.Location);

            public override bool Equals(object obj) => Equals(obj as SystemModel);

            public override int GetHashCode()
                => (FullName ?? DisplayName ?? string.Empty).GetHashCode() ^ Order;
        }

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            // Structs (the attribute's own target) and classes, so a wrong target still gets a clear diagnostic
            IncrementalValuesProvider<SystemModel> systems = context.SyntaxProvider.ForAttributeWithMetadataName(
                    UPDATE_SYSTEM_ATTRIBUTE,
                    static (node, _) => node is StructDeclarationSyntax || node is ClassDeclarationSyntax,
                    static (ctx, _) => BuildModel(ctx))
                .Where(static model => model != null);

            IncrementalValueProvider<string> assemblyName = context.CompilationProvider
                .Select(static (compilation, _) => compilation.AssemblyName ?? "Assembly");

            context.RegisterSourceOutput(systems.Collect().Combine(assemblyName),
                static (spc, input) => Emit(spc, input.Left, input.Right));
        }

        private static SystemModel BuildModel(GeneratorAttributeSyntaxContext ctx)
        {
            if (ctx.TargetSymbol is not INamedTypeSymbol type || ctx.Attributes.Length == 0)
                return null;

            var model = new SystemModel
            {
                DisplayName = type.ToDisplayString(),
                Location = ((TypeDeclarationSyntax)ctx.TargetNode).Identifier.GetLocation(),
            };

            if (!type.AllInterfaces.Any(static i => i.ToDisplayString() == SYSTEM_INTERFACE))
            {
                model.Error = NOT_A_SYSTEM_RULE;
                return model;
            }

            if (!IsReachable(type))
            {
                model.Error = NOT_REACHABLE_RULE;
                return model;
            }

            if (!IsConstructible(type))
            {
                model.Error = NOT_CONSTRUCTIBLE_RULE;
                return model;
            }

            AttributeData attribute = ctx.Attributes[0];

            // A broken attribute usage is already a compile error, nothing to add
            if (!TryGetArgument(attribute, STAGE_ARGUMENT, out object stage, out ITypeSymbol stageType) || stage == null)
                return null;

            model.FullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            model.Stage = StageExpression(stage, stageType);
            model.Order = TryGetArgument(attribute, ORDER_ARGUMENT, out object order, out _) && order is int value ? value : 0;
            return model;
        }

        // The value given in the attribute, or the parameter's default value when it was left out
        private static bool TryGetArgument(AttributeData attribute, int index, out object value, out ITypeSymbol type)
        {
            ImmutableArray<TypedConstant> args = attribute.ConstructorArguments;
            if (index < args.Length)
            {
                TypedConstant argument = args[index];
                value = argument.Kind == TypedConstantKind.Error ? null : argument.Value;
                type = argument.Type;
                return argument.Kind != TypedConstantKind.Error;
            }

            IMethodSymbol constructor = attribute.AttributeConstructor;
            if (constructor != null && index < constructor.Parameters.Length && constructor.Parameters[index].HasExplicitDefaultValue)
            {
                value = constructor.Parameters[index].ExplicitDefaultValue;
                type = constructor.Parameters[index].Type;
                return true;
            }

            value = null;
            type = null;
            return false;
        }

        // Prefer the enum member name for readability, fall back to a cast for undeclared values
        private static string StageExpression(object stage, ITypeSymbol stageType)
        {
            if (stageType is INamedTypeSymbol enumType)
            {
                foreach (ISymbol member in enumType.GetMembers())
                {
                    if (member is IFieldSymbol { HasConstantValue: true } field && Equals(field.ConstantValue, stage))
                        return UPDATE_STAGE + "." + field.Name;
                }
            }

            return "(" + UPDATE_STAGE + ")(" + Convert.ToInt64(stage) + ")";
        }

        private static bool IsReachable(INamedTypeSymbol type)
        {
            for (INamedTypeSymbol current = type; current != null; current = current.ContainingType)
            {
                if (current.IsGenericType)
                    return false;

                switch (current.DeclaredAccessibility)
                {
                    case Accessibility.Public:
                    case Accessibility.Internal:
                    case Accessibility.ProtectedOrInternal:
                        break;
                    default:
                        return false;
                }
            }

            return true;
        }

        // A struct always has its default constructor; a class needs an accessible parameterless one
        private static bool IsConstructible(INamedTypeSymbol type)
        {
            if (type.IsStatic || type.IsAbstract)
                return false;

            if (type.IsValueType)
                return true;

            foreach (IMethodSymbol ctor in type.InstanceConstructors)
            {
                if (ctor.Parameters.Length != 0)
                    continue;

                switch (ctor.DeclaredAccessibility)
                {
                    case Accessibility.Public:
                    case Accessibility.Internal:
                    case Accessibility.ProtectedOrInternal:
                        return true;
                }
            }

            return false;
        }

        private static void Emit(SourceProductionContext spc, ImmutableArray<SystemModel> models, string assemblyName)
        {
            foreach (SystemModel model in models)
            {
                if (model.Error != null)
                    spc.ReportDiagnostic(Diagnostic.Create(model.Error, model.Location, model.DisplayName));
            }

            // Partial types can carry the attribute once per declaration: keep one entry per type,
            // sorted so the generated file is stable between compilations
            SystemModel[] valid = models
                .Where(static m => m.Error == null)
                .GroupBy(static m => m.FullName)
                .Select(static g => g.First())
                .OrderBy(static m => m.FullName, StringComparer.Ordinal)
                .ToArray();

            if (valid.Length == 0)
                return;

            // One bootstrap class per assembly, named after it so two assemblies never clash
            string className = "SystemRegistration_" + Sanitize(assemblyName);

            var sb = new StringBuilder();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#nullable disable");
            sb.AppendLine();
            sb.AppendLine("namespace " + GENERATED_NAMESPACE);
            sb.AppendLine("{");
            sb.AppendLine("    internal static class " + className);
            sb.AppendLine("    {");
            sb.AppendLine("        [global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]");
            sb.AppendLine("        private static void Register()");
            sb.AppendLine("        {");

            foreach (SystemModel model in valid)
            {
                sb.Append("            ").Append(REGISTRY).Append(".Add<").Append(model.FullName).Append(">(")
                    .Append(model.Stage).Append(", ").Append(model.Order)
                    .Append(", static () => new ").Append(model.FullName).AppendLine("());");
            }

            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");

            spc.AddSource("SystemRegistration.g.cs", sb.ToString());
        }

        private static string Sanitize(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (char c in name)
                sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString();
        }
    }
}
