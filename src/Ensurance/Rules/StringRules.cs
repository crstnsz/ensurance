using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Ensurance;

/// <summary>Regras de texto. Um valor null é ignorado, exceto pelo <c>Filled</c>.</summary>
/// <example>
/// <code>
/// var resultado = nome.Ensure().That(n => n.MinLength(3).MaxLength(100)).ToResult();
/// </code>
/// </example>
public static class StringRules
{
    /// <summary>
    /// Falha, com erro normal, se o texto é null, vazio ou só tem espaços. O null vira <c>""</c> para as regras seguintes,
    /// que também podem falhar; para parar no null, use <c>NotNull()</c>. Torna o tipo não anulável.
    /// </summary>
    /// <example>
    /// <code>
    /// string valido = nome.Ensure().That(n => n.Filled().MaxLength(100)).GetOrThrow();
    /// </code>
    /// </example>
    public static Rules<string, NotNull, Step.Rule> Filled<N, L>(this Rules<string, N, L> rules)
        => rules.ReplaceNull(string.Empty).Check<NotNull, ValueTuple>(
            state: default,
            static (value, _) => !string.IsNullOrWhiteSpace(value),
            code: "Ensure.Filled");

    /// <summary>Falha se o texto tem menos de <paramref name="min"/> caracteres (<c>char</c>).</summary>
    /// <param name="rules">As regras do valor.</param>
    /// <param name="min">Tamanho mínimo, inclusivo.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="min"/> é negativo.</exception>
    /// <example>
    /// <code>
    /// var resultado = nome.Ensure().That(n => n.MinLength(3)).ToResult();
    /// </code>
    /// </example>
    public static Rules<string, N, Step.Rule> MinLength<N, L>(this Rules<string, N, L> rules, int min)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(min);
        return rules.Check<N, int>(min, static (value, min) => value.Length >= min, code: "Ensure.MinLength");
    }

    /// <summary>Falha se o texto tem mais de <paramref name="max"/> caracteres (<c>char</c>).</summary>
    /// <param name="rules">As regras do valor.</param>
    /// <param name="max">Tamanho máximo, inclusivo.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> é negativo.</exception>
    /// <example>
    /// <code>
    /// var resultado = nome.Ensure().That(n => n.MaxLength(100)).ToResult();
    /// </code>
    /// </example>
    public static Rules<string, N, Step.Rule> MaxLength<N, L>(this Rules<string, N, L> rules, int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        return rules.Check<N, int>(max, static (value, max) => value.Length <= max, code: "Ensure.MaxLength");
    }

    /// <summary>
    /// Falha se o texto não casa com o padrão, compilado com <see cref="RegexOptions.NonBacktracking"/> e
    /// <see cref="RegexOptions.CultureInvariant"/>.
    /// </summary>
    /// <param name="rules">As regras do valor.</param>
    /// <param name="pattern">A expressão regular. Ela fica em cache: use textos fixos, não montados a cada chamada.</param>
    /// <exception cref="ArgumentNullException"><paramref name="pattern"/> é null.</exception>
    /// <exception cref="NotSupportedException">
    /// O padrão usa lookaround ou backreference; passe um <see cref="Regex"/> próprio.
    /// </exception>
    /// <example>
    /// <code>
    /// var resultado = cep.Ensure().That(c => c.Matches(@"\A\d{8}\z")).ToResult();
    /// </code>
    /// </example>
    public static Rules<string, N, Step.Rule> Matches<N, L>(
        this Rules<string, N, L> rules,
        [StringSyntax(StringSyntaxAttribute.Regex)] string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return rules.Matches(RegexCache.Get(pattern));
    }

    /// <summary>
    /// Falha se o texto não casa com o <see cref="Regex"/>, usado com as opções e o timeout dele. A exceção de timeout sobe.
    /// </summary>
    /// <param name="rules">As regras do valor.</param>
    /// <param name="pattern">A expressão regular.</param>
    /// <exception cref="ArgumentNullException"><paramref name="pattern"/> é null.</exception>
    /// <example>
    /// <code>
    /// var regex = new Regex(@"\A(?=.*\d).+\z", RegexOptions.None, TimeSpan.FromMilliseconds(100));
    /// var resultado = senha.Ensure().That(s => s.Matches(regex)).ToResult();
    /// </code>
    /// </example>
    public static Rules<string, N, Step.Rule> Matches<N, L>(this Rules<string, N, L> rules, Regex pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return rules.Check<N, Regex>(
            pattern,
            static (value, pattern) => pattern.IsMatch(value),
            code: "Ensure.Matches");
    }

    /// <summary>
    /// Falha se o texto casa com o padrão, compilado com <see cref="RegexOptions.NonBacktracking"/> e
    /// <see cref="RegexOptions.CultureInvariant"/>.
    /// </summary>
    /// <param name="rules">As regras do valor.</param>
    /// <param name="pattern">A expressão regular. Ela fica em cache: use textos fixos, não montados a cada chamada.</param>
    /// <exception cref="ArgumentNullException"><paramref name="pattern"/> é null.</exception>
    /// <exception cref="NotSupportedException">
    /// O padrão usa lookaround ou backreference; passe um <see cref="Regex"/> próprio.
    /// </exception>
    /// <example>
    /// <code>
    /// var resultado = nome.Ensure().That(n => n.DoesNotMatch(@"\d")).ToResult();
    /// </code>
    /// </example>
    public static Rules<string, N, Step.Rule> DoesNotMatch<N, L>(
        this Rules<string, N, L> rules,
        [StringSyntax(StringSyntaxAttribute.Regex)] string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return rules.DoesNotMatch(RegexCache.Get(pattern));
    }

    /// <summary>
    /// Falha se o texto casa com o <see cref="Regex"/>, usado com as opções e o timeout dele. A exceção de timeout sobe.
    /// </summary>
    /// <param name="rules">As regras do valor.</param>
    /// <param name="pattern">A expressão regular.</param>
    /// <exception cref="ArgumentNullException"><paramref name="pattern"/> é null.</exception>
    /// <example>
    /// <code>
    /// var regex = new Regex(@"(.)\1\1", RegexOptions.None, TimeSpan.FromMilliseconds(100));
    /// var resultado = senha.Ensure().That(s => s.DoesNotMatch(regex)).ToResult();
    /// </code>
    /// </example>
    public static Rules<string, N, Step.Rule> DoesNotMatch<N, L>(this Rules<string, N, L> rules, Regex pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return rules.Check<N, Regex>(
            pattern,
            static (value, pattern) => !pattern.IsMatch(value),
            code: "Ensure.DoesNotMatch");
    }
}
