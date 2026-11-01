using System;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace MedicalAttentionServer.Helpers;

public static class MedkitHelper
{
	public static void ApplyBaseMedkitSettings(TemplateItem item, dynamic configSection)
	{
		item.Properties.MaxHpResource = configSection.hpResource;
		item.Properties.MedUseTime = 1.0;
		item.Properties.HpResourceRate = configSection.hpResourceRate;
	}

	public static void ApplyBleedFix(TemplateItem item, DamageEffectType type, int duration, int cost, int hpMin, int hpMax)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Expected Obj, but got Unknown
		item.Properties.EffectsDamage[type] = new EffectsDamageProperties
		{
			Delay = 0.0,
			Duration = duration,
			FadeOut = 0.0,
			Cost = cost,
			HealthPenaltyMin = hpMin,
			HealthPenaltyMax = hpMax
		};
	}

	public static void ApplyBuff(TemplateItem item, string buffId, Action<string> pushBuff)
	{
		pushBuff(buffId);
		item.Properties.StimulatorBuffs = buffId;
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
}
