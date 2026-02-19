using Godot;

public enum PlayerId
{
    Player1 = 0,
    Player2 = 1
}

public partial class Pin : Node2D
{
    [Export] public AnimatedSprite2D Sprite;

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

        if (Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("idle"))
            Sprite.Play("idle");
    }

    public void TeleportToHole(int holeIndex, Vector2 worldPos)
    {
        HoleIndex = holeIndex;
        GlobalPosition = worldPos;
    }

    public void AnimateToHole(int holeIndex, Vector2 worldPos, float duration = 0.18f)
    {
        HoleIndex = holeIndex;

        if (Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("move"))
            Sprite.Play("move");

        var tween = CreateTween();
        tween.SetTrans(Tween.TransitionType.Sine);
        tween.SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(this, "global_position", worldPos, duration);

        tween.Finished += () =>
        {
            if (Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("idle"))
                Sprite.Play("idle");
        };
    }

    public void PlaySelected()
    {
        if (Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("Selected"))
            Sprite.Play("Selected");
    }

    public void PlayDefault()
    {
        if (Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("Default"))
            Sprite.Play("Default");
    }

}
