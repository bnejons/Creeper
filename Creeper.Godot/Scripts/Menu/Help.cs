using Godot;

public partial class Help : Control
{
	private const string MAIN_MENU = "res://Scenes/Menu/MainMenu.tscn";

	public override void _Ready()
	{
		var back = GetNode<Button>("BackButton");
		back.Pressed += () => GetTree().ChangeSceneToFile(MAIN_MENU);
	}
}
