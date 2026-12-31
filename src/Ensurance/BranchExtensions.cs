using System.Runtime.CompilerServices;

namespace Ensurance;

/// <summary>
/// Ramos: a validação de uma parte do valor. Os de um membro tipo-valor ficam em <see cref="BranchValueExtensions"/>.
/// </summary>
/// <example>
/// <code>
/// var resultado = pedido.Ensure().That(p => p.Member(x => x.Nome, n => n.Filled())).ToResult();
/// </code>
/// </example>
public static class BranchExtensions
{
    /// <summary>
    /// Valida um membro de referência num ramo independente, tratado sempre como anulável. Um erro crítico do membro para
    /// só o ramo dele: os outros membros e o valor atual continuam.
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
    /// // o erro do Cep tem Path = "pedido.Entrega.Cep"
    /// var resultado = pedido.Ensure()
    ///     .That(p => p
    ///         .Member(x => x.Nome, n => n.Filled())
    ///         .Member(x => x.Entrega, e => e.NotNull().Member(x => x.Cep, c => c.Filled())))
    ///     .ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Member<T, N, L, TMember, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, TMember?> selector,
        Func<Rules<TMember, MaybeNull, Step.None>, Rules<TMember, TNullability, TStep>> member,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TMember : class
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(member);
        return rules.ValidateMember(
            (Selector: selector, Member: member),
            static (value, branch) => branch.Member(MemberBranch.OfReference(branch.Selector(value))).Errors,
            expression);
    }
}
