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

    // Estado próprio, não calculado pelos erros: um crítico de um filho entra na lista, mas não impede o `Modify`.
    private readonly ChainState _state;

    internal Ensuring(T? value, bool hasValue, string path, ImmutableList<EnsureError>? errors, ChainState state)
        => (Value, HasValue, _path, Errors, _state) = (value, hasValue, path, errors, state);

    internal T? Value { get; }

    /// <summary>Falso quando o valor é null; num tipo-valor null, <see cref="Value"/> é <c>default</c>.</summary>
    internal bool HasValue { get; }

    internal ImmutableList<EnsureError>? Errors { get; }

    // O lambda roda mesmo na cadeia cancelada, para que um argumento inválido numa regra sempre lance.
    private BranchState InitialBranchState
        => _state == ChainState.Cancelled ? BranchState.Stopped : BranchState.Running;

    /// <summary>Aplica as regras do lambda ao valor. Os erros se acumulam aos dos <c>That</c> anteriores.</summary>
    /// <example>
    /// <code>
    /// nome.Ensure().That(n => n.NotNull());
    /// </code>
    /// </example>
    public Ensuring<T, TNullability> That<TNullability, TStep>(
        Func<Rules<T, N, Step.None>, Rules<T, TNullability, TStep>> rules)
        => Continue(rules(new(Value, HasValue, errors: null, InitialBranchState)));

    /// <summary>
    /// Troca o valor pelo transformado. Depois de um erro crítico, a transformação não roda e a cadeia é cancelada.
    /// </summary>
    /// <typeparam name="TInput">O tipo que a transformação recebe: <c>T</c> ou a sua forma anulável.</typeparam>
    /// <typeparam name="TResult">Tipo do valor novo.</typeparam>
    /// <typeparam name="TNullability">Marcador de nullability da saída.</typeparam>
    internal Ensuring<TResult, TNullability> Transform<TInput, TResult, TNullability>(
        TInput input,
        Func<TInput, TResult?> transform)
        where TResult : notnull
        => _state == ChainState.Running
            ? Replace<TResult, TNullability>(transform(input))
            : Cancel<TResult, TNullability>();

    /// <summary>
    /// O mesmo que <see cref="Transform"/>, para uma transformação que devolve um tipo-valor anulável.
    /// </summary>
    internal Ensuring<TResult, MaybeNull> TransformToNullable<TInput, TResult>(
        TInput input,
        Func<TInput, TResult?> transform)
        where TResult : struct
        => _state == ChainState.Running
            ? ReplaceNullable(transform(input))
            : Cancel<TResult, MaybeNull>();

    // Uma transformação que devolve null conta como valor null para as regras, mesmo numa cadeia não anulável.
    private Ensuring<TResult, TNullability> Replace<TResult, TNullability>(TResult? value)
        where TResult : notnull
        => new(value, hasValue: value is not null, _path, Errors, _state);

    private Ensuring<TResult, MaybeNull> ReplaceNullable<TResult>(TResult? value)
        where TResult : struct
        => new(value.GetValueOrDefault(), value.HasValue, _path, Errors, _state);

    private Ensuring<TResult, TNullability> Cancel<TResult, TNullability>()
        where TResult : notnull
        => new(value: default, hasValue: false, _path, Errors, ChainState.Cancelled);

    private Ensuring<T, TNullability> Continue<TNullability, TStep>(Rules<T, TNullability, TStep> rules)
        => new(
            Value,
            HasValue,
            _path,
            ErrorCollector.Complete(Errors, rules.Errors, _path),
            StateAfter(rules.IsStopped));

    private ChainState StateAfter(bool isStopped) => (_state, isStopped) switch
    {
        (ChainState.Running, true) => ChainState.Critical,
        _                          => _state,
    };
}
