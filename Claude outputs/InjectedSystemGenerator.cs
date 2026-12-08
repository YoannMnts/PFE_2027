using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PlayerLoopSystemInjector.Generator
{
    /// <summary>
    /// For every type marked <c>[InjectIn(LoopType.X)]</c>: adds to the type itself a <c>RegisterInjectedSystem()</c>
    /// that creates one instance and registers its method named after each phase (Update, LateUpdate, FixedUpdate).
    /// Being generated inside the type, it can call private methods. Once per assembly, a
    /// <c>RuntimeInitializeOnLoadMethod(SubsystemRegistration)</c> bootstrap calls all of them.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class InjectedSystemGenerator : IIncrementalGenerator
    {
        private const string INJECT_IN_ATTRIBUTE = "PlayerLoopSystemInjector.Attributes.InjectInAttribute";
        private const string REGISTRY = "global::PlayerLoopSystemInjector.Systems.InjectedSystemRegistry";
        private const string LOOP_TYPE = "global::PlayerLoopSystemInjector.Core.LoopType";
        private const string GENERATED_NAMESPACE = "PlayerLoopSystemInjector.Generated";
        private const string REGISTER_METHOD = "RegisterInjectedSystem";

        // Indexes of the InjectInAttribute constructor parameters: (loopType, order)
        private const int LOOP_TYPE_ARGUMENT = 0;
        private const int ORDER_ARGUMENT = 1;

        // ---- diagnostics ------------------------------------------------------------------

        private const string CATEGORY = "PlayerLoopSystemInjector";

        private static readonly DiagnosticDescriptor NOT_PARTIAL_RULE = new(
            id: "PLSI001",
            title: "[InjectIn] type must be partial",
            messageFormat: "'{0}' is marked [InjectIn] but is not partial; the generator adds its registration inside the type",
            category: CATEGORY,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        private static readonly DiagnosticDescriptor NOT_SUPPORTED_RULE = new(
            id: "PLSI002",
            title: "[InjectIn] type must be a non-generic, non-nested, non-static, non-abstract type",
            messageFormat: "'{0}' is marked [InjectIn] but is generic, nested, static or abstract; the generator cannot create it",
            category: CATEGORY,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        private static readonly DiagnosticDescriptor NO_CONSTRUCTOR_RULE = new(
            id: "PLSI003",
            title: "[InjectIn] class needs a parameterless constructor",
            messageFormat: "'{0}' is marked [InjectIn] but has no parameterless constructor",
            category: CATEGORY,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        private static readonly DiagnosticDescriptor MISSING_METHOD_RULE = new(
            id: "PLSI004",
            title: "[InjectIn] phase method missing",
            messageFormat: "'{0}' is marked [InjectIn(LoopType.{1})] but has no instance method 'void {1}(float)'",
            category: CATEGORY,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        private static readonly DiagnosticDescriptor DUPLICATE_PHASE_RULE = new(
            id: "PLSI005",
            title: "Same phase injected twice",
            messageFormat: "'{0}' is marked [InjectIn(LoopType.{1})] more than once",
            category: CATEGORY,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        // ---- model (no symbols, so the pipeline can cache it) ------------------------------

        private sealed class PhaseModel : IEquatable<PhaseModel>
        {
            public string LoopType;      // enum member name, e.g. "Update" (also the method name)
            public int Order;

            public bool Equals(PhaseModel other) => other != null && LoopType == other.LoopType && Order == other.Order;
            public override bool Equals(object obj) => Equals(obj as PhaseModel);
            public override int GetHashCode() => (LoopType ?? string.Empty).GetHashCode() ^ Order;
        }

        private sealed class DiagnosticModel : IEquatable<DiagnosticModel>
        {
            public DiagnosticDescriptor Descriptor;
            public Location Location;
            public string[] Arguments;

            public bool Equals(DiagnosticModel other)
                => other != null && Descriptor == other.Descriptor && Equals(Location, other.Location)
                   && Arguments.SequenceEqual(other.Arguments);
            public override bool Equals(object obj) => Equals(obj as DiagnosticModel);
            public override int GetHashCode() => Descriptor.Id.GetHashCode();
        }

        private sealed class TypeModel : IEquatable<TypeModel>
        {
            public string FullName;          // global::-qualified, null when invalid
            public string Namespace;         // null = global namespace
            public string Name;
            public string Keyword;           // "partial struct", "partial class"...
            public PhaseModel[] Phases = Array.Empty<PhaseModel>();
            public DiagnosticModel[] Diagnostics = Array.Empty<DiagnosticModel>();

            public bool Equals(TypeModel other)
                => other != null && FullName == other.FullName && Namespace == other.Namespace && Name == other.Name
                   && Keyword == other.Keyword && Phases.SequenceEqual(other.Phases) && Diagnostics.SequenceEqual(other.Diagnostics);
            public override bool Equals(object obj) => Equals(obj as TypeModel);
            public override int GetHashCode() => (FullName ?? Name ?? string.Empty).GetHashCode();
        }

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<TypeModel> types = context.SyntaxProvider.ForAttributeWithMetadataName(
                    INJECT_IN_ATTRIBUTE,
                    static (node, _) => node is StructDeclarationSyntax || node is ClassDeclarationSyntax,
                    static (ctx, _) => BuildModel(ctx))
                .Where(static model => model != null);

            IncrementalValueProvider<string> assemblyName = context.CompilationProvider
                .Select(static (compilation, _) => compilation.AssemblyName ?? "Assembly");

            context.RegisterSourceOutput(types.Collect().Combine(assemblyName),
                static (spc, input) => Emit(spc, input.Left, input.Right));
        }

        private static TypeModel BuildModel(GeneratorAttributeSyntaxContext ctx)
        {
            if (ctx.TargetSymbol is not INamedTypeSymbol type)
                return null;

            var location = ((TypeDeclarationSyntax)ctx.TargetNode).Identifier.GetLocation();
            var model = new TypeModel { Name = type.Name };
            var diagnostics = new List<DiagnosticModel>();

            void Report(DiagnosticDescriptor descriptor, Location at, params string[] arguments)
                => diagnostics.Add(new DiagnosticModel { Descriptor = descriptor, Location = at, Arguments = arguments });

            if (type.IsGenericType || type.ContainingType != null || type.IsStatic || type.IsAbstract)
                Report(NOT_SUPPORTED_RULE, location, type.ToDisplayString());
            else if (!IsPartial(type))
                Report(NOT_PARTIAL_RULE, location, type.ToDisplayString());
            else if (!type.IsValueType && !type.InstanceConstructors.Any(static c => c.Parameters.Length == 0))
                Report(NO_CONSTRUCTOR_RULE, location, type.ToDisplayString());

            // Every [InjectIn] of the type, whatever partial declaration carries it
            var phases = new List<PhaseModel>();
            foreach (AttributeData attribute in type.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() != INJECT_IN_ATTRIBUTE)
                    continue;

                Location attributeLocation = attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? location;

                if (!TryGetArgument(attribute, LOOP_TYPE_ARGUMENT, out object loopValue, out ITypeSymbol loopEnum)
                    || !TryGetEnumMemberName(loopValue, loopEnum, out string loopType))
                    continue;   // a broken attribute usage is already a compile error

                int order = TryGetArgument(attribute, ORDER_ARGUMENT, out object orderValue, out _) && orderValue is int value ? value : 0;

                if (phases.Any(p => p.LoopType == loopType))
                {
                    Report(DUPLICATE_PHASE_RULE, attributeLocation, type.ToDisplayString(), loopType);
                    continue;
                }

                if (!HasPhaseMethod(type, loopType))
                {
                    Report(MISSING_METHOD_RULE, attributeLocation, type.ToDisplayString(), loopType);
                    continue;
                }

                phases.Add(new PhaseModel { LoopType = loopType, Order = order });
            }

            model.Diagnostics = diagnostics.ToArray();
            if (diagnostics.Count > 0 || phases.Count == 0)
                return model;

            model.FullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            model.Namespace = type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString();
            model.Keyword = PartialKeyword(type);
            model.Phases = phases.OrderBy(static p => p.LoopType, StringComparer.Ordinal).ToArray();
            return model;
        }

        private static bool IsPartial(INamedTypeSymbol type)
        {
            foreach (SyntaxReference reference in type.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax() is TypeDeclarationSyntax declaration
                    && !declaration.Modifiers.Any(static m => m.IsKind(SyntaxKind.PartialKeyword)))
                    return false;
            }
            return true;
        }

        // An instance method 'void <Phase>(float)', any accessibility: the generated code lives inside the type
        private static bool HasPhaseMethod(INamedTypeSymbol type, string name)
        {
            foreach (ISymbol member in type.GetMembers(name))
            {
                if (member is IMethodSymbol { IsStatic: false, ReturnsVoid: true, Parameters.Length: 1 } method
                    && method.Parameters[0].Type.SpecialType == SpecialType.System_Single)
                    return true;
            }
            return false;
        }

        // Must match the user's own declaration
        private static string PartialKeyword(INamedTypeSymbol type)
        {
            if (type.TypeKind == TypeKind.Struct)
            {
                if (type.IsRecord)
                    return type.IsReadOnly ? "readonly partial record struct" : "partial record struct";
                return type.IsReadOnly ? "readonly partial struct" : "partial struct";
            }
            return type.IsRecord ? "partial record" : "partial class";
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

        private static bool TryGetEnumMemberName(object value, ITypeSymbol enumType, out string name)
        {
            if (value != null && enumType is INamedTypeSymbol namedEnum)
            {
                foreach (ISymbol member in namedEnum.GetMembers())
                {
                    if (member is IFieldSymbol { HasConstantValue: true } field && Equals(field.ConstantValue, value))
                    {
                        name = field.Name;
                        return true;
                    }
                }
            }

            name = null;
            return false;
        }

        private static void Emit(SourceProductionContext spc, ImmutableArray<TypeModel> models, string assemblyName)
        {
            // Partial types reach the generator once per declaration carrying [InjectIn]: one entry per type
            var reported = new HashSet<string>();
            foreach (TypeModel model in models)
            {
                foreach (DiagnosticModel diagnostic in model.Diagnostics)
                {
                    string key = diagnostic.Descriptor.Id + diagnostic.Location + string.Join("|", diagnostic.Arguments);
                    if (reported.Add(key))
                        spc.ReportDiagnostic(Diagnostic.Create(diagnostic.Descriptor, diagnostic.Location, diagnostic.Arguments));
                }
            }

            TypeModel[] valid = models
                .Where(static m => m.FullName != null)
                .GroupBy(static m => m.FullName)
                .Select(static g => g.First())
                .OrderBy(static m => m.FullName, StringComparer.Ordinal)
                .ToArray();

            if (valid.Length == 0)
                return;

            foreach (TypeModel model in valid)
                spc.AddSource(HintName(model) + ".InjectedSystem.g.cs", EmitType(model));

            spc.AddSource("InjectedSystemRegistration.g.cs", EmitBootstrap(valid, assemblyName));
        }

        private static string EmitType(TypeModel model)
        {
            string indent = model.Namespace == null ? "" : "    ";
            var sb = new StringBuilder();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#nullable disable");
            sb.AppendLine();

            if (model.Namespace != null)
            {
                sb.AppendLine("namespace " + model.Namespace);
                sb.AppendLine("{");
            }

            sb.Append(indent).Append(model.Keyword).Append(' ').AppendLine(model.Name);
            sb.Append(indent).AppendLine("{");
            sb.Append(indent).AppendLine("    // One instance shared by every phase of this system: the delegates capture the same variable");
            sb.Append(indent).Append("    internal static void ").Append(REGISTER_METHOD).AppendLine("()");
            sb.Append(indent).AppendLine("    {");
            sb.Append(indent).Append("        var system = new ").Append(model.FullName).AppendLine("();");

            foreach (PhaseModel phase in model.Phases)
            {
                sb.Append(indent).Append("        ").Append(REGISTRY).Append(".Add(typeof(").Append(model.FullName).Append("), ")
                    .Append(LOOP_TYPE).Append('.').Append(phase.LoopType).Append(", ").Append(phase.Order)
                    .Append(", deltaTime => system.").Append(phase.LoopType).AppendLine("(deltaTime));");
            }

            sb.Append(indent).AppendLine("    }");
            sb.Append(indent).AppendLine("}");

            if (model.Namespace != null)
                sb.AppendLine("}");

            return sb.ToString();
        }

        private static string EmitBootstrap(TypeModel[] models, string assemblyName)
        {
            var sb = new StringBuilder();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#nullable disable");
            sb.AppendLine();
            sb.AppendLine("namespace " + GENERATED_NAMESPACE);
            sb.AppendLine("{");
            sb.AppendLine("    internal static class InjectedSystemRegistration_" + Sanitize(assemblyName));
            sb.AppendLine("    {");
            sb.AppendLine("        [global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]");
            sb.AppendLine("        private static void Register()");
            sb.AppendLine("        {");
            foreach (TypeModel model in models)
                sb.Append("            ").Append(model.FullName).Append('.').Append(REGISTER_METHOD).AppendLine("();");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string HintName(TypeModel model)
            => Sanitize((model.Namespace != null ? model.Namespace + "." : "") + model.Name);

        private static string Sanitize(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (char c in name)
                sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString();
        }
    }
}
