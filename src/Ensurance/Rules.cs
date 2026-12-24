using System.Collections.Immutable;

namespace Ensurance;

/// <summary>As regras aplicadas ao valor dentro de um <c>That</c>.</summary>
/// <typeparam name="T">Tipo do valor, sempre na forma não anulável.</typeparam>
/// <typeparam name="N">Marcador de nullability: <see cref="MaybeNull"/> ou <see cref="NotNull"/>.</typeparam>
/// <typeparam name="L">Marcador do último passo (<see cref="Step"/>).</typeparam>
/// <example>
/// <code>
/// nome.Ensure().That(regras => regras.NotNull());
/// </code>
/// </example>
public readonly struct Rules<T, N, L>
    where T : notnull
{
    private readonly T? _value;

    // Num tipo-valor, `T?` sem restrição é o próprio `T`: sem este campo, um `int?` null seria visto como 0.
    private readonly bool _hasValue;

    internal Rules(T? value, bool hasValue, ImmutableList<RawError>? errors)
        => (_value, _hasValue, Errors) = (value, hasValue, errors);

    internal ImmutableList<RawError>? Errors { get; }

    /// <summary>Único ponto de criação de regras embutidas. O predicado nunca recebe null.</summary>
    /// <typeparam name="TNullability">Marcador de nullability depois da regra.</typeparam>
    /// <typeparam name="TState">Argumentos da regra, entregues ao predicado sem closure.</typeparam>
    internal Rules<T, TNullability, Step.Rule> Check<TNullability, TState>(
        TState state,
        Func<T, TState, bool> isValid,
        string code,
        bool acceptsNull = true,
        bool isCritical = false)
        => new(
            _value,
            _hasValue,
            (_hasValue, _value) switch { (true, { } value) => isValid(value, state), _ => acceptsNull }
                ? Errors
                : ErrorCollector.Append(Errors, new RawError(code, isCritical)));
}
