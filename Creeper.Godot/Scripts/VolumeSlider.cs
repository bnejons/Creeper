using Godot;
using System;


public partial class VolumeSlider : HSlider
{
	[Export] public string BusName;

	public int BusIndex;


	public override void _Ready()
	{
		BusIndex = AudioServer.GetBusIndex(BusName);

		if (BusIndex == -1)
		{
			int count = AudioServer.BusCount;
			var names = new string[count];
			for (int i = 0; i < count; i++)
				names[i] = AudioServer.GetBusName(i);
			GD.PrintErr($"VolumeSlider: bus '{BusName}' not found. Available buses: {string.Join(", ", names)}");
			return;
		}

		ValueChanged += OnValueChanged;
		Value = Mathf.DbToLinear(AudioServer.GetBusVolumeDb(BusIndex));
	}

	public void OnValueChanged(double value)
	{
		AudioServer.SetBusVolumeDb(
			BusIndex,
			Mathf.LinearToDb((float)value)
		);
	}
}
