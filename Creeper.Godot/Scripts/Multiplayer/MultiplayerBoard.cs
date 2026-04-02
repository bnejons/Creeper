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

    [Export] public WhosTurnLabel turnLabel; 

    [Export] public Label notificationLabel;
    [Export] public Control notificationControl; 
    [Export] public Button notificationButton;
    [Export] public Control fullScreenControl;

	
	private bool myTurn = false;
	private static bool firstPlayer = false; // To determine who is who, first player will be Host default
    private static string boogey = "no winner yet";
    private static bool firstGame = true; // Determine if host goes first, or we change it dynamically

	// private string USERNAME = MultiplayerManager.Instance.USERNAME;
	private string USERNAME = "Guesttest"; // For testing purposes obviously

	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";
	private const string CONNECT_SCENE = "res://Scenes/Multiplayer/Connect.tscn";

    private bool ThisPlayerReady = false; // Set to true if we select rematch
    private bool OtherPlayerReady = false; // Set to true if other player want's to rematch

	public override void _Ready()
	{
        GetTree().Paused = false; // So restarting the game works
        GD.Print($"{boogey} won the previous game");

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

		//-------------------MULTIPLAYER--------------------//
		UndoButton.QueueFree();
		//--------------------------------------------------//

		if (MainMenuButton != null)
			MainMenuButton.Pressed += OnMainMenuPressed;

		//-------------------MULTIPLAYER--------------------//
		if (SendButton != null)
			SendButton.Pressed += OnSendButtonPressed;

		//--------------------------------------------------//

		_game.MoveExecuted += MakeMove;

		UpdateGameOverState();
		UpdateUndoButtonState();

		//----------------------------UI----------------------------------//
		// _pauseMenu = GetNode<Control>("UI/PauseMenu");

		// var resume = GetNode<Button>("UI/PauseMenu/Center/MenuPanel/VBox/ResumeButton");
		// var mainMenuPause = GetNode<Button>("UI/PauseMenu/Center/MenuPanel/VBox/MainMenuButton");

		// resume.Pressed += OnResumePressed;
		// mainMenuPause.Pressed += OnMainMenuPressed; // OnMainMenuPausePressed;

        var restartGameOver = GetNode<Button>("UI/GameOverMenu/Center/MenuPanel/VBox/RestartButton");
		var mainMenuGameOver = GetNode<Button>("UI/GameOverMenu/Center/MenuPanel/VBox/MainMenuButton");

		//----------------------------------------------------------------//


		//-------------------MULTIPLAYER--------------------//

        restartGameOver.Pressed += RestartGame; 
        mainMenuGameOver.Pressed += LeaveGameOver;

		Message.TextSubmitted += OnEnterMessage;

        if (firstGame) { // Only called on the very first match, on rematch this is false
            if (Multiplayer.IsServer()) { // Host goes first
                myTurn = true;
                firstPlayer = true;
                GD.Print("Your turn");
                PlayTurnAnimation();
                // greenPlayer.Text = USERNAME;// Set Green name 
                Rpc("SendUsernames", USERNAME);
            }
        }
        else {
            firstPlayer = !firstPlayer; 
            GD.Print("Switching first player, this is a rematch");
            if (firstPlayer) {
                myTurn = true;
                Rpc("SendUsernames", USERNAME);
            }
        }
		

		quitDialog.Confirmed += OnQuitConfirmed;
        Multiplayer.PeerDisconnected += OnPlayerDisconnected; // Handle disconnects 
        notificationButton.Pressed += OnNotiicationButtonPressed; // Return to menu after notifications


		UpdateUsernameUI(); 

		//--------------------------------------------------//
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void SendUsernames(string usr) {
		if (firstPlayer) { // Green is first
			purplePlayer.Text = usr; 
			greenPlayer.Text = USERNAME; 
		}
		else {
			greenPlayer.Text = usr; 
			purplePlayer.Text = USERNAME; 
			Rpc("SendUsernames", USERNAME);
		}
	}

	private void OnEnterMessage(string s) {
		Rpc("SendMessage", Message.Text, USERNAME);
		Messages.Text += $"{USERNAME}: {Message.Text} \n";
		Message.Text = "";
		CallDeferred(nameof(Refocus));
	}
	// ChatGPT helped come up with this solution because of a timing issue with processing the message and then refocusing
	private void Refocus()
	{
    	Message.GrabFocus();
	}

    private void OnPlayerDisconnected(long id) {
        GD.Print("Player disconnected from me");
        if (Multiplayer.MultiplayerPeer != null) {
            Disconnect();
        }   

        var name = "opponent"; 

        if (firstPlayer) {
            name = purplePlayer.Text;
        }
        else {
            name = greenPlayer.Text;
        }

        DisplayNotification($"{name} has disconnected");
    }

    private void Disconnect() {
        GD.Print("I'm disconnecting");
        if (Multiplayer.MultiplayerPeer != null) {
            Multiplayer.MultiplayerPeer.Close();
            Multiplayer.MultiplayerPeer = null;
        }
    }

    public void DisplayNotification(string note) {
        fullScreenControl.Visible = true;
        fullScreenControl.MouseFilter = Control.MouseFilterEnum.Stop;
        notificationControl.Visible = true;
        notificationLabel.Text = note;
    }

    private void OnNotiicationButtonPressed() {
		GetTree().ChangeSceneToFile(CONNECT_SCENE); 
    }
    
	// Learned how tween works from this wiki -- https://docs.godotengine.org/en/stable/classes/class_tween.html#class-tween-method-bind-node
	// ChatGPT also helped create this function to move a label across the screen
    public void PlayTurnAnimation()
    {
        // Reset starting position (off-screen left for example)
        turnLabel.Position = new Vector2(-300, Position.Y);

        var tween = GetTree().CreateTween();

        turnLabel.Modulate = new Color(1, 1, 1, 1);

        // Move across the screen
        tween.TweenProperty(turnLabel, "position", new Vector2(300, turnLabel.Position.Y), 0.5f);
        tween.TweenProperty(turnLabel, "position", new Vector2(325, turnLabel.Position.Y), 2.0f);
        tween.TweenProperty(turnLabel, "position", new Vector2(950, turnLabel.Position.Y), 0.5f);

        // Optional: fade out at the end
        tween.TweenProperty(turnLabel, "modulate:a", 0.0f, 0.5f);
    }

    private void LeaveGameOver() {
        // Disconnect
        // Go to main menu
        OnQuitConfirmed();
    }

    private void RestartGame() {
        GD.Print("Restarting Game");

        // Set us ready on our machine and peer's machine
        ThisPlayerReady = true;
        // RPC call
        Rpc("ReadyForRematch");

        // Remove from UI
		var menu = GetNode<Control>("UI/GameOverMenu");
        menu.Visible = false;

        // Confirm both players want to rematch
        if (OtherPlayerReady && ThisPlayerReady) {
            // Reload the scene?
            GetTree().Paused = false;
            firstGame = false;
			GetTree().ReloadCurrentScene();

        }
        else {
            // Update display to say waiting for other player

        }
        
        // Host becomes purple player, Client becomes green
        // Set Client to be the one who goes first
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReadyForRematch() {
        GD.Print("Other player wants a rematch");
        OtherPlayerReady = true;
        if (ThisPlayerReady && OtherPlayerReady) {
            // Reload the scene?
            GetTree().Paused = false;
            firstGame = false;
			GetTree().ReloadCurrentScene();

        }
    }

	// ChatGpt helped me come up with the overrides to be able to dynamically change the RichTextLabel
	// The outline is not working, but the size is and it looks good enough for now I feel. 
	private void UpdateUsernameUI() { 
		GD.Print("Updated usernames");
		if (firstPlayer) { // If true, we're green
			GD.Print("We're Green");
			if (myTurn) {
				GD.Print("Our turn");
				purplePlayer.AddThemeFontSizeOverride("normal_font_size", 20);
				// purplePlayer.AddThemeConstantOverride("font_outline_size", 1); 
				// purplePlayer.PushOutlineSize(0);
				greenPlayer.AddThemeFontSizeOverride("normal_font_size", 25);
				// greenPlayer.AddThemeConstantOverride("font_outline_size", 5);
				// greenPlayer.PushOutlineSize(5);
			}
			else {
				GD.Print("Not our turn");
				purplePlayer.AddThemeFontSizeOverride("normal_font_size", 25);
				// purplePlayer.AddThemeConstantOverride("font_outline_size", 5); 
				// purplePlayer.PushOutlineSize(5);
				greenPlayer.AddThemeFontSizeOverride("normal_font_size", 20);
				// purplePlayer.AddThemeConstantOverride("font_outline_size", 1); 
				// greenPlayer.PushOutlineSize(0);
			}
		}
		else { // We are purple
			if (myTurn) {
				purplePlayer.AddThemeFontSizeOverride("normal_font_size", 25);
				// purplePlayer.AddThemeConstantOverride("font_outline_size", 5); 
				// purplePlayer.PushOutlineSize(5);
				greenPlayer.AddThemeFontSizeOverride("normal_font_size", 20);
				// purplePlayer.AddThemeConstantOverride("font_outline_size", 1); 
				// greenPlayer.PushOutlineSize(0);
			}
			else {
				purplePlayer.AddThemeFontSizeOverride("normal_font_size", 20);
				// purplePlayer.AddThemeConstantOverride("font_outline_size", 1); 
				// purplePlayer.PushOutlineSize(0);
				greenPlayer.AddThemeFontSizeOverride("normal_font_size", 25);
				// greenPlayer.AddThemeConstantOverride("font_outline_size", 5);
				// greenPlayer.PushOutlineSize(5);
			}
		}
		purplePlayer.AddThemeColorOverride("font_outline_color", Colors.White);
		greenPlayer.AddThemeColorOverride("font_outline_color", Colors.White);
	}

	private void OnSendButtonPressed() {
		Rpc("SendMessage", Message.Text, USERNAME);
		Messages.Text += $"{USERNAME}: {Message.Text} \n";
		Message.Text = "";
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
			PlayPinAudio();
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
		PlayMoveAudio();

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
		// UpdateUndoButtonState();

	//-----------------Multiplayer Additions----------------------//
		if (myTurn) {
			Rpc("SendMove", fromHole, toHole);
			myTurn = false;
		}
		else {
			myTurn = true;
            PlayTurnAnimation();
		}
		GD.Print("About to call UpdateUsernameUI");
		UpdateUsernameUI();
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
        Disconnect();
		// Send forfeit rpc
		// Rpc("ForfeitReceived");
		GetTree().ChangeSceneToFile(MAIN_MENU_SCENE); // go to main menu
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ForfeitReceived()
	{ // Called on the other machine, only ran on other machine
		GD.Print("Opponent has forfeited, you win!");
		// Display victory screen? Accept Dialog? 
		GetTree().ChangeSceneToFile(CONNECT_SCENE); // Return back to Connect Scene
	}

    public override void ShowGameOverMenu()
	{
		var menu = GetNode<Control>("UI/GameOverMenu");
		var label = GetNode<Label>("UI/GameOverMenu/Center/MenuPanel/VBox/WinnerLabel");

		if (_game.State.WinnerPlayer.HasValue)
		{
			string winner = _game.State.WinnerPlayer.Value == 0 ? $"{greenPlayer.Text}" : $"{purplePlayer.Text}"; // 0 is P1 (green), 1 is P2 (purple)
			label.Text = $"{winner} Wins!";
            boogey = winner;
		}
		else
		{
			label.Text = "Draw!";
		}


		menu.Visible = true;
		GetTree().Paused = true;
		_isPaused = true;
	}
}
