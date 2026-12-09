// MountAttackStyle.cs - how the keys of a mount with several attacks work

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     How the keys of a mount with several attacks work (player setting [General] Mount Attack Keys, user 2026-12-09).
///     A mount's first attack is its light attack on the attack key either way.
/// </summary>
internal enum MountAttackStyle
{
    /// <summary>
    ///     The secondary attack key does the mount's other attacks in turn, one per press (Moose: Hooves, then Horn
    ///     sweep, then Hooves ...).
    /// </summary>
    Cycle = 0,

    /// <summary>
    ///     Each attack has its own key: attack = light attack, secondary attack = the second attack, the Tertiary
    ///     Attack Key = the third attack.
    /// </summary>
    OwnKeys = 1
}
