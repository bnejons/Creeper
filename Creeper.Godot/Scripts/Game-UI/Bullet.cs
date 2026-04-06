using Godot;
using System.Threading.Tasks;

public partial class Bullet : Node2D
{
	/// <summary>
	/// Rotates toward the target and tweens to it. Awaitable.
	/// The caller is responsible for QueueFree after this returns.
	/// </summary>
	public async Task FlyTo(Vector2 target, float duration = 0.35f)
	{
		var dir = target - GlobalPosition;
		if (dir.LengthSquared() > 0.001f)
		{
			// Rotate the sprite child rather than the root so the positional
			// offset of the sprite doesn't cause it to orbit on rotation.
			var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
			if (sprite != null)
				sprite.Rotation = dir.Angle();
		}

		var tween = CreateTween();
		tween.SetTrans(Tween.TransitionType.Linear);
		tween.SetEase(Tween.EaseType.In);
		tween.TweenProperty(this, "global_position", target, duration);
		await ToSignal(tween, Tween.SignalName.Finished);
	}
}
