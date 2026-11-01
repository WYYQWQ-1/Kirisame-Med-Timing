namespace MedicalAttentionServer;

public class ModGrizzly
{
	public bool Enable { get; set; }

	public int hpResource { get; set; }

	public int hpResourceRate { get; set; }

	public int Duration { get; set; }

	public bool AddFixBlackedLimb { get; set; }

	public bool HealOverTime { get; set; }

	public int HealOverTimeDuration { get; set; }
}
