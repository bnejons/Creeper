using System.Collections.Generic;

namespace Creeper.Core;

public sealed class GameState
{
    public Phase Phase { get; set; } = Phase.Setup;

    public int ActivePlayer { get; set; } = 0; // 0 = Light, 1 = Dark
    // For AI and networked play
    public int MachinePlayer { get; set; } = -1; // -1 = human vs human, 0 = machine is Light, 1 = machine is Dark
    public Shade[] PlayerShade { get; } = { Shade.Light, Shade.Dark };

    public PinState[] Pins { get; set; } = System.Array.Empty<PinState>(); // both players' pins
    public int?[] HoleOccupantPinId { get; set; } = System.Array.Empty<int?>(); // holeId -> pinId or null

    // Octagons: only “top shade” matters for win path
    public Shade?[] OctagonTop { get; set; } = System.Array.Empty<Shade?>(); // octId -> top shade or null

    public int? WinnerPlayer { get; set; } = null;
    public string? EndReason { get; set; } = null;

    public int TurnNumber { get; set; } = 0;
}

public sealed class PinState
{
    public int PinId { get; set; }
    public int OwnerPlayer { get; set; } // 0/1
    public int HoleId { get; set; }
    public bool Captured { get; set; }
}
