using Creeper.Core;

/// <summary>
/// Scene 2 — Using pins: convert an opponent tile, then capture an opponent pin.
///
/// Board layout:
///   P0 pin  at hole 14
///   P1 pin  at hole 29  (capture target — beat 1)
///   P1 tile at oct  12  (conversion target — beat 0)
///
/// Beat 0: P0 jumps 14 → 22 over oct 12, converting the purple tile to green.
/// Beat 1: P0 jumps 22 → 36 over hole 29, capturing the purple pin.
///
/// Adjacency reference used for capture validation:
///   AddCapture(b, from:22, to:36, overHole:29)  ✓
///   AddDiag   (b, 14, 22, overOct:12)            ✓
/// </summary>
public partial class TutorialScene2 : TutorialBase
{
    protected override void SetupBoard()
    {
        var state = BuildTutorialState(
        [
            (holeId: 14, owner: 0),   // pin 0 — P0
            (holeId: 29, owner: 1),   // pin 1 — P1 (capture target; also keeps P1 legal moves alive)
        ],
        [
            (octId: 12, shade: Shade.Dark),   // pre-placed purple tile
        ]);
        _game = new Game(state, BoardDefinition_Manual.Create());
    }

    protected override bool IsMoveAllowed(int fromHole, int toHole)
    {
        return _beat switch
        {
            // Beat 0: guide the player to the one specific conversion jump.
            0 => fromHole == 14 && toHole == 22,
            // Beat 1: only capture jumps — prevents stepping away from the target.
            1 => GetMoveKind(fromHole, toHole) == MoveKind.CaptureJump,
            _ => false,
        };
    }

    protected override void OnBeatAdvanced(int beat)
    {
        switch (beat)
        {
            case 0:
                SetPrompt("A purple tile is blocking your path! Jump your green pin diagonally over it to flip it to your colour.");
                break;
            case 1:
                SetPrompt("Tile flipped! Now jump in a straight line over the purple pin to capture it.");
                break;
        }
    }

    protected override void OnMoveCompleted(int fromHole, int toHole, MoveKind kind)
    {
        if (_beat == 0 && kind == MoveKind.DiagJumpOverOctagon)
        {
            AdvanceBeat();
            return;
        }

        if (_beat == 1 && kind == MoveKind.CaptureJump)
        {
            CompleteScene("Pin captured! You now know how to flip tiles and take opponent pins.");
        }
    }
}
