using Godot;
using System;
using Creeper.Core;


public partial class MultiplayerBoard : GameBoard
{

	    // Inspiration for Message log is from Gwizz - "Godot 4 Multiplayer Chat"  https://www.youtube.com/watch?v=kJ45IAcNLCg

    [Export] public Button SendButton = default!;
    [Export] public LineEdit Message = default!;
    [Export] public TextEdit Messages = default!;

    [Export] public RichTextLabel greenPlayer = default!;
    [Export] public RichTextLabel purplePlayer = default!;

    [Export] public ConfirmationDialog quitDialog = default!;

    
	private bool myTurn = false;
    private string USERNAME = MultiplayerManager.Instance.USERNAME;
    // private string USERNAME = "test";
    private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";
    private const string CONNECT_SCENE = "res://Scenes/Multiplayer/Connect.tscn";


	public override void _Ready()
    {
        _game = new Game();

        if (HolesLayer == null)
            HolesLayer = GetNode<TileMapLayer>("Holes");

        if (TilesLayer == null)
            TilesLayer = GetNode<TileMapLayer>("Tiles");

        HolesLayer.ZAsRelative = false;
        HolesLayer.ZIndex = HolesLayerZIndex;

        BuildOctagonMapsFromTilesLayer();
        RefreshOctagonTilesFromGame();

        BuildHoleMaps();
        SpawnPinsFromGameState();

        if (UndoButton != null)
            UndoButton.Pressed += OnUndoPressed;

        if (MainMenuButton != null)
            MainMenuButton.Pressed += OnMainMenuPressed;

        //-------------------MULTIPLAYER--------------------//
        if (SendButton != null)
            SendButton.Pressed += OnSendButtonPressed;

        //--------------------------------------------------//

        _game.MoveExecuted += MakeMove;

        UpdateGameOverState();
        UpdateUndoButtonState();

        //-------------------MULTIPLAYER--------------------//
        if (Multiplayer.IsServer()) { // Host goes first
			myTurn = true;
			GD.Print("Your turn");
            // greenPlayer.Text = USERNAME;// Set Green name 
            Rpc("SendUsernames", USERNAME);
            
		}

        quitDialog.Confirmed += OnQuitConfirmed;

        //--------------------------------------------------//
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendUsernames(string usr) {
        if (Multiplayer.IsServer()) {
            purplePlayer.Text = usr; // client
            greenPlayer.Text = USERNAME; // host
        }
        else {
            greenPlayer.Text = usr; // host
            purplePlayer.Text = USERNAME; // client
            Rpc("SendUsernames", USERNAME);
        }
    }

	private void OnSendButtonPressed() {
        Rpc("SendMessage", Message.Text, USERNAME);
        Messages.Text += $"{USERNAME}: {Message.Text} \n";
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendMessage(string msg, string user)
    { // Called on the other machine, only ran on other machine
        Messages.Text += $"{user}: {msg} \n"; 
    }

	public override void OnHoleClicked(int holeIndex)
    {
        //-------------------MULTIPLAYER--------------------//
        if (myTurn == false) {
            return;
        }
        //--------------------------------------------------//

        // If no selection yet, only allow selecting a hole with a pin
        if (_selectedFrom == null)
        {
            if (!PinAtHole(holeIndex))
                return;

            if (GetPinOwnerAtHole(holeIndex) != _game.State.ActivePlayer)
                return;

            _selectedFrom = holeIndex;
            HighlightFrom(holeIndex);
            return;
        }

        // Click same hole again -> cancel selection
        if (_selectedFrom == holeIndex)
        {
            _selectedFrom = null;
            ClearHighlights();
            return;
        }

        // Attempt move
        var result = _game.Move(_selectedFrom.Value, holeIndex);

        if (!result.Success)
        {
            GD.Print($"Illegal move: {result.Reason}");
            HighlightIllegal(holeIndex);
            return; // keep FROM selected so user can try again
        }

        // MakeMove will be called automatically via _game.MoveExecuted event
    }

	public override async void MakeMove(int fromHole, int toHole)
    {
        // Animate the moved pin (based on new state)
        await AnimateMove(fromHole, toHole);

        // Clear selection
        _selectedFrom = null;
        ClearHighlights();

        // Ensure view matches truth (captures, etc.)
        RefreshBoardFromGame();
        RefreshOctagonTilesFromGame();

        if (_game.State.Phase == Phase.Playing && _game.CheckWin())
        {
            _game.State.Phase = Phase.GameOver;
            _game.State.EndReason = "WinConditionMet";
        }

        UpdateGameOverState();
        UpdateUndoButtonState();

        //-----------------Multiplayer Additions----------------------//
        if (myTurn) {
             Rpc("SendMove", fromHole, toHole);
            myTurn = false;
        }
        else {
            myTurn = true;
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendMove(int from, int to)
    { // Called on the other machine, only ran on other machine
        _game.Move(from, to);
    }
    //-------------------------------------------------------------//

    public override void OnMainMenuPressed()
    {
        quitDialog.PopupCentered();
    }

    private void OnQuitConfirmed() {
        // Send forfeit rpc
        Rpc("ForfeitReceived");
        GetTree().ChangeSceneToFile(MAIN_MENU_SCENE); // go to main menu
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ForfeitReceived()
    { // Called on the other machine, only ran on other machine
        GD.Print("Opponent has forfeited, you win!");
        // Display victory screen? Accept Dialog? 
        GetTree().ChangeSceneToFile(CONNECT_SCENE); // Return back to Connect Scene
    }
}
