using System;
using Creeper.Core;
using Godot;

public partial class MultiplayerBoard : GameBoard
{
    // Inspiration for Message log is from Gwizz - "Godot 4 Multiplayer Chat"  https://www.youtube.com/watch?v=kJ45IAcNLCg

    [Export]
    public Button SendButton = default!;

    [Export]
    public LineEdit Message = default!;

    [Export]
    public TextEdit Messages = default!;

    [Export]
    public RichTextLabel greenPlayer = default!;

    [Export]
    public RichTextLabel purplePlayer = default!;

    [Export]
    public ConfirmationDialog quitDialog = default!;

    [Export]
    public WhosTurnLabel turnLabel;

    [Export]
    public Label notificationLabel;

    [Export]
    public Label highNotificationLabel;

    [Export]
    public Control notificationControl;

    [Export]
    public Button notificationButton;

    [Export]
    public Control fullScreenControl;

    private bool myTurn = false;
    private static bool firstPlayer = false; // To determine who is who, first player will be Host default
    private static bool firstGame = true; // Determine if host goes first, or we change it dynamically
    private bool ThisPlayerReady = false; // Set to true if we select rematch
    private bool OtherPlayerReady = false; // Set to true if other player want's to rematch

    private string USERNAME = MultiplayerManager.Instance.USERNAME;
    private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";
    private const string CONNECT_SCENE = "res://Scenes/Multiplayer/Connect.tscn";

    private Tween turnTween;

