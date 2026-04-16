using Godot;
using Creeper.Core;
using AI.MCTS;
using System.Threading;

public partial class MainMenu : Control
{
	private const string GAME_SCENE = "res://Scenes/Game/GameBoard.tscn";

	private const string TY_SCENE = "res://Scenes/Menu/Thankyou.tscn";
private const string MULTIPLAYER_SCENE = "res://Scenes/Multiplayer/Connect.tscn";

	private Control _mainPage;
	private Control _modePage;
	private Control _settingsPage;
	private Control _helpPage;
	private Control _teamSelectionPage;
	
	public override void _Ready()
	{
		MusicPlayer.PlayMainMenuMusic();

		var videoPlayer = GetNode<VideoStreamPlayer>("VideoStreamPlayer");
		videoPlayer.Finished += () => videoPlayer.Play();

		// Pages
		_mainPage = GetNode<Control>("MainPage");
		_modePage = GetNode<Control>("ModePage");
		_settingsPage = GetNode<Control>("Settings");
		_helpPage = GetNode<Control>("Help");
		_teamSelectionPage = GetNode<Control>("TeamSelection");

		// Main menu buttons
		var play = GetNode<Button>("MainPage/PlayButton");
		var settings = GetNode<Button>("MainPage/SettingsButton");
		var help = GetNode<Button>("MainPage/HelpButton");
		var quit = GetNode<Button>("MainPage/QuitButton");

		// Mode select buttons
		var local = GetNode<Button>("ModePage/LocalButton");
		var multiplayer = GetNode<Button>("ModePage/MultiplayerButton");
		var ai = GetNode<Button>("ModePage/AIButton");
		var back = GetNode<Button>("ModePage/ModeBackButton");

		var settingsBack = GetNode<Button>("Settings/Panel/VBoxContainer/HBoxContainer/Buttons/BackButton");
		settingsBack.Pressed += ShowMainPage;

		var helpBack = GetNode<Button>("Help/Panel/VBoxContainer/HBoxContainer/Buttons/BackButton");
		helpBack.Pressed += ShowMainPage;

		var tyButton = GetNode<Button>("ThankyouButton");

		tyButton.Pressed += () =>
		{
			GetTree().ChangeSceneToFile(TY_SCENE);
		};

		// Wire up main menu
		play.Pressed += ShowModePage;
		settings.Pressed += ShowSettingsPage;
		help.Pressed += ShowHelpPage;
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

		ai.Pressed += ShowTeamSelectionPage;

		var teamSelectionBack = GetNode<Button>("TeamSelection/Panel/VBoxContainer/HBoxContainer2/BackButton");
		teamSelectionBack.Pressed += ShowModePage;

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
		button.AddThemeConstantOverride("outline_size", 10);
		button.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0f));
		button.MouseEntered += () =>
		{
			button.AddThemeColorOverride("font_outline_color", new Color(0f, 0.85f, 1f, 0.65f));
		};
		button.MouseExited += () =>
		{
			button.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0f));
		};
	}

	private void ShowMainPage()
	{
		_mainPage.Visible = true;
		_modePage.Visible = false;
		_settingsPage.Visible = false;
		_helpPage.Visible = false;
		_teamSelectionPage.Visible = false;
	}

	private void ShowModePage()
	{
		_mainPage.Visible = false;
		_modePage.Visible = true;
		_settingsPage.Visible = false;
		_helpPage.Visible = false;
		_teamSelectionPage.Visible = false;
	}

	private void ShowSettingsPage()
	{
		_mainPage.Visible = false;
		_modePage.Visible = false;
		_settingsPage.Visible = true;
		_helpPage.Visible = false;
		_teamSelectionPage.Visible = false;
	}

	private void ShowHelpPage()
	{
		_mainPage.Visible = false;
		_modePage.Visible = false;
		_settingsPage.Visible = false;
		_helpPage.Visible = true;
		_teamSelectionPage.Visible = false;
	}

	private void ShowTeamSelectionPage()
	{
		_mainPage.Visible = false;
		_modePage.Visible = false;
		_settingsPage.Visible = false;
		_helpPage.Visible = false;
		_teamSelectionPage.Visible = true;
	}

	public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("SoftServe"))
        {
            PackedScene softServe = GD.Load<PackedScene>("res://Scenes/AI/SoftServe.tscn");
			GetTree().ChangeSceneToPacked(softServe);
			DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        }
	}

}
