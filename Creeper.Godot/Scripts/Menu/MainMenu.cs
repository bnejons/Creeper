using Godot;

public partial class MainMenu : Control
{
	private const string GAME_SCENE     = "res://Scenes/Game/GameBoard.tscn";
	private const string SETTINGS_SCENE = "res://Scenes/Menu/Settings.tscn";
	private const string HELP_SCENE     = "res://Scenes/Menu/Help.tscn";

	public override void _Ready()
	{
		var play = GetNode<Button>("Center/MenuPanel/Margins/VBox/PlayButton");
		var settings = GetNode<Button>("Center/MenuPanel/Margins/VBox/SettingsButton");
		var help = GetNode<Button>("Center/MenuPanel/Margins/VBox/HelpButton");
		var quit = GetNode<Button>("Center/MenuPanel/Margins/VBox/QuitButton");

		play.Pressed += () => GetTree().ChangeSceneToFile(GAME_SCENE);
		settings.Pressed += () => GetTree().ChangeSceneToFile(SETTINGS_SCENE);
		help.Pressed += () => GetTree().ChangeSceneToFile(HELP_SCENE);
		quit.Pressed += () => GetTree().Quit();
	}
}
