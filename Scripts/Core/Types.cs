using System;
using System.Collections.Generic;

namespace Creeper.Core;

public enum Shade { Light, Dark }
public enum Phase { Setup, Playing, GameOver }

public enum MoveKind { Step, DiagJumpOverOctagon, DiagJumpOverHomeBase, CaptureJump }

public readonly record struct Move(int PlayerIndex, int PinId, int ToHoleId, MoveKind Kind,
    int OverOctagonId = -1, int OverHoleId = -1);
