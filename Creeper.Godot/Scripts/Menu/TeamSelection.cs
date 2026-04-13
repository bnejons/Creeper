using Godot;
using AI.MCTS;

public partial class TeamSelection : VBoxContainer
{
	private const string AI_GAME_SCENE = "res://Scenes/AI/AIGameBoard.tscn";

	private int _selectedTeam = -1; // -1 = none, 0 = UNSC, 1 = Covenant
	private Difficulty _selectedDifficulty = Difficulty.Easy;

	private PanelContainer _unscPanel;
	private PanelContainer _covenantPanel;
	private Label _unscOwner;
	private Label _covenantOwner;
	private Button _easyButton;
	private Button _mediumButton;
	private Button _hardButton;

	// Cached styles for difficulty buttons
	private StyleBox _easyNormal,   _easyFocus;
	private StyleBox _mediumNormal, _mediumFocus;
	private StyleBox _hardNormal,   _hardFocus;

	public override void _Ready()
	{
		_unscPanel     = GetNode<PanelContainer>("Panel/VBoxContainer/HBoxContainer/UNSC/UNSC");
		_covenantPanel = GetNode<PanelContainer>("Panel/VBoxContainer/HBoxContainer/Covenant/Covenant");
		_unscOwner     = GetNode<Label>("Panel/VBoxContainer/HBoxContainer/UNSC/UNSC/VBoxContainer/Owner");
		_covenantOwner = GetNode<Label>("Panel/VBoxContainer/HBoxContainer/Covenant/Covenant/VBoxContainer/Owner");

		_easyButton   = GetNode<Button>("Panel/VBoxContainer/AIDifficulty/AIDifficulty/HBoxContainer/EasyButton");
		_mediumButton = GetNode<Button>("Panel/VBoxContainer/AIDifficulty/AIDifficulty/HBoxContainer/MediumButton");
		_hardButton   = GetNode<Button>("Panel/VBoxContainer/AIDifficulty/AIDifficulty/HBoxContainer/HardButton");
		var confirmButton = GetNode<Button>("Panel/VBoxContainer/HBoxContainer2/ConfirmButton");

		// Cache each button's default normal style and its focus override
		_easyNormal   = _easyButton.GetThemeStylebox("normal");
		_easyFocus    = _easyButton.GetThemeStylebox("focus");
		_mediumNormal = _mediumButton.GetThemeStylebox("normal");
		_mediumFocus  = _mediumButton.GetThemeStylebox("focus");
		_hardNormal   = _hardButton.GetThemeStylebox("normal");
		_hardFocus    = _hardButton.GetThemeStylebox("focus");

		GetNode<Button>("Panel/VBoxContainer/HBoxContainer/UNSC/UNSC/SelectButton").Pressed     += () => SelectTeam(0);
		GetNode<Button>("Panel/VBoxContainer/HBoxContainer/Covenant/Covenant/SelectButton").Pressed += () => SelectTeam(1);

		_easyButton.Pressed   += () => SelectDifficulty(Difficulty.Easy);
		_mediumButton.Pressed += () => SelectDifficulty(Difficulty.Medium);
		_hardButton.Pressed   += () => SelectDifficulty(Difficulty.Hard);

		confirmButton.Pressed += Confirm;

		// Highlight Easy by default
		SelectDifficulty(Difficulty.Easy);
	}

	private void SelectTeam(int team)
	{
		_selectedTeam = team;
		_unscOwner.Visible     = team == 0;
		_covenantOwner.Visible = team == 1;
		_unscPanel.Modulate     = team == 0 ? new Color(1.4f, 1.4f, 1.4f) : new Color(0.6f, 0.6f, 0.6f);
		_covenantPanel.Modulate = team == 1 ? new Color(1.4f, 1.4f, 1.4f) : new Color(0.6f, 0.6f, 0.6f);
	}

	private void SelectDifficulty(Difficulty difficulty)
	{
		_selectedDifficulty = difficulty;
		SetDifficultyStyle(_easyButton,   _easyFocus,   _easyNormal,   difficulty == Difficulty.Easy);
		SetDifficultyStyle(_mediumButton, _mediumFocus, _mediumNormal, difficulty == Difficulty.Medium);
		SetDifficultyStyle(_hardButton,   _hardFocus,   _hardNormal,   difficulty == Difficulty.Hard);
	}

	private static void SetDifficultyStyle(Button button, StyleBox focusStyle, StyleBox normalStyle, bool selected)
	{
		button.AddThemeStyleboxOverride("normal", selected ? focusStyle : normalStyle);
		button.AddThemeColorOverride("font_color", selected ? Colors.White : new Color(0.55f, 0.55f, 0.55f));
	}

	private void Confirm()
	{
		if (_selectedTeam == -1) return;
		var gameData = GetNode<GameData>("/root/GameData");
		gameData.UserPlayer = _selectedTeam;
		gameData.Difficulty = _selectedDifficulty;
		GetTree().ChangeSceneToFile(AI_GAME_SCENE);
	}
}
