using Godot;
using System;

public partial class Thankyou : Control
{

	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		var backButton = GetNode<Button>("%BackButton");

		backButton.Pressed += () => {
			GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
		};
	}
}
