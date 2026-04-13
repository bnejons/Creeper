using Godot;
using System;
using System.Linq;

public partial class GameOver : VBoxContainer
{
	
	Label winnerLabel;

	AudioStreamPlayer2D WinAudioPlayer;
	AudioStreamPlayer2D LoseAudioPlayer;

	GameData gameData;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		winnerLabel = GetNode<Label>("%WinnerLabel");
		gameData = GetNode<GameData>("/root/GameData");

		WinAudioPlayer = GetNode<AudioStreamPlayer2D>("%WinAudio");
		LoseAudioPlayer = GetNode<AudioStreamPlayer2D>("%LoseAudio");

		VisibilityChanged += OnVisibilityChanged;
	}

	public void OnVisibilityChanged()
	{
		if (Visible) {
			if(gameData.win)
			{
				WinAudioPlayer.Play();
			}
			else
			{
				LoseAudioPlayer.Play();
			}
		}
	}
}
