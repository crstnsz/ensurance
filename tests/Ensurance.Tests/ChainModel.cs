using System.Collections.Immutable;

namespace Ensurance.Tests;

/// <summary>
/// Modelo ingênuo da gravidade: diz o que uma cadeia sobre texto deve devolver, escrito a partir da spec e sem usar
/// código da biblioteca (design D24).
/// </summary>
internal static class ChainModel
{
    internal enum RuleName
    {
        NotNull,
        Filled,
        MinLength,
        MaxLength,
        OnlyDigits,
    }

    /// <summary>Uma regra da cadeia; <c>Limit</c> só vale para as regras de tamanho.</summary>
    internal sealed record RuleCall(RuleName Rule, int Limit, bool IsCritical);

    /// <summary>
    /// O que se observa no fim: os erros em ordem, com <c>!</c> nos críticos, e o valor, só quando não há erros.
    /// </summary>
    internal sealed record Outcome(string Errors, string? Value);

    private sealed record State(string? Value, ImmutableList<string> Errors, bool IsStopped);

    internal static Outcome Run(string? value, IEnumerable<RuleCall[]> stages)
    {
        var final = stages.Aggregate(
            new State(value, Errors: [], IsStopped: false),
            static (state, stage) => stage.Aggregate(state with { IsStopped = false }, Apply));

        return new(string.Join(", ", final.Errors), final.Errors.IsEmpty ? final.Value : null);
    }

    private static State Apply(State state, RuleCall call)
        => state.IsStopped ? state : Evaluate(state, call);

    private static State Evaluate(State state, RuleCall call)
        => IsApproved(call, state.Value)
            ? state
            : state with { Errors = state.Errors.Add(DescribeFailure(call)), IsStopped = StopsBranch(call) };

    internal static bool StopsBranch(RuleCall call)
        => call.IsCritical || call.Rule is RuleName.NotNull or RuleName.Filled;

    internal static string DescribeFailure(RuleCall call)
        => Describe(CodeOf(call.Rule), StopsBranch(call));

    internal static bool IsApproved(RuleCall call, string? value) => (call.Rule, value) switch
    {
        (RuleName.NotNull, _)               => value is not null,
        (RuleName.Filled, _)                => value is not null && value.Any(static c => c != ' '),
        (_, null)                           => true,
        (RuleName.MinLength, { } text)      => text.Length >= call.Limit,
        (RuleName.MaxLength, { } text)      => text.Length <= call.Limit,
        (RuleName.OnlyDigits, { } text)     => text.Length > 0 && text.All(char.IsAsciiDigit),
        _                                   => throw new ArgumentOutOfRangeException(nameof(call)),
    };

    private static string CodeOf(RuleName rule)
        => rule == RuleName.OnlyDigits ? "Ensure.Matches" : $"Ensure.{rule}";

    internal static string Describe(string code, bool isCritical)
        => isCritical ? $"{code}!" : code;
}
