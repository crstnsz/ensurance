namespace Ensurance;

/// <summary>Resultado de uma validação: <see cref="Valid{T}"/> ou <see cref="Invalid{T}"/>.</summary>
/// <example>
/// <code>
/// EnsureResult&lt;string&gt; resultado = nome.Ensure().That(n => n.NotNull()).ToResult();
/// </code>
/// </example>
public abstract class EnsureResult<T>
{
    private protected EnsureResult() { }
}
