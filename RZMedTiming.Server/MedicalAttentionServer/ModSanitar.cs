namespace MedicalAttentionServer;

public class ModSanitar
{
	public bool Enable { get; set; }

	public int hpResource { get; set; }

	public int hpResourceRate { get; set; }

	public int Duration { get; set; }

	public bool AddStopLightBleeding { get; set; }

	public bool AddStopHeavyBleeding { get; set; }

	public bool AddFixFracture { get; set; }

	public bool HealOverTime { get; set; }

	public int HealOverTimeDuration { get; set; }
}
