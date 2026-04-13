using Godot;
using System;


public partial class VolumeSlider : HSlider
{
	[Export] public string BusName;

	public int BusIndex;


	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		BusIndex =  AudioServer.GetBusIndex(BusName);
		ValueChanged += OnValueChanged;

		Value = Mathf.DbToLinear(
			AudioServer.GetBusVolumeDb(BusIndex)
		);
	}

	public void OnValueChanged(double value)
	{
		AudioServer.SetBusVolumeDb(
			BusIndex,
			Mathf.LinearToDb((float)value)
		);
	}
}
