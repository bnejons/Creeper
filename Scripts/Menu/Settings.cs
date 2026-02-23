using Godot;

public partial class Settings : Control
{
	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

	private HSlider _volumeSlider;
	private Label _volumeValueLabel;
	private CheckButton _fullscreenToggle;
	private Button _backButton;

	public override void _Ready()
	{
		_volumeSlider = GetNode<HSlider>("Center/Panel/Margins/VBox/AudioRow/VolumeSlider");
		_volumeValueLabel = GetNode<Label>("Center/Panel/Margins/VBox/AudioRow/VolumeValueLabel");
		_fullscreenToggle = GetNode<CheckButton>("Center/Panel/Margins/VBox/DisplayRow/FullscreenToggle");
		_backButton = GetNode<Button>("Center/Panel/Margins/VBox/BackButton");

		UpdateVolumeLabel(_volumeSlider.Value);

		_volumeSlider.ValueChanged += OnVolumeChanged;
		_fullscreenToggle.Toggled += OnFullscreenToggled;
		_backButton.Pressed += OnBackPressed;

		_fullscreenToggle.ButtonPressed =
			DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
	}

	private void OnVolumeChanged(double value)
	{
		UpdateVolumeLabel(value);

		GD.Print($"Master Volume: {value:0}%");
	}

	private void UpdateVolumeLabel(double value)
	{
		_volumeValueLabel.Text = $"{value:0}%";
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
