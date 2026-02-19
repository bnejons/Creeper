using Godot;
using System;

public partial class ValidMoveHighlight : Node2D
{
    public int HoleIndex { get; private set; }

    public override void _Ready()
    {
    }

    public void TeleportToHole(int holeIndex, Vector2 worldPos)
    {
        HoleIndex = holeIndex;
        GlobalPosition = worldPos;
    }
}
