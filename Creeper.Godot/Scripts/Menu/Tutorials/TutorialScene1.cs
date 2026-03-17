using Creeper.Core;

/// <summary>
/// Scene 1 — Placing tiles via the diagonal jump mechanic.
/// P0 pin starts at hole 14. Player must make two diagonal jumps.
/// </summary>
public partial class TutorialScene1 : TutorialBase
{
    private int _diagJumpsCompleted = 0;

    protected override void SetupBoard()
    {
        // P0 pin at hole 14 (row 2, col 2).
        // P1 pin at hole 30 (row 4, col 4) — present so the game never draws on "no moves".
        var state = BuildTutorialState(
        [
            (holeId: 14, owner: 0),
            (holeId: 30, owner: 1),
        ]);
        _game = new Game(state, BoardDefinition_Manual.Create());
    }

    protected override bool IsMoveAllowed(int fromHole, int toHole)
    {
        // Only diagonal-over-octagon jumps count in this lesson.
        var kind = GetMoveKind(fromHole, toHole);
        return kind == MoveKind.DiagJumpOverOctagon || kind == MoveKind.DiagJumpOverHomeBase;
    }

    protected override void OnBeatAdvanced(int beat)
    {
        switch (beat)
        {
            case 0:
                SetPrompt("Click your green pin, then click a space two holes away diagonally to jump!");
                break;
            case 1:
                SetPrompt("A tile appeared where you jumped over! Make one more diagonal jump.");
                break;
        }
    }

    protected override void OnMoveCompleted(int fromHole, int toHole, MoveKind kind)
    {
        if (kind != MoveKind.DiagJumpOverOctagon && kind != MoveKind.DiagJumpOverHomeBase)
            return;

        _diagJumpsCompleted++;

        if (_diagJumpsCompleted == 1)
        {
            AdvanceBeat();
            return;
        }

        CompleteScene("Nice work! Diagonal jumps place tiles that claim your territory.");
    }
}