    public override void _Ready()
    {
        GetTree().Paused = false; // Game resumes after a rematch

		var nd = GetNode<VideoStreamPlayer>("Control/VideoStreamPlayer");
		nd.Visible = false;
		var tm = GetNode<Label>("TurnTimer");
		tm.Visible = false;

		MusicPlayer.PlayGameMusic();

		gameData = GetNode<GameData>("/root/GameData");

        _game = new Game();

        if (HolesLayer == null)
            HolesLayer = GetNode<TileMapLayer>("Holes");

        if (TilesLayer == null)
            TilesLayer = GetNode<TileMapLayer>("Tiles");

        HolesLayer.ZAsRelative = false;
        HolesLayer.ZIndex = HolesLayerZIndex;

        BuildOctagonMapsFromTilesLayer(); // Defined globally
        RefreshOctagonTilesFromGame(); // Defined globally

        BuildHoleMaps(); // Defined globally
        SpawnPinsFromGameState(); // Defined globally

        //-------------------MULTIPLAYER--------------------//
        UndoButton.QueueFree();
        if (SendButton != null)
            SendButton.Pressed += OnSendButtonPressed;

        //--------------------------------------------------//

        _game.MoveExecuted += MakeMove;

        UpdateGameOverState(); // Defined globally

        //----------------------------UI----------------------------------//

		
		_pauseMenu = GetNode<Control>("UI/Pause");

		_settingsPopup = GetNode<Control>("UI/SettingsPopup");

		var _moveTimerCheck = GetNode<CheckButton>(
			"UI/SettingsPopup/Settings/Panel/VBoxContainer/HBoxContainer/Content/Margins/GameplayPanel/MoveTimer/CheckButton"
		);
		if (_moveTimerCheck != null) {
            _moveTimerCheck.ButtonPressed = false;
        	_moveTimerCheck.Disabled = true;
        }
			
		var _hintCheck = GetNode<CheckButton>(
			"UI/SettingsPopup/Settings/Panel/VBoxContainer/HBoxContainer/Content/Margins/GameplayPanel/Hint/CheckButton"
		);
		if (_hintCheck != null) {
			_hintCheck.ButtonPressed = false;
			_hintCheck.Disabled = true;
		}

		_helpPopup = GetNode<Control>("UI/HelpPopup");

		var resume = GetNode<Button>("UI/Pause/Pause/Panel/VBoxContainer/Buttons/ResumeButton");
		var mainMenuPause = GetNode<Button>("UI/Pause/Pause/Panel/VBoxContainer/Buttons/MainMenuButton");

		var settingsButton = GetNode<Button>("UI/Pause/Pause/Panel/VBoxContainer/Buttons/SettingsButton");
		settingsButton.Pressed += () =>
		{
			_pauseMenu.Visible = false;
			_settingsPopup.Visible = true;
		};

		var helpButton = GetNode<Button>("UI/Pause/Pause/Panel/VBoxContainer/Buttons/HelpButton");
		helpButton.Pressed += () =>
		{
			_pauseMenu.Visible = false;
			_helpPopup.Visible = true;
		};

		var settingsBack = GetNode<Button>("UI/SettingsPopup/Settings/Panel/VBoxContainer/HBoxContainer/Buttons/BackButton");
		settingsBack.Pressed += () =>
		{
			_settingsPopup.Visible = false;
			_pauseMenu.Visible = true;
		};

		var helpBack = GetNode<Button>("UI/HelpPopup/Help/Panel/VBoxContainer/HBoxContainer/Buttons/BackButton");
		helpBack.Pressed += () =>
		{
			_helpPopup.Visible = false;
			_pauseMenu.Visible = true;
		};

		resume.Pressed += OnResumePressed;
		mainMenuPause.Pressed += OnMainMenuPressed;

		var restartGameOver = GetNode<Button>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/Buttons/RestartButton");
		var mainMenuGameOver = GetNode<Button>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/Buttons/MainMenuButton");
		var viewBoardButton = GetNode<Button>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/Buttons/ViewBoardButton");

		viewBoardButton.Pressed += () =>
		{
			GetNode<Control>("UI/GameOverMenu").Visible = false;
			_viewingBoardAfterGameOver = true;
			if (_pauseButton != null) _pauseButton.Visible = true;

            if (GetTree().Paused == true) {
                GetTree().Paused = false;
                _isPaused = false;
            }
		};

		_pauseButton = GetNode<Button>("../MultPauseButton");
		_pauseButton.Pressed += () =>
		{
			if (_viewingBoardAfterGameOver)
				ShowGameOverMenu();
			else
				TogglePause();
		};

		Hint = GetNode<Button>("Hint");

		HintTimer = GetNode<Godot.Timer>("Timer");

		HintTimer.WaitTime = gameData.HintDelay;

		PregeneratedMove();
		HintTimer.Start();
		Hint.Visible = false;


		// Turn timer setup
		var gd = GetNode<GameData>("/root/GameData");
		_turnTimerLabel = GetNode<Label>("TurnTimer");
		_turnTimerLabel.Visible = gd.TurnTimerEnabled;
		if (gd.TurnTimerEnabled)
			ResetTurnTimer();

        //----------------------------------------------------------------//

        //-------------------MULTIPLAYER--------------------//

        restartGameOver.Pressed += RestartGame;
        mainMenuGameOver.Pressed += mainMenuGameOverPressed;
        quitDialog.Confirmed += OnQuitConfirmed;
        notificationButton.Pressed += OnNotificationButtonPressed; // Return to menu after notifications
        Message.TextSubmitted += OnEnterMessage;
        Multiplayer.PeerDisconnected += OnPlayerDisconnected; // Handle disconnects

        if (firstGame)
        { // Only called on the very first match, on rematch this is false
            if (Multiplayer.IsServer())
            { // Host goes first
                myTurn = true;
                firstPlayer = true;
                GD.Print("Your turn");
                PlayTurnAnimation();
                Rpc("SendUsernames", USERNAME);
            }
            else {
                firstPlayer = false;
            }
        }
        else
        { // Not our first game
            firstPlayer = !firstPlayer; // Switching sides
            GD.Print("Switching first player, this is a rematch");
            if (firstPlayer)
            {
                myTurn = true;
                Rpc("SendUsernames", USERNAME);
            }
        }

        UpdateUsernameUI();

        //--------------------------------------------------//
	}

	///==========================USERNAMES====================================///

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendUsernames(string usr)
    {
        if (firstPlayer)
        { // Green is first
            purplePlayer.Text = usr;
            greenPlayer.Text = USERNAME;
        }
        else
        {
            greenPlayer.Text = usr;
            purplePlayer.Text = USERNAME;
            Rpc("SendUsernames", USERNAME);
        }
    }

