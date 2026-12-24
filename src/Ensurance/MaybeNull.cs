namespace Ensurance;

/// <summary>Marcador de compilação: o valor da cadeia pode ser null.</summary>
/// <example>
/// <code>
/// Ensuring&lt;string, MaybeNull&gt; cadeia = nome.Ensure();
/// </code>
/// </example>
public abstract class MaybeNull
{
    private MaybeNull() { }
}
