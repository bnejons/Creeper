using Godot;

public partial class HelpPanel : VBoxContainer
{
	private const string Buttons = "Panel/VBoxContainer/HBoxContainer/Buttons/";
	private const string Content = "Panel/VBoxContainer/HBoxContainer/Content/Margins/";

	public override void _Ready()
	{
		var goalButton    = GetNode<Button>(Buttons + "GoalButton");
		var piecesButton  = GetNode<Button>(Buttons + "PiecesButton");
		var movesButton   = GetNode<Button>(Buttons + "MovesButton");
		var winningButton = GetNode<Button>(Buttons + "WinningButton");
		var drawsButton   = GetNode<Button>(Buttons + "DrawsButton");

		var goalPanel    = GetNode<Control>(Content + "GoalPanel");
		var piecesPanel  = GetNode<Control>(Content + "PiecesPanel");
		var movesPanel   = GetNode<Control>(Content + "MovesPanel");
		var winningPanel = GetNode<Control>(Content + "WinningPanel");
		var drawsPanel   = GetNode<Control>(Content + "DrawsPanel");

		Control[] all = [goalPanel, piecesPanel, movesPanel, winningPanel, drawsPanel];

		goalButton.Pressed    += () => ShowPanel(goalPanel,    all);
		piecesButton.Pressed  += () => ShowPanel(piecesPanel,  all);
		movesButton.Pressed   += () => ShowPanel(movesPanel,   all);
		winningButton.Pressed += () => ShowPanel(winningPanel, all);
		drawsButton.Pressed   += () => ShowPanel(drawsPanel,   all);

		// Start on the first tab
		ShowPanel(goalPanel, all);
	}

	private static void ShowPanel(Control show, Control[] all)
	{
		foreach (var panel in all)
			panel.Visible = panel == show;
	}
}
