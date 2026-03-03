using Godot;

public partial class Tile : Node2D
{
    [Export] public AnimatedSprite2D Sprite = default!;

    public PlayerId OwnedBy { get; private set; }
    public int BoardIndex { get; private set; } // e.g. holeIndex or octagonIndex

    public override void _Ready()
    {
        if (Sprite == null)
            Sprite = GetNodeOrNull<AnimatedSprite2D>("Sprite");
    }

    public void Init(PlayerId ownedBy, int boardIndex)
    {
        OwnedBy = ownedBy;
        BoardIndex = boardIndex;

        if (Sprite != null && Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("idle"))
            Sprite.Play("idle");
    }

    public void TeleportTo(Vector2 worldPos)
    {
        GlobalPosition = worldPos;
    }

    public void PlayPlaced()
    {
        if (Sprite != null && Sprite.SpriteFrames != null && Sprite.SpriteFrames.HasAnimation("placed"))
            Sprite.Play("placed");
    }
}
