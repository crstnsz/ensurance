namespace Ensurance;

/// <summary>Resultado de uma validação sem erros.</summary>
/// <example>
/// <code>
/// var texto = resultado is Valid&lt;string&gt; valido ? valido.Value : "inválido";
/// </code>
/// </example>
public sealed class Valid<T> : EnsureResult<T>
{
    internal Valid(T value) => Value = value;

    /// <summary>O valor validado.</summary>
    /// <example><code>valido.Value</code></example>
    public T Value { get; }
}
