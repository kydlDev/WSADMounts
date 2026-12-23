// RideVector.cs - a flat world direction (x, z) of the steering rule

using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>A flat world direction or input pair: X = right (world x), Z = forward (world z). No game types.</summary>
internal readonly record struct RideVector
{
    internal RideVector(float x, float z)
    {
        X = x;
        Z = z;

        if (RuleLog.Take("RideVector.ctor", LogPace.Often))
        {
            RuleLog.Verbose($"RideVector: x={x}, z={z} (one sample every 2 s)");
        }
    }

    /// <summary>The x part (right).</summary>
    internal float X { get; }

    /// <summary>The z part (forward).</summary>
    internal float Z { get; }
}
