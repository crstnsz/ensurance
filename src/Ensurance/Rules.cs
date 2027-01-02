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
    private readonly BranchState _state;

    internal Rules(T? value, bool hasValue, ImmutableList<RawError>? errors, BranchState state)
        => (Value, HasValue, Errors, _state) = (value, hasValue, errors, state);

    internal T? Value { get; }

    // Num tipo-valor, `T?` sem restrição é o próprio `T`: sem este dado, um `int?` null seria visto como 0.
    internal bool HasValue { get; }

    internal ImmutableList<RawError>? Errors { get; }

    /// <summary>Verdadeiro quando um erro crítico do próprio valor parou o ramo.</summary>
    internal bool IsStopped => _state == BranchState.Stopped;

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
        => (_state, HasValue, Value) switch
        {
            (BranchState.Stopped, _, _) => new(Value, HasValue, Errors, BranchState.Stopped),
            (_, true, { } value) when isValid(value, state) => new(Value, HasValue, Errors, BranchState.Running),
            (_, false, _) when acceptsNull => new(Value, HasValue, Errors, BranchState.Running),
            _ => new(
                Value,
                HasValue,
                ErrorCollector.Append(Errors, new RawError(code, isCritical)),
                isCritical ? BranchState.Stopped : BranchState.LastRuleFailed),
        };

    /// <summary>
    /// Único ponto por onde os erros de um filho (membro ou itens de uma coleção) sobem. O filho não é validado quando o
    /// valor é null nem depois de um erro crítico, e um crítico dele não para este ramo.
    /// </summary>
    /// <typeparam name="TState">Argumentos do ramo, entregues à função sem closure.</typeparam>
    /// <param name="state">Os argumentos do ramo.</param>
    /// <param name="validate">Valida o filho e devolve os erros dele, com o caminho relativo ao filho.</param>
    /// <param name="selector">O texto do seletor do filho.</param>
    /// <param name="toSegment">Transforma o texto do seletor no trecho do filho no caminho. Só roda quando há erro.</param>
    internal Rules<T, N, Step.None> ValidateChild<TState>(
        TState state,
        Func<T, TState, ImmutableList<RawError>?> validate,
        string selector,
        Func<string, string> toSegment)
        => (IsStopped, HasValue, Value) switch
        {
            (false, true, { } value) => new(
                Value,
                HasValue,
                ErrorCollector.AppendChild(Errors, validate(value, state), selector, toSegment),
                BranchState.Running),
            _ => EndStep<N>(),
        };

    /// <summary>
    /// Aplica as regras a este mesmo valor se a condição é verdadeira. Não cria um ramo: os erros e um crítico das regras
    /// ficam neste. A condição não roda quando o valor é null nem depois de um erro crítico.
    /// </summary>
    /// <typeparam name="TNullability">Marcador das regras condicionais. Não sai daqui: elas podem não ter rodado.</typeparam>
    /// <typeparam name="TStep">Último passo das regras condicionais.</typeparam>
    internal Rules<T, N, Step.None> ApplyWhen<TNullability, TStep>(
        Func<T, bool> predicate,
        Func<Rules<T, N, Step.None>, Rules<T, TNullability, TStep>> then)
        => (IsStopped, HasValue, Value) switch
        {
            (false, true, { } value) when predicate(value)
                => then(EndStep<N>()).EndStep<N>(),
            _ => EndStep<N>(),
        };

    /// <summary>
    /// Torna crítico o erro da última regra e para o ramo. Não faz nada se ela não falhou: o último erro da lista pode
    /// ser de uma regra anterior.
    /// </summary>
    internal Rules<T, N, L> PromoteLastFailure()
        => (_state, Errors) switch
        {
            (BranchState.LastRuleFailed, { } errors)
                => new(Value, HasValue, ErrorCollector.PromoteLast(errors), BranchState.Stopped),
            _ => this,
        };

    // Troca só os marcadores: o valor, os erros e o estado continuam os mesmos.
    private Rules<T, TNullability, Step.None> EndStep<TNullability>()
        => new(Value, HasValue, Errors, _state);
}
