using Godot;

public partial class MainMenu : Control
{
	private const string GAME_SCENE     = "res://Scenes/Game/GameBoard.tscn";
	private const string SETTINGS_SCENE = "res://Scenes/Menu/Settings.tscn";
	private const string HELP_SCENE     = "res://Scenes/Menu/Help.tscn";

	private VBoxContainer _mainPage;
	private VBoxContainer _modePage;

	public override void _Ready()
	{
		// Pages
		_mainPage = GetNode<VBoxContainer>("Center/MenuPanel/Margins/Pages/MainPage");
		_modePage = GetNode<VBoxContainer>("Center/MenuPanel/Margins/Pages/ModePage");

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
			GD.Print("Multiplayer selected (UI only for now)");
			// Later: go to networking screen / lobby
		};

		ai.Pressed += () =>
		{
			GD.Print("AI selected (UI only for now)");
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
