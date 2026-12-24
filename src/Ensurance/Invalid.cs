namespace Ensurance;

/// <summary>Resultado de uma validação com pelo menos um erro.</summary>
/// <example>
/// <code>
/// var quantidade = resultado is Invalid&lt;string&gt; invalido ? invalido.Errors.Count : 0;
/// </code>
/// </example>
public sealed class Invalid<T> : EnsureResult<T>
{
    internal Invalid(IReadOnlyList<EnsureError> errors) => Errors = errors;

    /// <summary>Os erros, na ordem em que as regras foram declaradas.</summary>
    /// <example><code>invalido.Errors[0].Code // "Ensure.NotNull"</code></example>
    public IReadOnlyList<EnsureError> Errors { get; }
}
