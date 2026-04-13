using Godot;
using System.Threading.Tasks;

public enum PlayerId
{
	Player1 = 0,
	Player2 = 1
}

public partial class Pin : Node2D
{
	[Export] public AnimatedSprite2D Sprite = default!;
	[Export] public Marker2D GunPoint = default!;

	public PlayerId OwnedBy { get; private set; }
	public int HoleIndex { get; private set; }

	public override void _Ready()
	{
		if (Sprite == null)
			Sprite = GetNode<AnimatedSprite2D>("Sprite");
		if (GunPoint == null)
			GunPoint = GetNodeOrNull<Marker2D>("GunPoint");
	}

	public void Init(PlayerId ownedBy, int startHole)
	{
		OwnedBy = ownedBy;
		HoleIndex = startHole;

		PlayDefault();
	}

	public Vector2 GetGunWorldPosition()
	{
		if (GunPoint == null)
			return GlobalPosition;

		if (Sprite != null && Sprite.FlipH)
		{
			// Compute the offset in world space (safe even if ancestors have scale/rotation),
			// then negate X to mirror around the pin's centre.
			var worldOffset = GunPoint.GlobalPosition - GlobalPosition;
			return GlobalPosition + new Vector2(-worldOffset.X, worldOffset.Y);
		}

		return GunPoint.GlobalPosition;
	}

	public Vector2 GetSpriteWorldCenter()
	{
		if (Sprite != null)
			return Sprite.GlobalPosition;
		return GlobalPosition;
	}

	public void TeleportToHole(int holeIndex, Vector2 worldPos)
	{
		HoleIndex = holeIndex;
		GlobalPosition = worldPos;
	}

	/// <summary>Runs the pin to a world position (no hole index update). Used for intermediate capture movement.</summary>
	public async Task RunToPosition(Vector2 worldPos, float duration = 0.3f)
	{
		if (Sprite?.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("Run"))
		{
			bool movingLeft = worldPos.X < GlobalPosition.X;
			Sprite.FlipH = OwnedBy == PlayerId.Player1 ? movingLeft : !movingLeft;
			Sprite.Play("Run");
			Sprite.Frame = 0;
		}

		var tween = CreateTween();
		tween.SetTrans(Tween.TransitionType.Sine);
		tween.SetEase(Tween.EaseType.InOut);
		tween.TweenProperty(this, "global_position", worldPos, duration);
		await ToSignal(tween, Tween.SignalName.Finished);

		if (Sprite != null)
			Sprite.FlipH = false;
	}

	public async Task AnimateToHole(int holeIndex, Vector2 worldPos, float duration = 0.18f)
	{
		HoleIndex = holeIndex;

		if (Sprite?.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("Run"))
		{
			bool movingLeft = worldPos.X < GlobalPosition.X;
			Sprite.FlipH = OwnedBy == PlayerId.Player1 ? movingLeft : !movingLeft;
			Sprite.Play("Run");
			Sprite.Frame = 0;
		}

		var tween = CreateTween();
		tween.SetTrans(Tween.TransitionType.Sine);
		tween.SetEase(Tween.EaseType.InOut);
		tween.TweenProperty(this, "global_position", worldPos, duration);
		await ToSignal(tween, Tween.SignalName.Finished);

		Sprite.FlipH = false;
		PlayDefault();
	}

	/// <summary>Plays the "Capture" animation on this pin (e.g. Player1 firing a shot). No-ops if the animation doesn't exist.</summary>
	public async Task PlayCapture(bool instant = false)
	{
		if (instant)
		{
			Sprite?.Play("Capture");
			return;
		}
		await PlayOptionalOneShotAnimation("Capture");
	}


	/// <summary>Runs toward the captured pin, stops short, plays Capture, then continues running to the destination.</summary>
	public async Task RunCaptureContinue(Vector2 capturedPos, Vector2 destinationPos, float stopOffset = 35f, float durationMult = 1f)
	{
		bool instant = durationMult < 0.05f;

		var toCapture = capturedPos - GlobalPosition;
		var stopPos = toCapture.Length() > stopOffset
			? GlobalPosition + toCapture.Normalized() * (toCapture.Length() - stopOffset)
			: GlobalPosition;

		// Determine the flip for the overall journey so it persists through the capture animation
		bool movingLeft = destinationPos.X < GlobalPosition.X;
		bool persistedFlip = OwnedBy == PlayerId.Player1 ? movingLeft : !movingLeft;

		await RunToPosition(stopPos, instant ? 0.01f : 0.3f * durationMult);

		// RunToPosition resets FlipH — restore it until we reach the final destination
		if (Sprite != null)
			Sprite.FlipH = persistedFlip;

		await PlayCapture(instant);
		await RunToPosition(destinationPos, instant ? 0.01f : 0.3f * durationMult);
	}

	protected async Task PlayOptionalOneShotAnimation(string animationName)
	{
		if (Sprite?.SpriteFrames == null)
			return;

		if (!Sprite.SpriteFrames.HasAnimation(animationName))
			return;

		Sprite.Play(animationName);

		Sprite.Frame = 0;

		if (!Sprite.SpriteFrames.GetAnimationLoop(animationName))
			await ToSignal(Sprite, AnimatedSprite2D.SignalName.AnimationFinished);
	}

	public void PlayHintHighlight()
	{
		if (Sprite == null)
			return;

		if (Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("HintHighlight"))
		{
			Sprite.Play("HintHighlight");
			Sprite.Frame = 0;
		}
	}

	public void PlaySelected()
	{
		if (Sprite == null)
			return;

		Sprite.Modulate = new Color(1.3f, 1.3f, 1.3f);

		if (Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("Selected"))
		{
			Sprite.Play("Selected");
			Sprite.Frame = 0;
		}
	}

	public void PlayDefault()
	{
		if (Sprite?.SpriteFrames == null)
			return;

		Sprite.Modulate = new Color(1f, 1f, 1f);

		if (Sprite.SpriteFrames.HasAnimation("Default"))
		{
			Sprite.Play("Default");
			Sprite.Frame = 0;
			return;
		}

		if (Sprite.SpriteFrames.HasAnimation("idle"))
		{
			Sprite.Play("idle");
			Sprite.Frame = 0;
		}
	}

}
