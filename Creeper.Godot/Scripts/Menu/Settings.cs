using Godot;

public partial class Settings : Control
{
	private const string MAIN_MENU = "res://Scenes/Menu/MainMenu.tscn";

	public override void _Ready()
	{
		var back = GetNode<Button>("BackButton"); // use Copy Node Path if yours is nested
		back.Pressed += () => GetTree().ChangeSceneToFile(MAIN_MENU);
	}
}
