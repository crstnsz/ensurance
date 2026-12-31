namespace Ensurance;

/// <summary>Marcadores de compilação do último passo de uma cadeia de regras.</summary>
/// <example>
/// <code>
/// public static Rules&lt;string, NotNull, Step.Rule&gt; Obrigatorio&lt;N, L&gt;(this Rules&lt;string, N, L&gt; r) => r.NotNull();
/// </code>
/// </example>
public static class Step
{
    /// <summary>Nenhuma regra foi aplicada ainda, ou o último passo foi um ramo, como o <c>Member</c>.</summary>
    /// <example>
    /// <code>
    /// Func&lt;Rules&lt;string, MaybeNull, Step.None&gt;, Rules&lt;string, NotNull, Step.Rule&gt;&gt; regras = n => n.NotNull();
    /// </code>
    /// </example>
    public abstract class None
    {
        private None() { }
    }

    /// <summary>O último passo foi uma regra.</summary>
    /// <example>
    /// <code>
    /// Func&lt;Rules&lt;string, MaybeNull, Step.None&gt;, Rules&lt;string, NotNull, Step.Rule&gt;&gt; regras = n => n.NotNull();
    /// </code>
    /// </example>
    public abstract class Rule
    {
        private Rule() { }
    }
}
