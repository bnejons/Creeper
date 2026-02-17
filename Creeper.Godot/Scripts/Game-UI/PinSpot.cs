using Godot;

public partial class PinSpot : Area2D
{
	public int IRow;
	public int ICol;

	public override void _Ready()
	{
		// Make sure we receive clicks
		InputPickable = true;
	}

	public override void _InputEvent(Viewport viewport, InputEvent @event, int shapeIdx)
	{
		if (@event is InputEventMouseButton mouse &&
			mouse.Pressed &&
			mouse.ButtonIndex == MouseButton.Left)
		{
			var board = GetParent() as GameBoard;
			board?.OnPinSpotClicked(this);
		}
	}
}
