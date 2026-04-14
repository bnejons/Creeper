using Godot;
using System;
using System.Collections.Generic;

public partial class MusicPlayer : Node
{

	public static AudioStreamPlayer MMMusic;
	public static AudioStreamPlayer GMusic;

	public override void _Ready()
	{
		MMMusic = GetNode<AudioStreamPlayer>("MainMenuMusic");
		GMusic = GetNode<AudioStreamPlayer>("GameMusic");
	}

	public static void PlayGameMusic()
	{
		if(!GMusic.Playing)
		{
			MMMusic.Stop();
			GMusic.Play();
		}
	}

	public static void PlayMainMenuMusic()
	{
		if(!MMMusic.Playing)
		{
			GMusic.Stop();
			MMMusic.Play();
		}
	}
	
}
