// RideTuningRules.cs - the movement values a ridden mount gets

using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The movement values a ridden mount gets (D-037, user 2026-11-25: faster sprint with less stamina drain, faster
///     acceleration and turning, all adjustable; D-039: a stronger jump, adjustable): the prefab's own values times the
///     factors. The sprint factors apply only while Enable Mount Sprint is on (off: the mount cannot run, D-037). Pure
///     (unit-tested in tests/Unit/RideTuningRulesTests.cs).
/// </summary>
internal static class RideTuningRules
{
    /// <summary>
    ///     Expected outcome: every value of <paramref name="own" /> times its factor; a factor below 0 counts as 0.
    /// </summary>
    internal static RideTuning Tune(RideTuning own, RideFactors factors)
    {
        float sprint = factors.SprintOn ? NotNegative(factors.SprintSpeed) : 1f;
        float stamina = factors.SprintOn ? NotNegative(factors.SprintStamina) : 1f;
        float turn = NotNegative(factors.Turn);
        var result = new RideTuning(
            own.Acceleration * NotNegative(factors.Acceleration),
            own.TurnSpeed * turn,
            own.RunTurnSpeed * turn,
            own.RunSpeed * sprint,
            own.RunStaminaDrain * stamina,
            own.JumpForce * NotNegative(factors.Jump));

        // Stryker disable once all : only decides whether the debug line is written
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"RideTuningRules.Tune: own {RuleLog.Shown(own)}, {RuleLog.Shown(factors)} -> {RuleLog.Shown(result)}");
        }

        {
            RideTuning returnedAt36 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RideTuningRules.Tune:36", LogPace.Often,
                    $"RideTuningRules.Tune: returns {returnedAt36} (line 36)");
            }

            return returnedAt36;
        }
    }

    /// <summary>
    ///     Instant stop (D-041, user 2026-11-25: "I want stop to be instant and to be able to precision stop on a
    ///     spot"): a mount is held still while it is ridden, its saddle command is Stop (or it has no control
    ///     direction) and it stands on the ground - never in the air (a jump keeps its arc). Expected outcome: true
    ///     exactly in that case.
    /// </summary>
    internal static bool HoldStill(bool ridden, bool stopCommand, bool onGround)
    {
        bool hold = ridden && stopCommand && onGround;
        // Stryker disable once all : only decides whether the debug line is written
        if (RuleLog.Due("RideTuningRules.HoldStill", LogPace.Often))
        {
            RuleLog.Verbose(
                $"RideTuningRules.HoldStill(ridden={ridden}, stop={stopCommand}, onGround={onGround}) -> {hold}");
        }

        {
            bool returnedAt55 = hold;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RideTuningRules.HoldStill:55", LogPace.Often,
                    $"RideTuningRules.HoldStill: returns {returnedAt55} (line 55)");
            }

            return returnedAt55;
        }
    }

    // Stryker disable once Equality : a factor of exactly 0 stays 0 whether it is compared with "<" or "<="
    private static float NotNegative(float factor)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideTuningRules.NotNegative", LogPace.Often,
                $"RideTuningRules.NotNegative(factor={factor})");
        }

        {
            float returnedAt62 = factor < 0f ? 0f : factor;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RideTuningRules.NotNegative:62", LogPace.Often,
                    $"RideTuningRules.NotNegative: returns {returnedAt62} (line 62)");
            }

            return returnedAt62;
        }
    }
}
