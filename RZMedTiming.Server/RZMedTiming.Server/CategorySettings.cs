using System.Text.Json.Serialization;

namespace KirisameMedTiming.Server;

public class CategorySettings
{
	[JsonPropertyName("enable")]
	public bool Enable { get; set; }

	[JsonPropertyName("useTimeMultiplier")]
	public double? UseTimeMultiplier { get; set; }

	[JsonPropertyName("hpResource")]
	public double? HpResource { get; set; }

	[JsonPropertyName("hpResourceRate")]
	public double? HpResourceRate { get; set; }

	[JsonPropertyName("duration")]
	public double? Duration { get; set; }

	[JsonPropertyName("uses")]
	public double? Uses { get; set; }

	[JsonPropertyName("useTime")]
	public double? UseTime { get; set; }

	[JsonPropertyName("stopLight")]
	public bool? StopLight { get; set; }

	[JsonPropertyName("stopHeavy")]
	public bool? StopHeavy { get; set; }

	[JsonPropertyName("fixFracture")]
	public bool? FixFracture { get; set; }

	[JsonPropertyName("fixBlacked")]
	public bool? FixBlacked { get; set; }

	[JsonPropertyName("painKiller")]
	public bool? PainKiller { get; set; }

	[JsonPropertyName("radFix")]
	public bool? RadFix { get; set; }

	[JsonPropertyName("buffPositive")]
	public double? BuffPositive { get; set; }

	[JsonPropertyName("buffNegative")]
	public double? BuffNegative { get; set; }
}
