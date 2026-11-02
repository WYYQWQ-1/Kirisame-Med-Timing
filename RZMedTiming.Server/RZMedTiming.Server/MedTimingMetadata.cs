using System.Collections.Generic;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SemanticVersioning;

namespace KirisameMedTiming.Server;

public record MedTimingMetadata : IModMetadata
{
	public string ModGuid { get; init; } = "com.kirisame.medtiming";

	public string Name { get; init; } = "Kirisame Med Timing (Surgery & Painless Meds)";

	public string Author { get; init; } = "Kirisame dish";

	public List<string>? Contributors { get; init; }

	public Version Version { get; init; } = new Version("1.1.6", false);

	public Range SptVersion { get; init; } = new Range("~4.1.0", false);

	public List<string>? Incompatibilities { get; init; }

	public Dictionary<string, Range>? ModDependencies { get; init; }

	public string? Url { get; init; }

	public string License { get; init; } = "MIT";

	public bool HasPrepatcher { get; init; }
}
