using System.Text.Json.Serialization;

namespace KirisameMedTiming.Server;

public class SurgerySettings
{
	[JsonPropertyName("enabled")]
	public bool Enabled { get; set; } = true;

	[JsonPropertyName("keepMaxHealthPercent")]
	public double KeepMaxHealthPercent { get; set; } = 100.0;
}
