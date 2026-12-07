using UnityEngine;
using System;

public static class LudoRules
{
    public const int TrackLength = 52;
    public const int HomeLength = 6;
    public const int TokensPerPlayer = 4;

    // Relative track starts for Red, Green, Yellow, Blue.
    public static readonly int[] StartOffsets = { 0, 13, 26, 39 };

    // Standard safe squares (common cross-style board positions).
    public static readonly int[] SafeSquares = { 0, 8, 13, 21, 26, 34, 39, 47 };

    public static bool IsSafeSquare(int absoluteTrackIndex)
    {
        int p = (absoluteTrackIndex % TrackLength + TrackLength) % TrackLength;
        foreach (int safe in SafeSquares) if (safe == p) return true;
        return false;
    }

    public static bool CanLeaveYard(int dice) => dice == 6;

    public static bool CanMoveFromProgress(int progress, int dice)
    {
        if (dice < 1 || dice > 6 || progress >= TrackLength + HomeLength) return false;
        if (progress < 0) return dice == 6;
        return progress + dice <= TrackLength + HomeLength;
    }

    public static int GetAbsoluteTrackIndex(int playerIndex, int progress)
    {
        if (playerIndex < 0 || playerIndex >= 4 || progress < 0 || progress >= TrackLength) return -1;
        return (StartOffsets[playerIndex] + progress) % TrackLength;
    }

    public static bool IsFinished(int progress) => progress == TrackLength + HomeLength;
}
