using System.Collections.Immutable;

namespace Ensurance;

/// <summary>Junta erros em listas imutáveis. A lista null é a ausência de erros, para o caminho válido não alocar.</summary>
internal static class ErrorCollector
{
    internal static ImmutableList<RawError> Append(ImmutableList<RawError>? errors, RawError error)
        => (errors ?? []).Add(error);

    internal static ImmutableList<RawError> PromoteLast(ImmutableList<RawError> errors)
        => errors.SetItem(errors.Count - 1, errors[^1] with { IsCritical = true });

    /// <summary>Acrescenta os erros de um filho aos do pai. O trecho do caminho só é montado quando há erro.</summary>
    /// <typeparam name="TSource">De onde sai o trecho: o texto do seletor ou o índice do item.</typeparam>
    internal static ImmutableList<RawError>? AppendChild<TSource>(
        ImmutableList<RawError>? parent,
        ImmutableList<RawError>? child,
        TSource source,
        Func<TSource, string> toSegment)
        => child is null
            ? parent
            : child.Aggregate(
                (Errors: parent ?? [], Segment: toSegment(source)),
                static (state, error) => state with { Errors = state.Errors.Add(error.Rise(state.Segment)) },
                static state => state.Errors);

    internal static ImmutableList<EnsureError>? Complete(
        ImmutableList<EnsureError>? completed,
        ImmutableList<RawError>? raw,
        string path)
        => raw is null
            ? completed
            : raw.Aggregate(
                (Errors: completed ?? [], Path: path),
                static (state, error) => state with { Errors = state.Errors.Add(error.Complete(state.Path)) },
                static state => state.Errors);
}
