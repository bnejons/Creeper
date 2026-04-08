using Godot;
using System;
using System.Collections.Generic;

public partial class MusicPlayer : Node
{

	public static AudioStreamPlayer BGMusic;

	public override void _Ready()
	{
		BGMusic = GetNode<AudioStreamPlayer>("BGMusic");
	}

	public static void PlayMusic()
	{
		if(!BGMusic.Playing)
		{
			BGMusic.Play();
		}
	}
	
}
