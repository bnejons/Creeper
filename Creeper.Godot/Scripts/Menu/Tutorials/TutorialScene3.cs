using Creeper.Core;

/// <summary>
/// Scene 3 — Winning: close the chain + orthogonal rule.
///
/// Board layout:
///   P0 pin  at hole 34
///   P1 pin  at hole 22  (bystander — win check fires before draw check, so it's safe)
///   P0 tiles pre-laid at octs 2,3,7,13,18,19,23,24
///
/// The chain already connects home base 1 (via oct 3) through to oct 23/24,
/// but is missing the final tile to reach home base 2 (oct 28 or 22).
///
/// Winning moves from hole 34:
///   34 → 41  over oct 28  (oct 28 adj 23; oct 28 touches home base 2)  ← WIN
///   34 → 26  over oct 22  (oct 22 adj 23; oct 22 touches home base 2)  ← WIN
///
/// Dead-end move that is deliberately blocked by IsMoveAllowed:
///   34 → 28  over oct 23  (oct 23 already P0; lands P0 at hole 28 with no winning
///                           path forward because hole 22 is occupied by P1)
///
/// Beat 0 (auto-timed): explain the orthogonal connection rule.
/// Beat 1:              player makes the winning diagonal jump.
///
/// Adjacency references:
///   AddDiag(b, 34, 41, overOct:28)   ✓
///   AddDiag(b, 26, 34, overOct:22)   ✓  (reversed: 34→26 over oct 22)
///   AddOctAdj(b, 23, 28)             ✓
///   AddOctAdj(b, 22, 23)             ✓
///   HomeBaseTouchesOctagons[2] = {22, 28}  ✓  (P0's second home base)
/// </summary>
public partial class TutorialScene3 : TutorialBase
{
    protected override void SetupBoard()
    {
        var state = BuildTutorialState(
        [
            (holeId: 34, owner: 0),   // pin 0 — P0
            (holeId: 22, owner: 1),   // pin 1 — P1 bystander
        ],
        [
            // Nearly-complete chain from home base 1 toward home base 2.
            (octId:  2, shade: Shade.Light),
            (octId:  3, shade: Shade.Light),
            (octId:  7, shade: Shade.Light),
            (octId: 13, shade: Shade.Light),
            (octId: 18, shade: Shade.Light),
            (octId: 19, shade: Shade.Light),
            (octId: 23, shade: Shade.Light),
            (octId: 24, shade: Shade.Light),
            // oct 28 and oct 22 are absent — one of them must be placed to win.
        ]);
        _game = new Game(state, BoardDefinition_Manual.Create());
    }

    // No interaction is allowed during the explanation beat (beat 0).
    // During beat 1 only diagonal jumps over unowned octagons are permitted,
    // which ensures both available moves are winning and the player can't
    // land in the dead-end at hole 28 (over the already-claimed oct 23).
    protected override bool IsMoveAllowed(int fromHole, int toHole)
    {
        if (_beat < 1) return false;

        var pinId = _game.State.HoleOccupantPinId[fromHole];
        if (!pinId.HasValue) return false;

        foreach (var m in _game.GetLegalMoves(_game.State.ActivePlayer))
        {
            if (m.PinId != pinId.Value || m.ToHoleId != toHole) continue;

            if (m.Kind != MoveKind.DiagJumpOverOctagon && m.Kind != MoveKind.DiagJumpOverHomeBase)
                return false;

            // Block jumps over octagons already owned by P0.
            // Those moves don't extend the chain and can strand the pin.
            if (m.OverOctagonId >= 0 && _game.State.OctagonTop[m.OverOctagonId] == Shade.Light)
                return false;

            return true;
        }
        return false;
    }

    protected override void OnBeatAdvanced(int beat)
    {
        switch (beat)
        {
            case 0:
                SetPrompt(
                    "Tiles connect left/right or up/down — not diagonally! " +
                    "Your green chain runs from one corner almost to the other. One tile is missing.");
                // Auto-advance so the player can read before acting.
                GetTree().CreateTimer(4.0f).Timeout += AdvanceBeat;
                break;
            case 1:
                SetPrompt("Jump your green pin to place the missing tile and close the chain to win!");
                break;
        }
    }

    protected override void OnMoveCompleted(int fromHole, int toHole, MoveKind kind)
    {
        if (_game.State.Phase == Phase.GameOver && _game.State.WinnerPlayer == 0)
        {
            CompleteScene("You win! Your tiles connect the two corners — that's how Creeper is won!");
        }
    }
}
