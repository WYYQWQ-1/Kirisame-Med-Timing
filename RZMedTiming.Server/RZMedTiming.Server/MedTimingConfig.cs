using System.Text.Json.Serialization;

namespace KirisameMedTiming.Server;

public class MedTimingConfig
{
	[JsonPropertyName("surgery")]
	public SurgerySettings Surgery { get; set; } = new SurgerySettings();

	[JsonPropertyName("medUseTime")]
	public MedUseTimeSettings MedUseTime { get; set; } = new MedUseTimeSettings();

	[JsonPropertyName("drugBuffs")]
	public DrugBuffSettings DrugBuffs { get; set; } = new DrugBuffSettings();

	[JsonPropertyName("categories")]
	public CategoryConfig Categories { get; set; } = new CategoryConfig();

	[JsonPropertyName("medKitDurability")]
	public MedKitDurabilitySettings MedKitDurability { get; set; } = new MedKitDurabilitySettings();
}
