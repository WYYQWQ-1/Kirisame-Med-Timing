using System.Text.Json.Serialization;

namespace KirisameMedTiming.Server;

public class CategoryConfig
{
	[JsonPropertyName("allMedical")]
	public CategorySettings AllMedical { get; set; } = new CategorySettings();

	[JsonPropertyName("injectors")]
	public CategorySettings Injectors { get; set; } = new CategorySettings();

	[JsonPropertyName("pills")]
	public CategorySettings Pills { get; set; } = new CategorySettings();

	[JsonPropertyName("medkits")]
	public CategorySettings Medkits { get; set; } = new CategorySettings();
}
