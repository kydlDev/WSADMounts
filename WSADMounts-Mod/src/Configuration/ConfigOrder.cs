// ConfigOrder.cs - the order tag that BepInEx's Configuration Manager (F1) reads to sort the settings

using System.Diagnostics.CodeAnalysis;
using BepInEx.Configuration;
using KydlCore.Common;
using WSADMounts.Core;

namespace WSADMounts.Configuration;

/// <summary>
///     The tag BepInEx's Configuration Manager (F1) reads: <c>Order</c> sets where a setting sits inside its category,
///     a HIGHER number is HIGHER in the list (default 0). The KY hub settings tab (F6) lists a category in the order
///     the entries are bound instead, so the same order is kept by binding them in that order (user 2026-11-17:
///     [General] Enable Mod is the first setting of every mod, in both menus).
/// </summary>
[SuppressMessage("Major Code Smell",
    "S3059:Types should not have members with visibility set higher than the type's visibility",
    Justification = "BepInEx's Configuration Manager reads the public field Order by reflection")]
internal sealed class ConfigurationManagerAttributes
{
    public int? Order;
}

/// <summary>
///     Descriptions that carry the F1 order tag. <see cref="First(string)" /> = top of its category,
///     <see cref="Last" /> = bottom of it.
/// </summary>
internal static class ConfigOrder
{
    internal const int FirstOrder = 1000, LastOrder = -1000;

    /// <summary>
    ///     The first entry of its category.
    /// </summary>
    internal static ConfigDescription First(string description)
    {
        var result =
            new ConfigDescription(description, null, new ConfigurationManagerAttributes { Order = FirstOrder });
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"ConfigOrder.First: returns a description with order {FirstOrder} ({RuleLog.Shown(description)})");
        }

        {
            ConfigDescription returnedAt39 = result;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ConfigOrder.First: returns {returnedAt39} (line 39)");
            }

            return returnedAt39;
        }
    }

    /// <summary>The last entry of its category.</summary>
    internal static ConfigDescription Last(string description)
    {
        var result = new ConfigDescription(description, null, new ConfigurationManagerAttributes { Order = LastOrder });
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"ConfigOrder.Last: returns a description with order {LastOrder} ({RuleLog.Shown(description)})");
        }

        {
            ConfigDescription returnedAt52 = result;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ConfigOrder.Last: returns {returnedAt52} (line 52)");
            }

            return returnedAt52;
        }
    }
}
