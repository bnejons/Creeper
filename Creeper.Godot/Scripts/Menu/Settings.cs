using Godot;

public partial class Settings : Control
{
	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";
	private CheckButton _fullscreenToggle;
	private Button _backButton;

	public override void _Ready()
	{
		_fullscreenToggle = GetNode<CheckButton>("Center/Panel/Margins/VBox/DisplayRow/FullscreenToggle");
		_backButton = GetNode<Button>("Center/Panel/Margins/VBox/BackButton");
		
		_fullscreenToggle.Toggled += OnFullscreenToggled;
		_backButton.Pressed += OnBackPressed;

		_fullscreenToggle.ButtonPressed =
			DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
	}
	private void OnFullscreenToggled(bool isOn)
	{
		GD.Print($"Fullscreen toggled: {isOn}");
		DisplayServer.WindowSetMode(
			isOn ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed
		);

		GD.Print($"Fullscreen: {isOn}");
	}

	private void OnBackPressed()
	{
		GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
	}
}
