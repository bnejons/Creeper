using Godot;

public partial class SettingsPanel : VBoxContainer
{
	private const string Buttons = "Panel/VBoxContainer/HBoxContainer/Buttons/";
	private const string Content = "Panel/VBoxContainer/HBoxContainer/Content/Margins/";

	public override void _Ready()
	{
		// Nav buttons
		var displayButton  = GetNode<Button>(Buttons + "DisplayButton");
		var audioButton    = GetNode<Button>(Buttons + "AudioButton");
		var gameplayButton = GetNode<Button>(Buttons + "GameplayButton");

		var displayPanel  = GetNode<Control>(Content + "DisplayPanel");
		var audioPanel    = GetNode<Control>(Content + "AudioPanel");
		var gameplayPanel = GetNode<Control>(Content + "GameplayPanel");

		displayButton.Pressed  += () => ShowPanel(displayPanel,  audioPanel, gameplayPanel);
		audioButton.Pressed    += () => ShowPanel(audioPanel,    displayPanel, gameplayPanel);
		gameplayButton.Pressed += () => ShowPanel(gameplayPanel, displayPanel, audioPanel);

		SetupDisplay();
		SetupAudio();
		SetupGameplay();
	}

	// ── Display ──────────────────────────────────────────────────────────────

	private void SetupDisplay()
	{
		var gameData = GetNode<GameData>("/root/GameData");
		var fullscreen = GetNode<CheckButton>(Content + "DisplayPanel/Fullscreen/CheckButton");
		fullscreen.ButtonPressed = gameData.isFullScreen;
		fullscreen.Toggled += isOn =>
		{
			gameData.isFullScreen = isOn;
			DisplayServer.WindowSetMode(
				isOn ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
		};
	}

	// ── Audio ─────────────────────────────────────────────────────────────────

	private void SetupAudio()
	{
		WireVolumeLabel(
			GetNode<VolumeSlider>(Content + "AudioPanel/Master/VolumeSlider"),
			GetNode<Label>(Content + "AudioPanel/Master/SoundDisplay"));

		WireVolumeLabel(
			GetNode<VolumeSlider>(Content + "AudioPanel/Music/VolumeSlider"),
			GetNode<Label>(Content + "AudioPanel/Music/SoundDisplay"));

		WireVolumeLabel(
			GetNode<VolumeSlider>(Content + "AudioPanel/SFX/VolumeSlider"),
			GetNode<Label>(Content + "AudioPanel/SFX/SoundDisplay"));
	}

	private static void WireVolumeLabel(VolumeSlider slider, Label label)
	{
		UpdateVolumeLabel(label, slider.Value);
		slider.ValueChanged += value => UpdateVolumeLabel(label, value);
	}

	private static void UpdateVolumeLabel(Label label, double value) =>
		label.Text = $" {Mathf.RoundToInt((float)value * 100)}%";

	// ── Gameplay ──────────────────────────────────────────────────────────────

	private void SetupGameplay()
	{
		var gameData = GetNode<GameData>("/root/GameData");

		// Show Valid Moves
		var validMoves = GetNode<CheckButton>(Content + "GameplayPanel/ValidMove/CheckButton");
		validMoves.ButtonPressed = gameData.ShowValidMoves;
		validMoves.Toggled += isOn => gameData.ShowValidMoves = isOn;

		// Turn Timer + Timer Length row
		var timerToggle    = GetNode<CheckButton>(Content + "GameplayPanel/MoveTimer/CheckButton");
		var timerLengthRow = GetNode<Control>(Content + "GameplayPanel/TimerLength");
		var timerLength    = GetNode<OptionButton>(Content + "GameplayPanel/TimerLength/CheckButton");

		timerToggle.ButtonPressed  = gameData.TurnTimerEnabled;
		timerLengthRow.Visible     = gameData.TurnTimerEnabled;
		timerLength.Selected       = gameData.TurnTimerSeconds switch { 30 => 1, 60 => 2, _ => 0 };

		timerToggle.Toggled += isOn =>
		{
			gameData.TurnTimerEnabled = isOn;
			timerLengthRow.Visible    = isOn;
		};
		timerLength.ItemSelected += idx =>
			gameData.TurnTimerSeconds = idx switch { 1 => 30, 2 => 60, _ => 15 };

		// Hint 

		var hintToggle	   = GetNode<CheckButton>(Content + "GameplayPanel/Hint/CheckButton");
		var hintTimer      = GetNode<Control>(Content + "GameplayPanel/HintTimer");
		var hintDelay	   = GetNode<SpinBox>(Content + "GameplayPanel/HintTimer/SpinBox");

		hintToggle.ButtonPressed   = gameData.HintEnabled;
		hintTimer.Visible          = hintToggle.ButtonPressed;
		hintDelay.Value 		   = gameData.HintDelay;

		hintToggle.Toggled += isOn =>
		{
			gameData.HintEnabled = isOn;
			hintTimer.Visible    = isOn;
		};

		hintDelay.ValueChanged += value =>
		{
			gameData.HintDelay = (int)value;
		};

		// Animation Speed
		var animSpeed = GetNode<OptionButton>(Content + "GameplayPanel/AnimationSpeed/CheckButton");
		animSpeed.Selected = gameData.AnimationSpeed;
		animSpeed.ItemSelected += idx => gameData.AnimationSpeed = (int)idx;
	}

	// ── Helpers ───────────────────────────────────────────────────────────────

	private static void ShowPanel(Control show, params Control[] hide)
	{
		show.Visible = true;
		foreach (var panel in hide)
			panel.Visible = false;
	}
}
