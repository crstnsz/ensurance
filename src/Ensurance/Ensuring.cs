using System.Collections.Immutable;

namespace Ensurance;

/// <summary>Uma validação em construção, iniciada por <c>valor.Ensure()</c>.</summary>
/// <typeparam name="T">Tipo do valor, sempre na forma não anulável.</typeparam>
/// <typeparam name="N">Marcador de nullability: <see cref="MaybeNull"/> ou <see cref="NotNull"/>.</typeparam>
/// <example>
/// <code>
/// var resultado = nome.Ensure().That(n => n.NotNull()).ToResult();
/// </code>
/// </example>
public readonly struct Ensuring<T, N>
    where T : notnull
{
    private readonly string _path;

    internal Ensuring(T? value, bool hasValue, string path, ImmutableList<EnsureError>? errors)
        => (Value, HasValue, _path, Errors) = (value, hasValue, path, errors);

    internal T? Value { get; }

    /// <summary>Falso quando o valor é null; num tipo-valor null, <see cref="Value"/> é <c>default</c>.</summary>
    internal bool HasValue { get; }

    internal ImmutableList<EnsureError>? Errors { get; }

    /// <summary>Aplica as regras do lambda ao valor. Os erros se acumulam aos dos <c>That</c> anteriores.</summary>
    /// <example>
    /// <code>
    /// nome.Ensure().That(n => n.NotNull());
    /// </code>
    /// </example>
    public Ensuring<T, TNullability> That<TNullability, TStep>(
        Func<Rules<T, N, Step.None>, Rules<T, TNullability, TStep>> rules)
        => Continue(rules(new(Value, HasValue, errors: null, BranchState.Running)));

    // O valor da cadeia nova é o que saiu das regras, porque uma regra pode trocar o null por outro valor.
    private Ensuring<T, TNullability> Continue<TNullability, TStep>(Rules<T, TNullability, TStep> rules)
        => new(rules.Value, rules.HasValue, _path, ErrorCollector.Complete(Errors, rules.Errors, _path));
}
