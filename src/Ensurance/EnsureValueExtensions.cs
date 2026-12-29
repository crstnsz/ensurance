using System.Runtime.CompilerServices;

namespace Ensurance;

/// <summary>
/// Início e fim de uma validação de tipos-valor. Fica separada de <see cref="EnsureExtensions"/> porque as assinaturas
/// só diferem na restrição de <c>T</c>, e o C# não aceita isso na mesma classe.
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

    private static T? ToNullable<T>(this Ensuring<T, MaybeNull> ensuring)
        where T : struct
        => ensuring.HasValue ? ensuring.Value : null;
}
