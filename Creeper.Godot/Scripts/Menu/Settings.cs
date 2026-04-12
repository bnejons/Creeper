using Godot;

public partial class Settings : Control
{
	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";
	private CheckButton _fullscreenToggle;
	private Button _backButton;

	GameData gameData;

	public override void _Ready()
	{
		gameData = GetNode<GameData>("/root/GameData");
		
		_fullscreenToggle = GetNode<CheckButton>("Center/Panel/Margins/VBox/DisplayRow/FullscreenToggle");
		_backButton = GetNode<Button>("Center/Panel/Margins/VBox/BackButton");
		
		_fullscreenToggle.Toggled += OnFullscreenToggled;
		_backButton.Pressed += OnBackPressed;

		_fullscreenToggle.ButtonPressed = gameData.isFullScreen;

		_fullscreenToggle.ButtonPressed =
			DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
	}
	private void OnFullscreenToggled(bool isOn)
	{
		gameData.isFullScreen = isOn;
		DisplayServer.WindowSetMode(
			isOn ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed
		);
	}

	private void OnBackPressed()
	{
		GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
	}
}
