// GameClock.cs - game-side clock for pure code

using KydlCore.Core;
using UnityEngine;

namespace WSADMounts.Integrations.Valheim;

/// <summary>Game-side clock for pure code: Unity's Time.time (seconds since the game started).</summary>
internal sealed class GameClock : IClock
{
    public float Now => Time.time;
}
