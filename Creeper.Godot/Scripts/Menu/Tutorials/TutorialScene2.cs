using Creeper.Core;

public partial class TutorialScene2 : TutorialBase
{
    protected override void SetupBoard()
    {
        var state = BuildTutorialState(
        [
            (holeId: 14, owner: 0),   // pin 0 — P0
            (holeId: 29, owner: 1),   // pin 1 — P1 (capture target; also keeps P1 legal moves alive)
            (holeId: 44, owner: 1),   // pin 2 — P1 bystander (prevents "no moves" draw)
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
                SetPrompt("A purple tile is blocking your path!\nJump your green pin diagonally over it to flip it to your color.");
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
