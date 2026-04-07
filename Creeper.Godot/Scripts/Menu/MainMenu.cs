using Godot;
using Creeper.Core;
using AI.MCTS;

public partial class MainMenu : Control
{
	private const string GAME_SCENE     = "res://Scenes/Game/GameBoard.tscn";

	private const string AI_GAME_SCENE = "res://Scenes/AI/AIGameBoard.tscn";
	private const string SETTINGS_SCENE = "res://Scenes/Menu/Settings.tscn";
	private const string HELP_SCENE     = "res://Scenes/Menu/Help.tscn";
	private const string MULTIPLAYER_SCENE = "res://Scenes/Multiplayer/Connect.tscn";

	private Control _mainPage;
	private Control _modePage;

	public override void _Ready()
	{
		MusicPlayer.PlayMusic();

		// Pages
		_mainPage = GetNode<Control>("Center/MenuPanel/Margins/Pages/MainPage");
		_modePage = GetNode<Control>("Center/MenuPanel/Margins/Pages/ModePage");

		// Main menu buttons
		var play = GetNode<Button>("Center/MenuPanel/Margins/Pages/MainPage/PlayButton");
		var settings = GetNode<Button>("Center/MenuPanel/Margins/Pages/MainPage/SettingsButton");
		var help = GetNode<Button>("Center/MenuPanel/Margins/Pages/MainPage/HelpButton");
		var quit = GetNode<Button>("Center/MenuPanel/Margins/Pages/MainPage/QuitButton");

		// Mode select buttons
		var local = GetNode<Button>("Center/MenuPanel/Margins/Pages/ModePage/LocalButton");
		var multiplayer = GetNode<Button>("Center/MenuPanel/Margins/Pages/ModePage/MultiplayerButton");
		var ai = GetNode<Button>("Center/MenuPanel/Margins/Pages/ModePage/AIModes/AIButton");
		var AIOptions = GetNode<HBoxContainer>("Center/MenuPanel/Margins/Pages/ModePage/AIModes/HBoxContainer");
		var easyAI = GetNode<Button>("Center/MenuPanel/Margins/Pages/ModePage/AIModes/HBoxContainer/EasyAIButton");
		var mediumAI = GetNode<Button>("Center/MenuPanel/Margins/Pages/ModePage/AIModes/HBoxContainer/MediumAIButton");
		var hardAI = GetNode<Button>("Center/MenuPanel/Margins/Pages/ModePage/AIModes/HBoxContainer/HardAIButton");
		var back = GetNode<Button>("Center/MenuPanel/Margins/Pages/ModePage/ModeBackButton");

		// Wire up main menu
		play.Pressed += ShowModePage;
		settings.Pressed += () => GetTree().ChangeSceneToFile(SETTINGS_SCENE);
		help.Pressed += () => GetTree().ChangeSceneToFile(HELP_SCENE);
		quit.Pressed += () => GetTree().Quit();

		// Wire up mode page (for now: just print, or go to game)
		local.Pressed += () =>
		{
			GD.Print("Local selected");
			GetTree().ChangeSceneToFile(GAME_SCENE);
		};

		multiplayer.Pressed += () =>
		{
			GD.Print("Multiplayer selected");
			GetTree().ChangeSceneToFile(MULTIPLAYER_SCENE);
		};

		ai.Pressed += () =>
		{
			AIOptions.Visible = !AIOptions.Visible;
		};

		easyAI.Pressed += () =>
		{
			GD.Print("AI selected");
			GetNode<GameData>("../GameData").Difficulty = Difficulty.Easy;
			GetTree().ChangeSceneToFile(AI_GAME_SCENE);

		};

		mediumAI.Pressed += () =>
		{
			GD.Print("AI selected");
			GetNode<GameData>("../GameData").Difficulty = Difficulty.Medium;
			GetTree().ChangeSceneToFile(AI_GAME_SCENE);

		};

		hardAI.Pressed += () =>
		{
			GD.Print("AI selected");
			GetNode<GameData>("../GameData").Difficulty = Difficulty.Hard;
			GetTree().ChangeSceneToFile(AI_GAME_SCENE);

		};

		back.Pressed += ShowMainPage;

		ShowMainPage();
	}

	private void ShowMainPage()
	{
		_mainPage.Visible = true;
		_modePage.Visible = false;
	}

	private void ShowModePage()
	{
		_mainPage.Visible = false;
		_modePage.Visible = true;
	}

}
