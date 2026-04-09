using Godot;

public partial class SettingsPopup : Control
{
	private CheckButton _fullscreenToggle;
	private Button _backButton;

	public override void _Ready()
	{
		_fullscreenToggle = GetNode<CheckButton>("Center/Panel/Margins/VBox/DisplayRow/FullscreenToggle");
		_backButton = GetNode<Button>("Center/Panel/Margins/VBox/BackButton");

		_fullscreenToggle.Toggled += OnFullscreenToggled;
		_backButton.Pressed += OnBackPressed;

		_fullscreenToggle.ButtonPressed =
			DisplayServer.WindowGetMode() == DisplayServer.WindowMode.ExclusiveFullscreen;
	}

	private void OnFullscreenToggled(bool isOn)
	{
		DisplayServer.WindowSetMode(
			isOn ? DisplayServer.WindowMode.ExclusiveFullscreen
				 : DisplayServer.WindowMode.Windowed
		);
	}

	private void OnBackPressed()
	{
		Visible = false;

		var pauseMenu = GetNodeOrNull<Control>("../PauseMenu");
		if (pauseMenu != null)
			pauseMenu.Visible = true;
	}
}
