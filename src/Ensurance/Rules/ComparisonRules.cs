using System.Diagnostics;
using System.Numerics;

namespace Ensurance;

/// <summary>Regras de ordem e de sinal. Um valor null é ignorado.</summary>
/// <example>
/// <code>
/// int valida = idade.Ensure().That(i => i.InRange(0, 150)).GetOrThrow();
/// </code>
/// </example>
public static class ComparisonRules
{
    /// <summary>Falha se o valor está fora do intervalo. Os dois limites são inclusivos.</summary>
    /// <param name="rules">As regras do valor.</param>
    /// <param name="min">Menor valor aceito.</param>
    /// <param name="max">Maior valor aceito.</param>
    /// <exception cref="ArgumentNullException"><paramref name="min"/> ou <paramref name="max"/> é null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="min"/> é maior que <paramref name="max"/>.
    /// </exception>
    /// <example>
    /// <code>
    /// int valida = idade.Ensure().That(i => i.InRange(0, 150)).GetOrThrow();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.Rule> InRange<T, N, L>(this Rules<T, N, L> rules, T min, T max)
        where T : notnull, IComparable<T>
    {
        // `ArgumentNullException.ThrowIfNull` recebe `object`: com um tipo-valor, faria boxing no caminho válido.
        _ = min ?? throw new ArgumentNullException(nameof(min));
        _ = max ?? throw new ArgumentNullException(nameof(max));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(min, max);
        return rules.Check<N, (T Min, T Max)>(
            (min, max),
            static (value, range) => value.CompareTo(range.Min) >= 0 && value.CompareTo(range.Max) <= 0,
            code: "Ensure.InRange");
    }

    /// <summary>Não se aplica a texto, cuja ordem depende da cultura: use <c>LengthInRange</c>.</summary>
    /// <param name="rules">As regras do valor.</param>
    /// <param name="min">Não usado.</param>
    /// <param name="max">Não usado.</param>
    /// <example>
    /// <code>
    /// nome.Ensure().That(n => n.InRange("a", "f")); // não compila (CS0619)
    /// </code>
    /// </example>
    [Obsolete("Em string, use LengthInRange: a ordem de textos depende da cultura.", error: true)]
    public static Rules<string, N, Step.Rule> InRange<N, L>(this Rules<string, N, L> rules, string min, string max)
        => throw new UnreachableException();

    /// <summary>Falha se o número não é maior que zero.</summary>
    /// <example>
    /// <code>
    /// decimal valido = preco.Ensure().That(p => p.Positive()).GetOrThrow();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.Rule> Positive<T, N, L>(this Rules<T, N, L> rules)
        where T : struct, INumber<T>
        => rules.Check<N, ValueTuple>(
            state: default,
            // `T.IsPositive` não serve: ele aceita o zero.
            static (value, _) => value > T.Zero,
            code: "Ensure.Positive");
}
