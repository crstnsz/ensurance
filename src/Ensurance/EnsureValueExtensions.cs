using System.Runtime.CompilerServices;

namespace Ensurance;

/// <summary>
/// Início e fim de uma validação de tipos-valor, e os <c>Modify</c> de uma cadeia anulável que devolvem um tipo-valor.
/// Fica separada de <see cref="EnsureExtensions"/> porque as assinaturas só diferem nas restrições dos parâmetros de tipo,
/// e o C# não aceita isso na mesma classe.
/// </summary>
/// <example>
/// <code>
/// int valida = idade.Ensure().That(i => i.InRange(0, 150)).GetOrThrow();
/// </code>
/// </example>
public static class EnsureValueExtensions
{
    /// <summary>Inicia a validação de um tipo-valor. O nome do valor é o texto da expressão.</summary>
    /// <param name="value">O valor a validar.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto da expressão; não informe.</param>
    /// <example>
    /// <code>
    /// int valida = idade.Ensure().That(i => i.Positive()).GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<T, NotNull> Ensure<T>(
        this T value,
        [CallerArgumentExpression(nameof(value))] string expression = "")
        where T : struct
        => new(value, hasValue: true, expression, errors: null, ChainState.Running);

    /// <summary>Inicia a validação de um tipo-valor anulável. O nome do valor é o texto da expressão.</summary>
    /// <param name="value">O valor a validar.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto da expressão; não informe.</param>
    /// <example>
    /// <code>
    /// int idade = idadeOpcional.Ensure().That(i => i.NotNull().Positive()).GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<T, MaybeNull> Ensure<T>(
        this T? value,
        [CallerArgumentExpression(nameof(value))] string expression = "")
        where T : struct
        => new(value.GetValueOrDefault(), value.HasValue, expression, errors: null, ChainState.Running);

    /// <summary>
    /// Troca a referência de uma cadeia anulável por um tipo-valor. A transformação também roda, e recebe o null, quando o
    /// valor é null. A saída é não anulável.
    /// </summary>
    /// <param name="ensuring">A cadeia.</param>
    /// <param name="transform">A transformação. Uma exceção lançada por ela sobe para quem chamou.</param>
    /// <example>
    /// <code>
    /// int tamanho = apelido.Ensure().Modify(a => a?.Length ?? 0).That(t => t.InRange(0, 30)).GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<TResult, NotNull> Modify<T, TResult>(
        this Ensuring<T, MaybeNull> ensuring,
        Func<T?, TResult> transform)
        where T : class
        where TResult : struct
        => ensuring.Transform<T?, TResult, NotNull>(ensuring.Value, transform);

    /// <summary>
    /// Troca a referência de uma cadeia anulável por um tipo-valor anulável. A transformação também roda, e recebe o
    /// null, quando o valor é null. A saída continua anulável.
    /// </summary>
    /// <param name="ensuring">A cadeia.</param>
    /// <param name="transform">A transformação. Uma exceção lançada por ela sobe para quem chamou.</param>
    /// <example>
    /// <code>
    /// int? tamanho = apelido.Ensure().Modify(a => a?.Length).That(t => t.Positive()).GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<TResult, MaybeNull> Modify<T, TResult>(
        this Ensuring<T, MaybeNull> ensuring,
        Func<T?, TResult?> transform)
        where T : class
        where TResult : struct
        => ensuring.TransformToNullable(ensuring.Value, transform);

    /// <summary>
    /// Troca o tipo-valor de uma cadeia anulável por um tipo-valor. A transformação também roda, e recebe o null, quando o
    /// valor é null. A saída é não anulável.
    /// </summary>
    /// <param name="ensuring">A cadeia.</param>
    /// <param name="transform">A transformação. Uma exceção lançada por ela sobe para quem chamou.</param>
    /// <example>
    /// <code>
    /// int idade = idadeOpcional.Ensure().Modify(i => i ?? 18).That(i => i.InRange(0, 150)).GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<TResult, NotNull> Modify<T, TResult>(
        this Ensuring<T, MaybeNull> ensuring,
        Func<T?, TResult> transform)
        where T : struct
        where TResult : struct
        => ensuring.Transform<T?, TResult, NotNull>(ensuring.ToNullable(), transform);

    /// <summary>
    /// Troca o tipo-valor de uma cadeia anulável por um tipo-valor anulável. A transformação também roda, e recebe o
    /// null, quando o valor é null. A saída continua anulável.
    /// </summary>
    /// <param name="ensuring">A cadeia.</param>
    /// <param name="transform">A transformação. Uma exceção lançada por ela sobe para quem chamou.</param>
    /// <example>
    /// <code>
    /// int? proxima = idadeOpcional.Ensure().Modify(i => i + 1).That(i => i.Positive()).GetOrThrow();
    /// </code>
    /// </example>
    public static Ensuring<TResult, MaybeNull> Modify<T, TResult>(
        this Ensuring<T, MaybeNull> ensuring,
        Func<T?, TResult?> transform)
        where T : struct
        where TResult : struct
        => ensuring.TransformToNullable(ensuring.ToNullable(), transform);

    /// <summary>Encerra uma cadeia sem <c>NotNull()</c>: o valor do resultado é anulável.</summary>
    /// <example>
    /// <code>
    /// EnsureResult&lt;int?&gt; resultado = idadeOpcional.Ensure().That(i => i.Positive()).ToResult();
    /// </code>
    /// </example>
    public static EnsureResult<T?> ToResult<T>(this Ensuring<T, MaybeNull> ensuring)
        where T : struct
        => ensuring.Errors is null
            ? new Valid<T?>(ensuring.ToNullable())
            : new Invalid<T?>(ensuring.Errors);

    /// <summary>
    /// Devolve o valor de uma cadeia sem <c>NotNull()</c>, que é anulável, ou lança a exceção com os erros.
    /// </summary>
    /// <exception cref="EnsureException">A validação tem pelo menos um erro.</exception>
    /// <example>
    /// <code>
    /// int? valida = idadeOpcional.Ensure().That(i => i.Positive()).GetOrThrow();
    /// </code>
    /// </example>
    public static T? GetOrThrow<T>(this Ensuring<T, MaybeNull> ensuring)
        where T : struct
        => ensuring.Errors is null
            ? ensuring.ToNullable()
            : throw new EnsureException(ensuring.Errors);

    /// <summary>O valor na forma anulável: num tipo-valor null, <c>Value</c> é <c>default</c>, e não null.</summary>
    internal static T? ToNullable<T>(this Ensuring<T, MaybeNull> ensuring)
        where T : struct
        => ensuring.HasValue ? ensuring.Value : null;
}
