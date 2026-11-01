using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace MedicalAttentionServer.Helpers;

public static class TopicalHelper
{
	public static void ApplyBaseTopicalSettings(TemplateItem item, dynamic configSection)
	{
		item.Properties.MaxHpResource = configSection.hpResource;
		item.Properties.MedUseTime = 1.0;
	}

	public static void ApplyPainSuppression(TemplateItem item, int duration)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Expected Obj, but got Unknown
		item.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
		{
			Delay = 0.0,
			Duration = duration,
			FadeOut = 0.0
		};
	}

	public static void ApplyHydrationPenalty(TemplateItem item, int value)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected Obj, but got Unknown
		item.Properties.EffectsHealth[(HealthFactor)2] = new EffectsHealthProperties
		{
			Value = value
		};
	}

	public static void ApplyEnergyPenalty(TemplateItem item, int value)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected Obj, but got Unknown
		item.Properties.EffectsHealth[(HealthFactor)3] = new EffectsHealthProperties
		{
			Value = value
		};
	}

	public static void ApplyRadExposureFix(TemplateItem item, int cost = 30)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected Obj, but got Unknown
		item.Properties.EffectsDamage[(DamageEffectType)6] = new EffectsDamageProperties
		{
			Cost = cost,
			Delay = 0.0,
			Duration = 0.0,
			FadeOut = 0.0,
			HealthPenaltyMin = 100.0,
			HealthPenaltyMax = 100.0
		};
	}
}
