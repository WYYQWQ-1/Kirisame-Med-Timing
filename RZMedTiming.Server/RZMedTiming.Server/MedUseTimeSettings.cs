using System.Text.Json.Serialization;

namespace KirisameMedTiming.Server;

public class MedUseTimeSettings
{
	[JsonPropertyName("enabled")]
	public bool Enabled { get; set; } = true;

	[JsonPropertyName("multiplier")]
	public double Multiplier { get; set; } = 0.5;

	[JsonPropertyName("minSeconds")]
	public double MinSeconds { get; set; } = 0.8;

	[JsonPropertyName("surgicalKitMultiplier")]
	public double? SurgicalKitMultiplier { get; set; }

	[JsonPropertyName("surgicalKitsOnly")]
	public bool SurgicalKitsOnly { get; set; } = true;
}
