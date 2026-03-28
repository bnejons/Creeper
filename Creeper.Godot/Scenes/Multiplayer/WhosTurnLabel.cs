using Godot;
using System;

public partial class WhosTurnLabel : Label
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
	}


	// Learned how tween works from this wiki -- https://docs.godotengine.org/en/stable/classes/class_tween.html#class-tween-method-bind-node
	// ChatGPT also helped create this function to move a label across the screen
	public void PlayTurnAnimation()
    {
        // Reset starting position (off-screen left for example)
        Position = new Vector2(-300, Position.Y);

        var tween = GetTree().CreateTween();

        // Move across the screen
        tween.TweenProperty(this, "position", new Vector2(300, Position.Y), 0.5f);
        tween.TweenProperty(this, "position", new Vector2(325, Position.Y), 2.0f);
        tween.TweenProperty(this, "position", new Vector2(950, Position.Y), 0.5f);

        // Optional: fade out at the end
        tween.TweenProperty(this, "modulate:a", 0.0f, 0.5f);
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
