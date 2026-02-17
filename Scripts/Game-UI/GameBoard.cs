using Godot;
using System;

public partial class GameBoard : Node2D
{
	[Export] public PackedScene TileScene;
	[Export] public PackedScene PinScene;
	[Export] public PackedScene PinSpotScene;

	private int rows = 6;
	private int cols = 6;
	private int tileSize = 60;
	private int gap = 10;
	private Pin _selectedPin = null;

	private Vector2 boardOffset;

	private Color player1Color = Colors.DarkGreen;
	private Color player2Color = Colors.Purple;

	public override void _Ready()
	{
		float boardWidth  = cols * tileSize + (cols - 1) * gap + gap;
		float boardHeight = rows * tileSize + (rows - 1) * gap + gap;

		boardOffset = new Vector2(
			(GetViewportRect().Size.X - boardWidth) / 2f,
			(GetViewportRect().Size.Y - boardHeight) / 2f
		);

		CreateTiles();
		AddStartingPins();
		AddPinHoles();
	}

	private void CreateTiles()
	{
		for (int r = 0; r < rows; r++)
		{
			for (int c = 0; c < cols; c++)
			{
				var tile = TileScene.Instantiate<Tile>();

				tile.Position =
					new Vector2(c * (tileSize + gap),
								r * (tileSize + gap))
					+ boardOffset;

				tile.Row = r;
				tile.Col = c;

				if ((r == 0 && c == 0) || (r == rows - 1 && c == cols - 1))
				{
					tile.IsHomeBase = true;
					tile.HomeBaseColor = player1Color;
				}
				else if ((r == 0 && c == cols - 1) || (r == rows - 1 && c == 0))
				{
					tile.IsHomeBase = true;
					tile.HomeBaseColor = player2Color;
				}

				AddChild(tile);
			}
		}
	}

	private void AddStartingPins()
	{
		// Top-left (Player 1)
		AddPinAtIntersection(0, 1, player1Color);
		AddPinAtIntersection(0, 2, player1Color);
		AddPinAtIntersection(1, 0, player1Color);
		AddPinAtIntersection(2, 0, player1Color);

		// Top-right (Player 2)
		AddPinAtIntersection(0, cols - 1, player2Color);
		AddPinAtIntersection(0, cols - 2, player2Color);
		AddPinAtIntersection(1, cols, player2Color);
		AddPinAtIntersection(2, cols, player2Color);

		// Bottom-left (Player 2)
		AddPinAtIntersection(rows, 1, player2Color);
		AddPinAtIntersection(rows, 2, player2Color);
		AddPinAtIntersection(rows - 1, 0, player2Color);
		AddPinAtIntersection(rows - 2, 0, player2Color);

		// Bottom-right (Player 1)
		AddPinAtIntersection(rows, cols - 1, player1Color);
		AddPinAtIntersection(rows, cols - 2, player1Color);
		AddPinAtIntersection(rows - 1, cols, player1Color);
		AddPinAtIntersection(rows - 2, cols, player1Color);
	}


	private void AddPinHoles()
	{
		for (int r = 0; r <= rows; r++)
		{
			for (int c = 0; c <= cols; c++)
			{
				if ((r == 0 && c == 0) ||
					(r == 0 && c == cols) ||
					(r == rows && c == 0) ||
					(r == rows && c == cols))
				{
					continue;
				}

				// Skip intersections that already have a starting pin
				if (IsStartingPin(r, c))
					continue;

				var spot = PinSpotScene.Instantiate<PinSpot>();
				spot.Position = GetIntersectionPosition(r, c);
				spot.IRow = r;
				spot.ICol = c;
				AddChild(spot);
			}
		}
	}

	private bool IsStartingPin(int r, int c)
	{
		return
			// TL
			(r == 0 && (c == 1 || c == 2)) ||
			(c == 0 && (r == 1 || r == 2)) ||

			// TR
			(r == 0 && (c == cols - 1 || c == cols - 2)) ||
			(c == cols && (r == 1 || r == 2)) ||

			// BL
			(r == rows && (c == 1 || c == 2)) ||
			(c == 0 && (r == rows - 1 || r == rows - 2)) ||

			// BR
			(r == rows && (c == cols - 1 || c == cols - 2)) ||
			(c == cols && (r == rows - 1 || r == rows - 2));
	}

	private void AddPinAtIntersection(int r, int c, Color color)
	{
		var pin = PinScene.Instantiate<Pin>();
		pin.Position = GetIntersectionPosition(r, c);
		pin.IRow = r;
		pin.ICol = c;
		pin.SetOwnerColor(color);
		AddChild(pin);
	}

	private Vector2 GetIntersectionPosition(int r, int c)
	{
		float x = c * (tileSize + gap) - (gap / 2f);
		float y = r * (tileSize + gap) - (gap / 2f);

		return new Vector2(x, y) + boardOffset;
	}
	
	public void OnPinClicked(Pin clicked)
	{
		// toggle off
		if (_selectedPin == clicked)
		{
			_selectedPin.Deselect();
			_selectedPin = null;
			return;
		}

		// deselect previous
		if (_selectedPin != null)
			_selectedPin.Deselect();

		_selectedPin = clicked;
		_selectedPin.Select();
	}

	public void OnPinSpotClicked(PinSpot spot)
	{
		if (_selectedPin == null)
		{
			GD.Print($"Clicked hole {spot.IRow},{spot.ICol} but no pin selected.");
			return;
		}

		GD.Print($"Move request: pin {_selectedPin.IRow},{_selectedPin.ICol} -> hole {spot.IRow},{spot.ICol}");

		// TEMP "fake logic" – always allow
		bool allowed = true;

		if (!allowed)
		{
			GD.Print("Move rejected by logic.");
			return;
		}

		_selectedPin.Position = spot.Position;

		_selectedPin.IRow = spot.IRow;
		_selectedPin.ICol = spot.ICol;

		// Optional: auto-deselect after move
		_selectedPin.Deselect();
		_selectedPin = null;
	}
}
