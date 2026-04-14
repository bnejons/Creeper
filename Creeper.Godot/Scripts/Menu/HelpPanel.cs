using Godot;

public partial class HelpPanel : VBoxContainer
{
	private const string Buttons = "Panel/VBoxContainer/HBoxContainer/Buttons/";
	private const string Content = "Panel/VBoxContainer/HBoxContainer/Content/Margins/";

	public static int StartSlide = 0;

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

		// Loop legal move videos
		const string movesContent = Content + "MovesPanel/MovesPanel/";
		foreach (var name in new[] { "1/Move1", "2/Move2", "3/Move3" })
		{
			var video = GetNode<VideoStreamPlayer>(movesContent + name);
			video.Finished += video.Play;
		}

		// Start on the slide requested (or first tab by default)
		var startPanel = StartSlide < all.Length ? all[StartSlide] : goalPanel;
		StartSlide = 0;
		ShowPanel(startPanel, all);
	}

	private static void ShowPanel(Control show, Control[] all)
	{
		foreach (var panel in all)
			panel.Visible = panel == show;
	}
}
