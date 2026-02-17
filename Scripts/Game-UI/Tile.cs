using Godot;
using System;

public partial class Tile : Area2D
{
	public int Row;
	public int Col;
	public int tileSize;
	public bool IsHomeBase = false;
	public Color HomeBaseColor = Colors.Transparent;
	public Color DefaultTileColor = new Color(0.9f, 0.85f, 0.7f); // neutral/tan color

	private Polygon2D _polygon;

	public override void _Ready()
	{
		_polygon = GetNode<Polygon2D>("Polygon2D");

		if (IsHomeBase && HomeBaseColor != Colors.Transparent)
			_polygon.Color = HomeBaseColor;
		else
			_polygon.Color = DefaultTileColor;
	}

	private void _on_input_event(Node viewport, InputEvent @event, long shapeIdx)
	{
		if (IsHomeBase) return;

		if (@event is InputEventMouseButton mouseEvent &&
			mouseEvent.Pressed &&
			mouseEvent.ButtonIndex == MouseButton.Left)
		{
			GD.Print($"Clicked {Row},{Col}");
			_polygon.Color = Colors.Red;
		}
	}

	public void SetHomeBaseColor(Color color)
	{
		if (_polygon != null)
			_polygon.Color = color;
	}
}
