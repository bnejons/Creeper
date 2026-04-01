using Creeper.Core;

public partial class TutorialScene1 : TutorialBase
{
    private int _diagJumpsCompleted = 0;

    protected override void SetupBoard()
    {
        // P0 pin at hole 14 (row 2, col 2).
        // P1 pin at hole 44 (row 5, col 5) — present so the game never draws on "no moves".
        var state = BuildTutorialState(
        [
            (holeId: 14, owner: 0),
            (holeId: 44, owner: 1),
        ]);
        _game = new Game(state, BoardDefinition_Manual.Create());
    }

    protected override bool IsMoveAllowed(int fromHole, int toHole)
    {
        // Only diagonal-over-octagon jumps count in this lesson.
        var kind = GetMoveKind(fromHole, toHole);
        return kind == MoveKind.DiagJumpOverOctagon;
    }

    protected override void OnBeatAdvanced(int beat)
    {
        switch (beat)
        {
            case 0:
                SetPrompt("Click your green pin, then click a space accross from a tile to jump!");
                break;
            case 1:
                SetPrompt("You claimed the tile you jumped over! Make one more diagonal jump.");
                break;
        }
    }

    protected override void OnMoveCompleted(int fromHole, int toHole, MoveKind kind)
    {
        if (kind != MoveKind.DiagJumpOverOctagon)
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
