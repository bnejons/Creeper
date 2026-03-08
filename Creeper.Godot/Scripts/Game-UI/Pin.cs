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

        await PlayOptionalOneShotAnimation("Rise");

        var tween = CreateTween();
        tween.SetTrans(Tween.TransitionType.Sine);
        tween.SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(this, "global_position", worldPos, duration);
        await ToSignal(tween, Tween.SignalName.Finished);

        await PlayOptionalOneShotAnimation("Lower");

        PlayDefault();
    }

    private async Task PlayOptionalOneShotAnimation(string animationName)
    {
        if (Sprite?.SpriteFrames == null)
            return;

        if (!Sprite.SpriteFrames.HasAnimation(animationName))
            return;

        Sprite.Play(animationName);

        if (!Sprite.SpriteFrames.GetAnimationLoop(animationName))
            await ToSignal(Sprite, AnimatedSprite2D.SignalName.AnimationFinished);
    }

    public void PlaySelected()
    {
        if (Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("Selected"))
            Sprite.Play("Selected");
    }

    public void PlayDefault()
    {
        if (Sprite?.SpriteFrames == null)
            return;

        if (Sprite.SpriteFrames.HasAnimation("Default"))
        {
            Sprite.Play("Default");
            return;
        }

        if (Sprite.SpriteFrames.HasAnimation("idle"))
            Sprite.Play("idle");
    }

}
