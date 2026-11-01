using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace MedicalAttentionServer.Helpers;

public static class BandageHelper
{
	public static void ApplyBaseBandageSettings(TemplateItem item, dynamic configSection)
	{
		item.Properties.MaxHpResource = configSection.hpResource;
		item.Properties.MedUseTime = 1.0;
	}

	public static void ApplyHeavyBleedFix(TemplateItem item, int duration = 60, int cost = 30, int hpMin = 100, int hpMax = 100)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Expected Obj, but got Unknown
		item.Properties.EffectsDamage[(DamageEffectType)0] = new EffectsDamageProperties
		{
			Delay = 0.0,
			Duration = duration,
			FadeOut = 0.0,
			Cost = cost,
			HealthPenaltyMin = hpMin,
			HealthPenaltyMax = hpMax
		};
	}
}
