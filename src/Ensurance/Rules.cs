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
    // Estado do próprio ramo, não calculado pelos erros: um crítico de um filho entra na lista, mas não para o pai.
    private readonly bool _isStopped;

    internal Rules(T? value, bool hasValue, ImmutableList<RawError>? errors, bool isStopped)
        => (Value, HasValue, Errors, _isStopped) = (value, hasValue, errors, isStopped);

    internal T? Value { get; }

    // Num tipo-valor, `T?` sem restrição é o próprio `T`: sem este dado, um `int?` null seria visto como 0.
    internal bool HasValue { get; }

    internal ImmutableList<RawError>? Errors { get; }

    /// <summary>
    /// Único ponto de criação de regras embutidas. O predicado nunca recebe null, e a regra é pulada depois de um erro
    /// crítico.
    /// </summary>
    /// <typeparam name="TNullability">Marcador de nullability depois da regra.</typeparam>
    /// <typeparam name="TState">Argumentos da regra, entregues ao predicado sem closure.</typeparam>
    internal Rules<T, TNullability, Step.Rule> Check<TNullability, TState>(
        TState state,
        Func<T, TState, bool> isValid,
        string code,
        bool acceptsNull = true,
        bool isCritical = false)
        => _isStopped
        || (HasValue, Value) switch { (true, { } value) => isValid(value, state), _ => acceptsNull }
            ? new(Value, HasValue, Errors, _isStopped)
            : new(
                Value,
                HasValue,
                ErrorCollector.Append(Errors, new RawError(code, isCritical)),
                isStopped: isCritical);

    /// <summary>Troca o null por um valor para as regras seguintes. Não faz nada depois de um erro crítico.</summary>
    internal Rules<T, N, L> ReplaceNull(T replacement)
        => HasValue || _isStopped
            ? this
            : new(replacement, hasValue: true, Errors, isStopped: false);
}
