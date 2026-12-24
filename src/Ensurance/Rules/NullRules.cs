namespace Ensurance;

/// <summary>Regras sobre a presença do valor.</summary>
/// <example>
/// <code>
/// nome.Ensure().That(n => n.NotNull());
/// </code>
/// </example>
public static class NullRules
{
    /// <summary>
    /// Falha, com erro crítico, se o valor é null. Torna o tipo não anulável para as regras seguintes e para a saída.
    /// </summary>
    /// <example>
    /// <code>
    /// nome.Ensure().That(n => n.NotNull()).ToResult();
    /// </code>
    /// </example>
    public static Rules<T, NotNull, Step.Rule> NotNull<T, N, L>(this Rules<T, N, L> rules)
        where T : notnull
        => rules.Check<NotNull>(static value => value is not null, code: "Ensure.NotNull", isCritical: true);
}
