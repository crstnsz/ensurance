using System.Collections.Immutable;

namespace Ensurance;

/// <summary>Junta erros em listas imutáveis. A lista null é a ausência de erros, para o caminho válido não alocar.</summary>
internal static class ErrorCollector
{
    internal static ImmutableList<RawError> Append(ImmutableList<RawError>? errors, RawError error)
        => (errors ?? []).Add(error);

    internal static ImmutableList<RawError> PromoteLast(ImmutableList<RawError> errors)
        => errors.SetItem(errors.Count - 1, errors[^1] with { IsCritical = true });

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
