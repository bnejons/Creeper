using Godot;
using Creeper.Core;
using AI.MCTS;

public partial class MainMenu : Control
{
	private const string GAME_SCENE = "res://Scenes/Game/GameBoard.tscn";
	private const string SETTINGS_SCENE = "res://Scenes/Menu/Settings.tscn";
	private const string HELP_SCENE = "res://Scenes/Menu/Help.tscn";
	private const string MULTIPLAYER_SCENE = "res://Scenes/Multiplayer/Connect.tscn";
	private const string PLAYER_SELECTION_SCENE = "res://Scenes/Menu/PlayerSelection.tscn";

	private Control _mainPage;
	private Control _modePage;

	public override void _Ready()
	{
		MusicPlayer.PlayMusic();

		var videoPlayer = GetNode<VideoStreamPlayer>("VideoStreamPlayer");
		videoPlayer.Finished += () => videoPlayer.Play();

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
		var ai = GetNode<Button>("Center/MenuPanel/Margins/Pages/ModePage/AIButton");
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
			GetTree().ChangeSceneToFile(PLAYER_SELECTION_SCENE);
		};

		back.Pressed += ShowMainPage;

		// Text glow on hover
		foreach (var btn in new[] { play, settings, help, quit, local, multiplayer, ai, back })
			AddTextGlowOnHover(btn);

		var gameData = GetNode<GameData>("/root/GameData");
		gameData.SavedGame = null;
		gameData.ReturnScene = null;
		if (gameData.ReturnToModePage)
		{
			gameData.ReturnToModePage = false;
			ShowModePage();
		}
		else
		{
			ShowMainPage();
		}
	}

	private static void AddTextGlowOnHover(Button button)
	{
		button.MouseEntered += () =>
		{
			button.AddThemeColorOverride("font_outline_color", new Color(0f, 0.85f, 1f, 0.65f));
			button.AddThemeConstantOverride("outline_size", 10);
		};
		button.MouseExited += () =>
		{
			button.RemoveThemeColorOverride("font_outline_color");
			button.RemoveThemeConstantOverride("outline_size");
		};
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
