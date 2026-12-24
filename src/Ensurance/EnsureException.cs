namespace Ensurance;

/// <summary>Lançada pelo <c>GetOrThrow()</c> quando a validação tem erros.</summary>
/// <example>
/// <code>
/// try
/// {
///     nome.Ensure().That(n => n.NotNull()).GetOrThrow();
/// }
/// catch (EnsureException excecao)
/// {
///     Console.WriteLine(excecao.Errors.Count);
/// }
/// </code>
/// </example>
public sealed class EnsureException : ArgumentException
{
    internal EnsureException(IReadOnlyList<EnsureError> errors) => Errors = errors;

    /// <summary>Todos os erros, na ordem em que as regras foram declaradas.</summary>
    /// <example><code>excecao.Errors[0].Code // "Ensure.NotNull"</code></example>
    public IReadOnlyList<EnsureError> Errors { get; }
}
