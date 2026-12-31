using System.Collections.Immutable;

namespace Ensurance;

/// <summary>Junta erros em listas imutáveis. A lista null é a ausência de erros, para o caminho válido não alocar.</summary>
internal static class ErrorCollector
{
    internal static ImmutableList<RawError> Append(ImmutableList<RawError>? errors, RawError error)
        => (errors ?? []).Add(error);

    internal static ImmutableList<RawError> PromoteLast(ImmutableList<RawError> errors)
        => errors.SetItem(errors.Count - 1, errors[^1] with { IsCritical = true });

    /// <summary>Acrescenta os erros de um membro aos do pai. O texto do seletor só é normalizado quando há erro.</summary>
    internal static ImmutableList<RawError>? AppendMember(
        ImmutableList<RawError>? parent,
        ImmutableList<RawError>? member,
        string selector)
        => member is null
            ? parent
            : member.Aggregate(
                (Errors: parent ?? [], Segment: $".{SelectorPath.Normalize(selector)}"),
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