    // ChatGpt helped me come up with the overrides to be able to dynamically change the RichTextLabel
    private void UpdateUsernameUI()
    {
        if (firstPlayer)
        { // If true, we're green
            if (myTurn)
            {
                GD.Print("Our turn");
                purplePlayer.AddThemeFontSizeOverride("normal_font_size", 20);
                greenPlayer.AddThemeFontSizeOverride("normal_font_size", 25);
            }
            else
            {
                GD.Print("Not our turn");
                purplePlayer.AddThemeFontSizeOverride("normal_font_size", 25);
                greenPlayer.AddThemeFontSizeOverride("normal_font_size", 20);
            }
        }
        else
        { // We are purple
            if (myTurn)
            {
                purplePlayer.AddThemeFontSizeOverride("normal_font_size", 25);
                greenPlayer.AddThemeFontSizeOverride("normal_font_size", 20);
            }
            else
            {
                purplePlayer.AddThemeFontSizeOverride("normal_font_size", 20);
                greenPlayer.AddThemeFontSizeOverride("normal_font_size", 25);
            }
        }
    }

	///====================================================================///

	///==========================MESSAGING====================================///

    private void OnEnterMessage(string s)
    { // Parameter required for signature
        Rpc("SendMessage", Message.Text, USERNAME);
        Messages.Text += $"{USERNAME}: {Message.Text} \n";
        Message.Text = "";
        CallDeferred(nameof(Refocus));
    }

