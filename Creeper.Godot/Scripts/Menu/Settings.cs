using Creeper.Core;
using Godot;

public partial class Settings : Control
{
	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";
	private CheckButton _fullscreenToggle;
	private Button _backButton;

	private CheckButton _hintToggle;

	private SpinBox _hintSpinBox;


	GameData gameData;

	public override void _Ready()
	{
		gameData = GetNode<GameData>("/root/GameData");
		
		_fullscreenToggle = GetNode<CheckButton>("%FullScreenToggle");
		_backButton = GetNode<Button>("%BackButton");
		_hintToggle = GetNode<CheckButton>("%HintToggle");
		_hintSpinBox = GetNode<SpinBox>("%HintSpinBox");


		
		_fullscreenToggle.Toggled += OnFullscreenToggled;

		_hintToggle.Toggled += OnHintToggled;
		_hintSpinBox.ValueChanged += OnHintDelayValueChanged;

		_backButton.Pressed += OnBackPressed;

		_fullscreenToggle.ButtonPressed = gameData.isFullScreen;

		_hintToggle.ButtonPressed = gameData.isHintEnabled;
		_hintSpinBox.Value = gameData.hintDelay;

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

	private void OnHintToggled(bool isOn)
	{
		gameData.isHintEnabled = isOn;
	}

	private void OnHintDelayValueChanged (double value)
	{
		gameData.hintDelay = (int)value;
	}

	protected virtual void OnBackPressed()
	{
		GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
	}
}
