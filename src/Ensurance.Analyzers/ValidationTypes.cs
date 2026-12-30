using Microsoft.CodeAnalysis;

namespace Ensurance.Analyzers;

/// <summary>Reconhece os tipos da biblioteca que carregam erros de validação.</summary>
internal static class ValidationTypes
{
    /// <summary>
    /// Verdadeiro para a cadeia, as regras, o resultado e os subtipos dele, inclusive na forma anulável que o <c>?.</c>
    /// produz.
    /// </summary>
    internal static bool Contains(ITypeSymbol? type) => type switch
    {
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            => Contains(nullable.TypeArguments[0]),
        INamedTypeSymbol named => IsDeclaredByLibrary(named) || Contains(named.BaseType),
        _                      => false,
    };

    private static bool IsDeclaredByLibrary(INamedTypeSymbol type) => type is
    {
        Name: "Ensuring" or "Rules" or "EnsureResult",
        ContainingType: null,
        ContainingNamespace: { Name: "Ensurance", ContainingNamespace.IsGlobalNamespace: true },
    };
}
