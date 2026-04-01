using Creeper.Core;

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
    protected override bool IsMoveAllowed(int fromHole, int toHole)
    {
        if (_beat < 0) return false;

        var pinId = _game.State.HoleOccupantPinId[fromHole];
        if (!pinId.HasValue) return false;

        foreach (var m in _game.GetLegalMoves(_game.State.ActivePlayer))
        {
            if (m.PinId != pinId.Value || m.ToHoleId != toHole) continue;

            if (m.Kind != MoveKind.DiagJumpOverOctagon && m.Kind != MoveKind.DiagJumpOverHomeBase)
                return false;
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
