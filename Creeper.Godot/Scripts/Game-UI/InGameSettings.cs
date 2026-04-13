using Godot;
using System;

public partial class InGameSettings : Settings
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		base._Ready();
	}

	protected override void OnBackPressed()
	{
		Visible = false;

		var pauseMenu = GetNodeOrNull<Control>("../PauseMenu");
		if (pauseMenu != null)
			pauseMenu.Visible = true;
	} 

	
}
