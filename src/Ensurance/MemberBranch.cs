namespace Ensurance;

/// <summary>Cria o ramo de um membro, sem erros e com o membro como valor atual.</summary>
internal static class MemberBranch
{
    internal static Rules<TMember, MaybeNull, Step.None> OfReference<TMember>(TMember? member)
        where TMember : class
        => new(member, hasValue: member is not null, errors: null, BranchState.Running);

    internal static Rules<TMember, NotNull, Step.None> OfValue<TMember>(TMember member)
        where TMember : struct
        => new(member, hasValue: true, errors: null, BranchState.Running);

    internal static Rules<TMember, MaybeNull, Step.None> OfNullable<TMember>(TMember? member)
        where TMember : struct
        => new(member.GetValueOrDefault(), member.HasValue, errors: null, BranchState.Running);
}
