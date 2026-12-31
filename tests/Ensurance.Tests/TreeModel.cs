using System.Collections.Immutable;
using static Ensurance.Tests.ChainModel;

namespace Ensurance.Tests;

/// <summary>
/// Modelo ingênuo dos ramos: diz os erros, em ordem e com o caminho, de uma árvore de <c>Member</c> sobre texto, escrito a
/// partir da spec e sem usar código da biblioteca (design D24).
/// </summary>
internal static class TreeModel
{
    internal enum TextMember
    {
        Tail,
        Reversed,
    }

    internal enum NumberMember
    {
        Length,
        FirstDigit,
    }

    internal abstract record TreeStep;

    /// <summary>Uma regra sobre o valor do próprio ramo.</summary>
    internal sealed record RuleStep(RuleCall Call) : TreeStep;

    /// <summary>Um <c>Member</c> de texto, com os passos do ramo dele.</summary>
    internal sealed record TextStep(TextMember Member, TreeStep[] Steps) : TreeStep;

    /// <summary>Um <c>Member</c> de tipo-valor, com a regra <c>InRange(1, Max)</c>.</summary>
    internal sealed record NumberStep(NumberMember Member, int Max, bool IsCritical) : TreeStep;

    private sealed record Branch(string? Value, string Path, ImmutableList<string> Errors, bool IsStopped);

    /// <summary>Os erros da árvore e, se nenhum crítico foi do próprio valor da raiz, o do estágio depois do <c>Modify</c>.</summary>
    internal static string Run(string? value, string path, TreeStep[] steps, string errorAfterModify)
    {
        var root = RunBranch(value, path, steps);

        return string.Join(", ", root.IsStopped ? root.Errors : root.Errors.Add($"{path} {errorAfterModify}"));
    }

    /// <summary>O texto sem o primeiro caractere, ou null quando não sobra nada.</summary>
    internal static string? Tail(this string text) => text.Length > 1 ? text[1..] : null;

    internal static string Reversed(string text) => string.Concat(text.Reverse());

    /// <summary>O primeiro caractere como número, ou null quando ele não é um dígito.</summary>
    internal static int? FirstDigit(this string text)
        => text.Length > 0 && char.IsAsciiDigit(text[0]) ? text[0] - '0' : null;

    private static Branch RunBranch(string? value, string path, TreeStep[] steps)
        => steps.Aggregate(new Branch(value, path, Errors: [], IsStopped: false), Apply);

    private static Branch Apply(Branch branch, TreeStep step) => (branch, step) switch
    {
        ({ IsStopped: true }, _)                   => branch,
        (_, RuleStep { Call: var call })           => Evaluate(branch, call),
        ({ Value: { } value }, TextStep text)      => AddChild(branch, RunText(value, branch.Path, text)),
        ({ Value: { } value }, NumberStep number)  => AddChild(branch, RunNumber(value, branch.Path, number)),
        _                                          => branch,
    };

    private static Branch Evaluate(Branch branch, RuleCall call)
        => IsApproved(call, branch.Value)
            ? branch
            : branch with
            {
                Errors = branch.Errors.Add($"{branch.Path} {DescribeFailure(call)}"),
                IsStopped = StopsBranch(call),
            };

    private static Branch AddChild(Branch parent, IEnumerable<string> childErrors)
        => parent with { Errors = parent.Errors.AddRange(childErrors) };

    private static IEnumerable<string> RunText(string value, string path, TextStep step) => step.Member switch
    {
        TextMember.Tail     => RunBranch(value.Tail(), $"{path}.Tail()", step.Steps).Errors,
        TextMember.Reversed => RunBranch(Reversed(value), $"{path}.Reversed(x)", step.Steps).Errors,
        _                   => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    private static IEnumerable<string> RunNumber(string value, string path, NumberStep step) => step.Member switch
    {
        NumberMember.Length     => CheckNumber(value.Length, $"{path}.Length", step),
        NumberMember.FirstDigit => CheckNumber(value.FirstDigit(), $"{path}.FirstDigit()", step),
        _                       => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    private static IEnumerable<string> CheckNumber(int? value, string path, NumberStep step)
        => value is null || (value >= 1 && value <= step.Max)
            ? []
            : [$"{path} {Describe("Ensure.InRange", step.IsCritical)}"];
}
