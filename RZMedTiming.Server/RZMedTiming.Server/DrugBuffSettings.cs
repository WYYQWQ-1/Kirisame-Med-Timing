using System.Text.Json.Serialization;

namespace KirisameMedTiming.Server;

public class DrugBuffSettings
{
	[JsonPropertyName("enabled")]
	public bool Enabled { get; set; } = true;

	[JsonPropertyName("multiplier")]
	public double Multiplier { get; set; } = 2.0;
}
