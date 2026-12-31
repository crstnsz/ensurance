namespace Ensurance;

/// <summary>Cria o ramo de um filho (membro ou item), sem erros e com o filho como valor atual.</summary>
internal static class ChildBranch
{
    internal static Rules<TChild, MaybeNull, Step.None> OfReference<TChild>(TChild? child)
        where TChild : class
        => new(child, hasValue: child is not null, errors: null, BranchState.Running);

    internal static Rules<TChild, NotNull, Step.None> OfValue<TChild>(TChild child)
        where TChild : struct
        => new(child, hasValue: true, errors: null, BranchState.Running);

    internal static Rules<TChild, MaybeNull, Step.None> OfNullable<TChild>(TChild? child)
        where TChild : struct
        => new(child.GetValueOrDefault(), child.HasValue, errors: null, BranchState.Running);
}