	    private void OnSendButtonPressed()
    {
        Rpc("SendMessage", Message.Text, USERNAME);
        Messages.Text += $"{USERNAME}: {Message.Text} \n";
        Message.Text = "";
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendMessage(string msg, string user)
    { // Called on the other machine, only ran on other machine
        Messages.Text += $"{user}: {msg} \n";
    }

    // ChatGPT helped come up with this solution because of a timing issue with processing the message and then refocusing
    private void Refocus()
    {
        Message.GrabFocus();
    }

	///=====================================================================///

	///==========================MOVE ACTIONS====================================///
	
	public override void OnHoleClicked(int holeIndex)
    {
        //-------------------MULTIPLAYER--------------------//
        if (myTurn == false)
        {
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
        // If this is a capture: shoot from source, wait for target to die, then run to destination.
		// If not a capture: AnimateCaptureSequence returns immediately, then normal slide plays.
		await AnimateCaptureSequence(fromHole, toHole);
		if (!IsInstanceValid(this)) return;

		// Animate the moved pin sliding to destination
		await AnimateMove(fromHole, toHole);
		if (!IsInstanceValid(this)) return;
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

        //-----------------Multiplayer Additions----------------------//
        if (myTurn)
        {
			if (Multiplayer.HasMultiplayerPeer())
    		{
        		Rpc("SendMove", fromHole, toHole);
    		}
			else {
				GD.Print("Error Sending Move");
			}
            myTurn = false;
        }
        else
        {
            myTurn = true;
            PlayTurnAnimation();
        }
        UpdateUsernameUI();
    	//-------------------------------------------------------------//
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendMove(int from, int to)
    { // Called on the other machine, only ran on other machine
        _game.Move(from, to);
    }

	// Learned how tween works from this wiki -- https://docs.godotengine.org/en/stable/classes/class_tween.html#class-tween-method-bind-node
    // ChatGPT also helped create this function to move a label across the screen
    public void PlayTurnAnimation()
    {

        // Stop previous animation if it exists
        if (turnTween != null && turnTween.IsRunning())
        {
            turnTween.Kill();
        }

        // Reset starting position (off-screen left for example)
        turnLabel.Position = new Vector2(-300, Position.Y);

        turnTween = GetTree().CreateTween();

        turnLabel.Modulate = new Color(1, 1, 1, 1);

        // Move across the screen
        turnTween.TweenProperty(turnLabel, "position", new Vector2(300, turnLabel.Position.Y), 0.5f);
        turnTween.TweenProperty(turnLabel, "position", new Vector2(325, turnLabel.Position.Y), 2.0f);
        turnTween.TweenProperty(turnLabel, "position", new Vector2(950, turnLabel.Position.Y), 0.5f);

        // Fade out at the end
        turnTween.TweenProperty(turnLabel, "modulate:a", 0.0f, 0.5f);
    }

    ///=====================================================================///

    ///==========================QUITTING====================================///

    public override void OnMainMenuPressed()
    {
		if (GetTree().Paused == true)
        {
            GetTree().Paused = false;
        }
        quitDialog.PopupCentered();
    }

    private void mainMenuGameOverPressed()
    {
        OnQuitConfirmed();
    }

    private void OnQuitConfirmed()
    {
        Disconnect();
        if (GetTree().Paused == true)
        {
            GetTree().Paused = false;
        }
        GetTree().ChangeSceneToFile(MAIN_MENU_SCENE); // go to main menu
    }

    private void OnPlayerDisconnected(long id)
    {
        GD.Print("Player disconnected from me");
        if (Multiplayer.MultiplayerPeer != null)
        {
            Disconnect();
        }

        var name = "opponent";

        if (firstPlayer)
        {
            name = purplePlayer.Text;
        }
        else
        {
            name = greenPlayer.Text;
        }
        if (GetTree().Paused == true)
        {
            GetTree().Paused = false;
        }

        if (GetTree().Paused == true) {
            GetTree().Paused = false;
            _isPaused = false;
        }
        DisplayNotification($"{name} has disconnected");
    }

    public void DisplayNotification(string note)
    {
		// If game is paused/game over is visible, turn it off and only have this notification
		_isPaused = false;
		_viewingBoardAfterGameOver = false;
		_pauseMenu.Visible = false;
		_pauseButton.Disabled = true;
		GetNode<Control>("UI/GameOverMenu").Visible = false;

        fullScreenControl.Visible = true;
        fullScreenControl.MouseFilter = Control.MouseFilterEnum.Stop;
        notificationControl.Visible = true;
        notificationLabel.Text = note;
    }

    private void OnNotificationButtonPressed()
    {
        GetTree().ChangeSceneToFile(CONNECT_SCENE);
    }

    private void Disconnect()
    {
        GD.Print("I'm disconnecting");
        if (Multiplayer.MultiplayerPeer != null)
        {
            Multiplayer.MultiplayerPeer.Close();
            Multiplayer.MultiplayerPeer = null;
        }
    }

    ///=====================================================================///

    ///==========================WIN & REPLAY====================================///
    
	public override void ShowGameOverMenu()
    {
        var menu = GetNode<Control>("UI/GameOverMenu");
        var label = GetNode<Label>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/WinnerLabel");

        if (_game.State.WinnerPlayer.HasValue)
        {
            string winner =
                _game.State.WinnerPlayer.Value == 0
                    ? $"{greenPlayer.Text}"
                    : $"{purplePlayer.Text}"; 
            label.Text = $"{winner} Wins!";
        }
        else
        {
            label.Text = "Draw!";
        }

		_viewingBoardAfterGameOver = false;
		_pauseMenu.Visible = false;
		if (_pauseButton != null) _pauseButton.Visible = false;
        menu.Visible = true;
        GetTree().Paused = true;
        _isPaused = true;
    }

    private void RestartGame()
    {
        GD.Print("Restarting Game");

        // Set us ready on our machine and peer's machine
        ThisPlayerReady = true;
        // RPC call
        Rpc("ReadyForRematch");

        // Confirm both players want to rematch
        if (OtherPlayerReady && ThisPlayerReady)
        {
            GetTree().Paused = false;
            firstGame = false;
            GetTree().ReloadCurrentScene();
        }
        else
        {
            highNotificationLabel.Visible = true;
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReadyForRematch()
    {
        GD.Print("Other player wants a rematch");
        OtherPlayerReady = true;
        if (ThisPlayerReady && OtherPlayerReady)
        {
            GetTree().Paused = false;
            firstGame = false;
            GetTree().ReloadCurrentScene();
        }
        else {
            highNotificationLabel.Text = "Rematch Requested Received";
            highNotificationLabel.Visible = true;
        }
    }

    ///==========================PAUSING====================================///


	public override void TogglePause()
	{
		_isPaused = !_isPaused;

		GetTree().Paused = _isPaused;

		if (_pauseMenu != null)
			_pauseMenu.Visible = _isPaused;

		if (_settingsPopup != null)
			_settingsPopup.Visible = false;

		bool showHud = !_isPaused;
		if (_pauseButton != null) _pauseButton.Visible = showHud;
		if (Hint != null) Hint.Visible = showHud && _hintToHole >= 0;
	}

	public virtual void OnResumePressed()
	{
		_settingsPopup.Visible = false;
		_helpPopup.Visible = false;

		TogglePause();
	}

	public override void _Process(double delta)
	{
		
	}
}
