using System.Runtime.CompilerServices;

namespace Ensurance;

/// <summary>Início e fim de uma validação.</summary>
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
        => new(value, hasValue: value is not null, expression, errors: null);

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

    /// <summary>Encerra uma cadeia com <c>NotNull()</c> ou <c>Filled()</c>: o valor do resultado é não anulável.</summary>
    /// <example>
    /// <code>
    /// EnsureResult&lt;string&gt; resultado = nome.Ensure().That(n => n.NotNull()).ToResult();
    /// </code>
    /// </example>
    public static EnsureResult<T> ToResult<T>(this Ensuring<T, NotNull> ensuring)
        where T : notnull
        => ensuring.Errors is null
            // O `!` é seguro: ou o valor entrou como tipo-valor não anulável, ou a regra que mudou o marcador para
            // NotNull registrou um erro quando ele era null.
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
    /// Devolve o valor de uma cadeia com <c>NotNull()</c> ou <c>Filled()</c>, que é não anulável, ou lança a exceção com
    /// os erros.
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
            // O `!` é seguro pelo mesmo motivo do `ToResult`.
            ? ensuring.Value!
            : throw new EnsureException(ensuring.Errors);
}
