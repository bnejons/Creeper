using System;
using System.Collections.Generic;

namespace Creeper.Core;

public enum Shade { Light, Dark }
public enum Phase { Setup, Playing, GameOver }

public enum MoveKind { Step, DiagJumpOverOctagon, DiagJumpOverHomeBase, CaptureJump }

public record MoveResult(bool Success, string Reason)
{
    public static MoveResult Ok() => new(true, "");
    public static MoveResult Illegal(string reason) => new(false, reason);
}


public readonly record struct Move(int PlayerIndex, int PinId, int ToHoleId, MoveKind Kind,
    int OverOctagonId = -1, int OverHoleId = -1);
