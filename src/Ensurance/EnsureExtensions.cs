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
        => new(value, expression, errors: null);

    /// <summary>Encerra uma cadeia sem <c>NotNull()</c>: o valor do resultado é anulável.</summary>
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

    /// <summary>Encerra uma cadeia com <c>NotNull()</c>: o valor do resultado é não anulável.</summary>
    /// <example>
    /// <code>
    /// EnsureResult&lt;string&gt; resultado = nome.Ensure().That(n => n.NotNull()).ToResult();
    /// </code>
    /// </example>
    public static EnsureResult<T> ToResult<T>(this Ensuring<T, NotNull> ensuring)
        where T : class
        => ensuring.Errors is null
            // O `!` é seguro: a regra que muda o marcador para NotNull registra um erro quando o valor é null.
            ? new Valid<T>(ensuring.Value!)
            : new Invalid<T>(ensuring.Errors);
}
