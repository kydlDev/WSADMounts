// MountFunction.cs - the parts of WSADMounts a player can switch off for one mount

namespace WSADMounts.Features.Riding.Domain;

/// <summary>The parts of WSADMounts that act on a mount; each can be switched off for one mount prefab.</summary>
internal enum MountFunction
{
    /// <summary>Steering with all movement keys, walking backwards, faster acceleration, turning and stop.</summary>
    Controls,

    /// <summary>Space makes the mount jump.</summary>
    Jump,

    /// <summary>Attack and secondary attack make the mount attack.</summary>
    Attack,

    /// <summary>The faster sprint (and the switch that stops the mount from running).</summary>
    Sprint
}
