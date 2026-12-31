using System.Collections.Immutable;

namespace Ensurance;

/// <summary>Valida os itens de uma coleção, cada um no próprio ramo, e junta os erros com o índice no caminho.</summary>
internal static class ItemBranches
{
    /// <summary>Uma coleção null não tem itens: nenhum ramo roda e não há erros.</summary>
    /// <typeparam name="TItem">Tipo do item, como a coleção o devolve.</typeparam>
    /// <typeparam name="TRules">As regras do item, entregues à função sem closure.</typeparam>
    internal static ImmutableList<RawError>? Validate<TItem, TRules>(
        IEnumerable<TItem>? items,
        TRules itemRules,
        Func<TItem, TRules, ImmutableList<RawError>?> validate)
        => items?.Aggregate(
            (Errors: (ImmutableList<RawError>?)null, Index: 0, ItemRules: itemRules, Validate: validate),
            static (state, element) => state with
            {
                Errors = ErrorCollector.AppendChild(
                    state.Errors,
                    state.Validate(element, state.ItemRules),
                    state.Index,
                    static index => $"[{index}]"),
                Index = state.Index + 1,
            },
            static state => state.Errors);
}
