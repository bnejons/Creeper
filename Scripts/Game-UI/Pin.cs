using Godot;

public partial class Pin : Area2D
{
	[Export] public Color PinColor = Colors.Yellow;
	[Export] public Color SelectedColor = Colors.Red;

	private Polygon2D _polygon;
	public bool IsSelected { get; private set; } = false;
	public int IRow;
	public int ICol;

	public override void _Ready()
	{
		_polygon = GetNode<Polygon2D>("Polygon2D");
		ApplyVisual();
	}

	public void SetOwnerColor(Color c)
	{
		PinColor = c;
		ApplyVisual();
	}

	public void Select()
	{
		IsSelected = true;
		ApplyVisual();
	}

	public void Deselect()
	{
		IsSelected = false;
		ApplyVisual();
	}

	private void ApplyVisual()
	{
		if (_polygon == null) return;
		_polygon.Color = IsSelected ? SelectedColor : PinColor;
	}

	public override void _InputEvent(Viewport viewport, InputEvent @event, int shapeIdx)
	{
		if (@event is InputEventMouseButton mouse &&
			mouse.Pressed &&
			mouse.ButtonIndex == MouseButton.Left)
		{
			// Tell the board "I was clicked"
			var board = GetParent() as GameBoard;
			board?.OnPinClicked(this);
		}
	}
}
