using System.Runtime.CompilerServices;

namespace Ensurance;

/// <summary>
/// Início, transformação e fim de uma validação. Os <c>Modify</c> de uma cadeia anulável que devolvem um tipo-valor ficam
/// em <see cref="EnsureValueExtensions"/>.
/// </summary>
/// <example>
/// <code>
/// var resultado = nome.Ensure().That(n => n.NotNull()).ToResult();
/// </code>
/// </example>
public static class EnsureExtensions
{
    /// <summary>
    /// Inicia a validação de uma referência, tratada sempre como anulável. O nome do valor é o texto da expressão.
    /// </summary>
    /// <param name="value">O valor a validar.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto da expressão; não informe.</param>
    /// <example>
    /// <code>
    /// cliente.Ensure().That(c => c.NotNull()); // o erro tem Path = "cliente"
    /// </code>
    /// </example>
    public static Ensuring<T, MaybeNull> Ensure<T>(
        this T? value,
        [CallerArgumentExpression(nameof(value))] string expression = "")
        where T : class
        => new(value, hasValue: value is not null, expression, errors: null, ChainState.Running);

    /// <summary>
    /// Troca o valor de uma cadeia não anulável pelo transformado, que pode ter outro tipo. Os próximos <c>That</c>
    /// validam o valor novo. Depois de um erro crítico, a transformação não roda e os estágios seguintes são pulados.
    /// </summary>
    /// <param name="ensuring">A cadeia.</param>
    /// <param name="transform">A transformação. Uma exceção lançada por ela sobe para quem chamou.</param>
    /// <example>
    /// <code>
    /// int idade = texto.Ensure()
    ///     .That(t => t.NotNull().Matches(@"\A\d{1,3}\z").Critical())
    ///     .Modify(t => int.Parse(t))
    ///     .That(i => i.InRange(0, 150))
    ///     .GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<TResult, NotNull> Modify<T, TResult>(
        this Ensuring<T, NotNull> ensuring,
        Func<T, TResult> transform)
        where T : notnull
        where TResult : notnull
        // O `!` confia no tipo declarado: um null só chega aqui se um `Modify` anterior o devolveu, e cabe ao dev testá-lo
        // com `NotNull()` antes do próximo `Modify`.
        => ensuring.Transform<T, TResult, NotNull>(ensuring.Value!, transform);

    /// <summary>
    /// Troca a referência de uma cadeia anulável por outra referência. A transformação também roda, e recebe o null,
    /// quando o valor é null. A saída continua anulável: use <c>NotNull()</c> depois para torná-la não anulável.
    /// </summary>
    /// <param name="ensuring">A cadeia.</param>
    /// <param name="transform">A transformação. Uma exceção lançada por ela sobe para quem chamou.</param>
    /// <example>
    /// <code>
    /// string valido = apelido.Ensure()
    ///     .Modify(a => a ?? "sem apelido")
    ///     .That(a => a.NotNull().MaxLength(30))
    ///     .GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<TResult, MaybeNull> Modify<T, TResult>(
        this Ensuring<T, MaybeNull> ensuring,
        Func<T?, TResult?> transform)
        where T : class
        where TResult : class
        => ensuring.Transform<T?, TResult, MaybeNull>(ensuring.Value, transform);

    /// <summary>
    /// Troca o tipo-valor de uma cadeia anulável por uma referência. A transformação também roda, e recebe o null, quando
    /// o valor é null. A saída continua anulável: use <c>NotNull()</c> depois para torná-la não anulável.
    /// </summary>
    /// <param name="ensuring">A cadeia.</param>
    /// <param name="transform">A transformação. Uma exceção lançada por ela sobe para quem chamou.</param>
    /// <example>
    /// <code>
    /// string? texto = idadeOpcional.Ensure().Modify(i => i?.ToString()).That(t => t.MaxLength(3)).GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<TResult, MaybeNull> Modify<T, TResult>(
        this Ensuring<T, MaybeNull> ensuring,
        Func<T?, TResult?> transform)
        where T : struct
        where TResult : class
        => ensuring.Transform<T?, TResult, MaybeNull>(ensuring.ToNullable(), transform);

    /// <summary>Encerra uma cadeia sem <c>NotNull()</c> nem <c>Filled()</c>: o valor do resultado é anulável.</summary>
    /// <example>
    /// <code>
    /// EnsureResult&lt;string?&gt; resultado = apelido.Ensure().ToResult();
    /// </code>
    /// </example>
    public static EnsureResult<T?> ToResult<T>(this Ensuring<T, MaybeNull> ensuring)
        where T : class
        => ensuring.Errors is null
            ? new Valid<T?>(ensuring.Value)
            : new Invalid<T?>(ensuring.Errors);

    /// <summary>
    /// Encerra uma cadeia não anulável (por <c>NotNull()</c>, por <c>Filled()</c> ou por ter um tipo-valor não anulável): o
    /// valor do resultado é não anulável.
    /// </summary>
    /// <example>
    /// <code>
    /// EnsureResult&lt;string&gt; resultado = nome.Ensure().That(n => n.NotNull()).ToResult();
    /// </code>
    /// </example>
    public static EnsureResult<T> ToResult<T>(this Ensuring<T, NotNull> ensuring)
        where T : notnull
        => ensuring.Errors is null
            // O `!` confia no tipo declarado. Se o marcador NotNull veio de uma regra, um valor null já deixou um erro na
            // lista: o dela ou o do crítico que a pulou. Se veio de um `Modify` para tipo-valor, o valor existe ou a cadeia
            // foi cancelada por um crítico. Só um `Modify` que devolve null numa cadeia não anulável deixa um null passar,
            // e cabe ao dev testá-lo com `NotNull()`.
            ? new Valid<T>(ensuring.Value!)
            : new Invalid<T>(ensuring.Errors);

    /// <summary>
    /// Devolve o valor de uma cadeia sem <c>NotNull()</c> nem <c>Filled()</c>, que é anulável, ou lança a exceção com
    /// os erros.
    /// </summary>
    /// <exception cref="EnsureException">A validação tem pelo menos um erro.</exception>
    /// <example>
    /// <code>
    /// string? valido = apelido.Ensure().That(a => a.MaxLength(30)).GetOrThrow();
    /// </code>
    /// </example>
    public static T? GetOrThrow<T>(this Ensuring<T, MaybeNull> ensuring)
        where T : class
        => ensuring.Errors is null
            ? ensuring.Value
            : throw new EnsureException(ensuring.Errors);

    /// <summary>
    /// Devolve o valor de uma cadeia não anulável (por <c>NotNull()</c>, por <c>Filled()</c> ou por ter um tipo-valor não
    /// anulável), ou lança a exceção com os erros.
    /// </summary>
    /// <exception cref="EnsureException">A validação tem pelo menos um erro.</exception>
    /// <example>
    /// <code>
    /// string valido = nome.Ensure().That(n => n.NotNull().MaxLength(100)).GetOrThrow();
    /// </code>
    /// </example>
    public static T GetOrThrow<T>(this Ensuring<T, NotNull> ensuring)
        where T : notnull
        => ensuring.Errors is null
            // O `!` confia no tipo declarado, como no `ToResult`.
            ? ensuring.Value!
            : throw new EnsureException(ensuring.Errors);
}
