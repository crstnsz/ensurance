namespace Ensurance;

/// <summary>Modificadores da regra anterior. Só compilam logo depois de uma regra.</summary>
/// <example>
/// <code>
/// var resultado = codigo.Ensure().That(c => c.Matches(@"\A\d+\z").Critical().MaxLength(3)).ToResult();
/// </code>
/// </example>
public static class RuleModifiers
{
    /// <summary>
    /// Torna crítico o erro da regra anterior, se ela falhou: as regras seguintes do mesmo <c>That</c> são puladas. Os
    /// próximos <c>That</c> começam normalmente.
    /// </summary>
    /// <example>
    /// <code>
    /// // com "abcde", existe só o erro Ensure.Matches
    /// var resultado = codigo.Ensure().That(c => c.Matches(@"\A\d+\z").Critical().MaxLength(3)).ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.Rule> Critical<T, N>(this Rules<T, N, Step.Rule> rules)
        where T : notnull
        => rules.PromoteLastFailure();
}
