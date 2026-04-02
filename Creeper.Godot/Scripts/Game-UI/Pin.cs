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

	public PlayerId OwnedBy { get; private set; }
	public int HoleIndex { get; private set; }

	public override void _Ready()
	{
		if (Sprite == null)
			Sprite = GetNode<AnimatedSprite2D>("Sprite");
	}

	public void Init(PlayerId ownedBy, int startHole)
	{
		OwnedBy = ownedBy;
		HoleIndex = startHole;

		PlayDefault();
	}

	public void TeleportToHole(int holeIndex, Vector2 worldPos)
	{
		HoleIndex = holeIndex;
		GlobalPosition = worldPos;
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

	private async Task PlayOptionalOneShotAnimation(string animationName)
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
