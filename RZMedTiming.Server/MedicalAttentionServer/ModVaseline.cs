namespace MedicalAttentionServer;

public class ModVaseline
{
	public bool Enable { get; set; }

	public int hpResource { get; set; }

	public int Duration { get; set; }

	public int EnergyBurn { get; set; }

	public int HydrationBurn { get; set; }

	public bool AddRadExposureFix { get; set; }
}
