using System.Runtime.CompilerServices;

namespace Ensurance;

/// <summary>
/// Ramos de membros tipo-valor. Fica separada de <see cref="BranchExtensions"/> porque as assinaturas só diferem nas
/// restrições dos parâmetros de tipo, e o C# não aceita isso na mesma classe.
/// </summary>
/// <example>
/// <code>
/// var resultado = pedido.Ensure().That(p => p.Member(x => x.Total, t => t.Positive())).ToResult();
/// </code>
/// </example>
public static class BranchValueExtensions
{
    /// <summary>
    /// Valida um membro tipo-valor num ramo independente. Um erro crítico do membro para só o ramo dele: os outros membros e
    /// o valor atual continuam.
    /// </summary>
    /// <param name="rules">As regras do valor atual.</param>
    /// <param name="selector">O membro. O texto do seletor vira o caminho dos erros. Não roda quando o valor é null.</param>
    /// <param name="member">As regras do membro.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto do seletor; não informe.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="selector"/> ou <paramref name="member"/> é null, mesmo que o valor também seja.
    /// </exception>
    /// <example>
    /// <code>
    /// // o erro tem Path = "pedido.Total"
    /// var resultado = pedido.Ensure().That(p => p.Member(x => x.Total, t => t.Positive())).ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Member<T, N, L, TMember, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, TMember> selector,
        Func<Rules<TMember, NotNull, Step.None>, Rules<TMember, TNullability, TStep>> member,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TMember : struct
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(member);
        return rules.ValidateMember(
            (Selector: selector, Member: member),
            static (value, branch) => branch.Member(MemberBranch.OfValue(branch.Selector(value))).Errors,
            expression);
    }

    /// <summary>
    /// Valida um membro tipo-valor anulável num ramo independente. Um erro crítico do membro para só o ramo dele: os outros
    /// membros e o valor atual continuam.
    /// </summary>
    /// <param name="rules">As regras do valor atual.</param>
    /// <param name="selector">O membro. O texto do seletor vira o caminho dos erros. Não roda quando o valor é null.</param>
    /// <param name="member">As regras do membro.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto do seletor; não informe.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="selector"/> ou <paramref name="member"/> é null, mesmo que o valor também seja.
    /// </exception>
    /// <example>
    /// <code>
    /// var resultado = pedido.Ensure()
    ///     .That(p => p.Member(x => x.Desconto, d => d.NotNull().InRange(0, 100)))
    ///     .ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Member<T, N, L, TMember, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, TMember?> selector,
        Func<Rules<TMember, MaybeNull, Step.None>, Rules<TMember, TNullability, TStep>> member,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TMember : struct
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(member);
        return rules.ValidateMember(
            (Selector: selector, Member: member),
            static (value, branch) => branch.Member(MemberBranch.OfNullable(branch.Selector(value))).Errors,
            expression);
    }
}
