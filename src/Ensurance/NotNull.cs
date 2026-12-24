namespace Ensurance;

/// <summary>Marcador de compilação: o valor da cadeia já passou por <c>NotNull()</c> ou <c>Filled()</c>.</summary>
/// <example>
/// <code>
/// Ensuring&lt;string, NotNull&gt; cadeia = nome.Ensure().That(n => n.NotNull());
/// </code>
/// </example>
public abstract class NotNull
{
    private NotNull() { }
}
