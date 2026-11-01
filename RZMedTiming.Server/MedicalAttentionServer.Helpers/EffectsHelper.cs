using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace MedicalAttentionServer.Helpers;

public static class EffectsHelper
{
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

	public static void ApplyLightBleedFix(TemplateItem item, int duration, int cost, int hpPenaltyMin, int hpPenaltyMax)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Expected Obj, but got Unknown
		item.Properties.EffectsDamage[(DamageEffectType)1] = new EffectsDamageProperties
		{
			Delay = 0.0,
			Duration = duration,
			FadeOut = 0.0,
			Cost = cost,
			HealthPenaltyMin = hpPenaltyMin,
			HealthPenaltyMax = hpPenaltyMax
		};
	}

	public static void ApplyHeavyBleedFix(TemplateItem item, int duration, int cost, int hpPenaltyMin, int hpPenaltyMax)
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
			HealthPenaltyMin = hpPenaltyMin,
			HealthPenaltyMax = hpPenaltyMax
		};
	}

	public static void ApplyFractureFix(TemplateItem item, int duration, int cost, int hpPenaltyMin, int hpPenaltyMax)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Expected Obj, but got Unknown
		item.Properties.EffectsDamage[(DamageEffectType)2] = new EffectsDamageProperties
		{
			Delay = 0.0,
			Duration = duration,
			FadeOut = 0.0,
			Cost = cost,
			HealthPenaltyMin = hpPenaltyMin,
			HealthPenaltyMax = hpPenaltyMax
		};
	}

	public static void ApplyDestroyedPartFix(TemplateItem item, int duration, int cost, int hpPenaltyMin, int hpPenaltyMax)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Expected Obj, but got Unknown
		item.Properties.EffectsDamage[(DamageEffectType)8] = new EffectsDamageProperties
		{
			Delay = 0.0,
			Duration = duration,
			FadeOut = 0.0,
			Cost = cost,
			HealthPenaltyMin = hpPenaltyMin,
			HealthPenaltyMax = hpPenaltyMax
		};
	}

	public static void ApplyEnergyBonus(TemplateItem item, int value)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected Obj, but got Unknown
		item.Properties.EffectsHealth[(HealthFactor)3] = new EffectsHealthProperties
		{
			Value = value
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

	public static void ApplyEnergyEffect(TemplateItem item, int value)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected Obj, but got Unknown
		item.Properties.EffectsHealth[(HealthFactor)3] = new EffectsHealthProperties
		{
			Value = value
		};
	}
}
