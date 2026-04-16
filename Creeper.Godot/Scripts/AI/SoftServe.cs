using Godot;
using System;
using System.Threading;

public partial class SoftServe : Control
{
	private SoftServeRunner _runner;
    private CancellationTokenSource _cts;

    private Label _statusLabel;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		_runner = new SoftServeRunner();
        _statusLabel = GetNode<Label>("StatusLabel");

        _runner.StatusChanged += OnStatusChanged;
        _runner.MoveSubmitted += OnMoveSubmitted;

        GetNode<Button>("StartButton").Pressed += OnStartButtonPressed;
        GetNode<Button>("StopButton").Pressed += OnStopButtonPressed;
	}

	private async void OnStartButtonPressed()
    {
        if (_runner.IsRunning)
            return;

        _cts = new CancellationTokenSource();

        try
        {
            await _runner.StartAsync(_cts.Token);
        }
        catch (System.Exception e)
        {
            GD.PrintErr(e.Message);
        }
    }

    private void OnStopButtonPressed()
    {
        _cts?.Cancel();
    }

    private void OnStatusChanged(string message)
    {
        GD.Print(message);
        _statusLabel.Text = message;
    }

    private void OnMoveSubmitted(string message)
    {
        GD.Print(message);
        _statusLabel.Text = message;
    }

}
