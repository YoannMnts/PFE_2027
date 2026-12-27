using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnimationConnectorGenerator;

[Generator(LanguageNames.CSharp)]
public sealed class FlagHandlerGenerator : IIncrementalGenerator
{
    private const string HANDLER_NAMESPACE = "AnimationConnector";
    private const string HANDLER_INTERFACE = "IFlagHandler";
    private const string FLAG_INTERFACE = "IConnectorFlag";
    private const string REGISTRY = "global::AnimationConnector.FlagHandlerRegistry";
    private const string CATEGORY = "AnimationConnector";

    private static readonly DiagnosticDescriptor NOT_REACHABLE_RULE = new(
        id: "ACF001",
        title: "Flag handler must be a non-generic public or internal type",
        messageFormat:
        "'{0}' implements IFlagHandler but is generic or not reachable from the generated registration (it and its containing types must be public or internal)",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor NOT_CONSTRUCTIBLE_RULE = new(
        id: "ACF002",
        title: "Flag handler must be constructible",
        messageFormat:
        "'{0}' implements IFlagHandler but has no public or internal parameterless constructor: the generated registration can't create it",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor NOT_CLASS_RULE = new(
        id: "ACF004",
        title: "Flag handler must be a class",
        messageFormat:
        "'{0}' implements IFlagHandler but is a struct: each AnimationRunner creates its own handler, it must be a class",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor DUPLICATE_FLAG_RULE = new(
        id: "ACF003",
        title: "One handler per flag type",
        messageFormat: "'{0}' and '{1}' both handle '{2}': a flag type can only have one handler",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor STRUCT_FLAG_RULE = new(
        id: "ACF005",
        title: "Flag must be a class",
        messageFormat:
        "'{0}' implements IConnectorFlag but is a struct: flags are read through their interface, a struct would be copied and boxed again",
        category: CATEGORY,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    // A flag declared as a struct: what ACF005 needs to point at it
    private readonly struct StructFlagModel : IEquatable<StructFlagModel>
    {
        public readonly string DisplayName;
        public readonly Location Location;

        public StructFlagModel(string displayName, Location location)
        {
            DisplayName = displayName;
            Location = location;
        }

        public bool Equals(StructFlagModel other) => DisplayName == other.DisplayName && Equals(Location, other.Location);
        public override bool Equals(object obj) => obj is StructFlagModel other && Equals(other);
        public override int GetHashCode() => DisplayName?.GetHashCode() ?? 0;
    }

    // What the pipeline carries between compilations: strings and a location, so Roslyn can compare and cache it
    private readonly struct HandlerModel : IEquatable<HandlerModel>
    {
        public readonly string HandlerName; // global::-qualified, used in the generated code
        public readonly string FlagName; // global::-qualified type of the flag it handles
        public readonly string DisplayName; // short readable name, used in the error messages
        public readonly Location Location; // where the error points (the type's name)
        public readonly DiagnosticDescriptor Error; // null when the handler is valid

        public HandlerModel(string handlerName, string flagName, string displayName, Location location,
            DiagnosticDescriptor error)
        {
            HandlerName = handlerName;
            FlagName = flagName;
            DisplayName = displayName;
            Location = location;
            Error = error;
        }

        public bool Equals(HandlerModel other)
            => HandlerName == other.HandlerName
               && FlagName == other.FlagName
               && DisplayName == other.DisplayName
               && Equals(Location, other.Location)
               && Error == other.Error;

        public override bool Equals(object obj) => obj is HandlerModel other && Equals(other);
        public override int GetHashCode() => ((HandlerName?.GetHashCode() ?? 0) * 397) ^ (FlagName?.GetHashCode() ?? 0);
    }

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Every type implementing IFlagHandler<TFlag> in the assembly being compiled
        IncrementalValuesProvider<HandlerModel> handlers = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => IsCandidate(node),
                transform: static (ctx, _) => ToModel(ctx))
            .Where(static model => model.HasValue)
            .Select(static (model, _) => model.Value);

        // The assembly being compiled: one generated bootstrap per assembly
        IncrementalValueProvider<string> assemblyName = context.CompilationProvider
            .Select(static (compilation, _) => compilation.AssemblyName ?? "Assembly");

        context.RegisterSourceOutput(handlers.Collect().Combine(assemblyName),
            static (spc, input) => Emit(spc, input.Left, input.Right));

        // Every struct implementing IConnectorFlag: an error on each (ACF005)
        IncrementalValuesProvider<StructFlagModel> structFlags = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is StructDeclarationSyntax type && type.BaseList != null,
                transform: static (ctx, _) => ToStructFlag(ctx))
            .Where(static model => model.HasValue)
            .Select(static (model, _) => model.Value);

        context.RegisterSourceOutput(structFlags,
            static (spc, flag) => spc.ReportDiagnostic(Diagnostic.Create(STRUCT_FLAG_RULE, flag.Location, flag.DisplayName)));
    }

    // A struct implementing IConnectorFlag, directly or through another interface (IFrameFlag...)
    private static StructFlagModel? ToStructFlag(GeneratorSyntaxContext ctx)
    {
        if (ctx.SemanticModel.GetDeclaredSymbol(ctx.Node) is not INamedTypeSymbol type)
            return null;

        foreach (INamedTypeSymbol iface in type.AllInterfaces)
        {
            if (iface.Name == FLAG_INTERFACE && iface.Arity == 0
                                             && iface.ContainingNamespace.ToDisplayString() == HANDLER_NAMESPACE)
                return new StructFlagModel(type.ToDisplayString(), ((TypeDeclarationSyntax)ctx.Node).Identifier.GetLocation());
        }

        return null;
    }

    // Slower, semantic (only on the candidates): does it implement IFlagHandler<TFlag>, for which flag,
    // and can the generated registration create it?
    private static HandlerModel? ToModel(GeneratorSyntaxContext ctx)
    {
        if (ctx.SemanticModel.GetDeclaredSymbol(ctx.Node) is not INamedTypeSymbol type)
            return null;

        foreach (INamedTypeSymbol iface in type.AllInterfaces)
        {
            if (iface.Name != HANDLER_INTERFACE || iface.Arity != 1
                                                || iface.ContainingNamespace.ToDisplayString() != HANDLER_NAMESPACE)
                continue;

            DiagnosticDescriptor error = null;
            if (!IsReachable(type))
                error = NOT_REACHABLE_RULE;
            else if (type.IsValueType)
                error = NOT_CLASS_RULE;
            else if (!IsConstructible(type))
                error = NOT_CONSTRUCTIBLE_RULE;

            return new HandlerModel(
                type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                iface.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                type.ToDisplayString(),
                ((TypeDeclarationSyntax)ctx.Node).Identifier.GetLocation(),
                error);
        }

        return null;
    }

    // The generated code lives in another class: the handler and every type containing it must be visible from it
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

    // The generated factory calls its parameterless constructor: it must be accessible
    private static bool IsConstructible(INamedTypeSymbol type)
    {
        if (type.IsStatic)
            return false;

        foreach (IMethodSymbol constructor in type.InstanceConstructors)
        {
            if (constructor.Parameters.Length != 0)
                continue;

            switch (constructor.DeclaredAccessibility)
            {
                case Accessibility.Public:
                case Accessibility.Internal:
                case Accessibility.ProtectedOrInternal:
                    return true;
            }
        }

        return false;
    }

    // Fast, syntax only (called on every node of every edited file): a class or struct that implements
    // or inherits something, and is not abstract
    private static bool IsCandidate(SyntaxNode node)
        => node is TypeDeclarationSyntax type
           && (type is ClassDeclarationSyntax || type is StructDeclarationSyntax)
           && type.BaseList != null
           && !type.Modifiers.Any(SyntaxKind.AbstractKeyword);

    private static void Emit(SourceProductionContext spc, ImmutableArray<HandlerModel> handlers, string assemblyName)
    {
        if (handlers.IsDefaultOrEmpty)
            return;

        // A partial type is found once per declaration: keep one model per handler
        HandlerModel[] unique = handlers
            .GroupBy(static h => h.HandlerName)
            .Select(static g => g.First())
            .ToArray();

        foreach (HandlerModel handler in unique)
        {
            if (handler.Error != null)
                spc.ReportDiagnostic(Diagnostic.Create(handler.Error, handler.Location, handler.DisplayName));
        }

        // Two valid handlers for the same flag: the registry would keep only the last one, silently
        var registered = new List<HandlerModel>();
        foreach (IGrouping<string, HandlerModel> sameFlag in unique.Where(static h => h.Error == null)
                     .GroupBy(static h => h.FlagName))
        {
            HandlerModel[] group = sameFlag.OrderBy(static h => h.HandlerName, StringComparer.Ordinal).ToArray();
            if (group.Length == 1)
            {
                registered.Add(group[0]);
                continue;
            }

            for (int i = 0; i < group.Length; i++)
            {
                HandlerModel other = group[i == 0 ? 1 : 0];
                spc.ReportDiagnostic(Diagnostic.Create(DUPLICATE_FLAG_RULE, group[i].Location,
                    group[i].DisplayName, other.DisplayName, group[i].FlagName.Replace("global::", "")));
            }
        }

        if (registered.Count == 0)
            return;

        // Sorted: the generated file stays the same from one compilation to the next
        registered.Sort(static (a, b) => string.CompareOrdinal(a.HandlerName, b.HandlerName));

        // One bootstrap class per assembly, named after it: easy to spot in the debugger and in stack traces
        string className = "FlagHandlerRegistration_" + Sanitize(assemblyName);

        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("namespace AnimationConnector.Generated");
        sb.AppendLine("{");
        sb.AppendLine($"    internal static class {className}");
        sb.AppendLine("    {");
        sb.AppendLine("        // Before any scene: every runner can create its own handlers from its first Play");
        sb.AppendLine(
            "        [global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]");
        sb.AppendLine("        private static void Register()");
        sb.AppendLine("        {");

        foreach (HandlerModel handler in registered)
            sb.AppendLine($"            {REGISTRY}.Register<{handler.FlagName}, {handler.HandlerName}>(static () => new {handler.HandlerName}());");

        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        spc.AddSource("FlagHandlerRegistration.g.cs", sb.ToString());
    }

    // An assembly name can contain dots (PFE.Gameplay): not valid in a class name
    private static string Sanitize(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (char c in name)
            sb.Append(char.IsLetterOrDigit(c) ? c : '_');
        return sb.ToString();
    }
}