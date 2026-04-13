using Godot;
using System;

public partial class GameOver : VBoxContainer
{
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		var winnerLabel = GetNode<Label>("%WinnerLabel");

		var WinAudioPlayer = GetNode<AudioStreamPlayer2D>("%WinAudio");
		var LoseAudioPlayer = GetNode<AudioStreamPlayer2D>("%LoseAudio");
		if(winnerLabel.Text == "YOU WIN!")
		{
			WinAudioPlayer.Play();
		}
		else
		{
			LoseAudioPlayer.Play();
		}
	}
}
