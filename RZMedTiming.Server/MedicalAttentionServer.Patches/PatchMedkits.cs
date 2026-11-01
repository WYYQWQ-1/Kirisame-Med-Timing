using Path = System.IO.Path;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MedicalAttentionServer.Helpers;
using SPTarkov.Common.Logger;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace MedicalAttentionServer.Patches;

public static class PatchMedkits
{
	public static void ApplyPatches(SptLogger<MedServer> logger, TemplateTable templateTable, GlobalTable globalTable, ItemConfig itemConfig, ModHelper modHelper)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		string directoryName = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		ModConfig jsonDataFromFile = modHelper.GetJsonDataFromFile<ModConfig>(directoryName, "config.jsonc");
		if (jsonDataFromFile == null)
		{
			logger.Warning("Medkits config not found - skipping medkit patches", (Exception)null);
			return;
		}
		if (jsonDataFromFile.Ai2.Enable)
		{
			TemplateItem valueOrDefault = templateTable.Items.GetValueOrDefault(ItemTpl.MEDKIT_AI2);
			if (valueOrDefault != null)
			{
				logger.Info("Updating AI-2 Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault, jsonDataFromFile.Ai2);
				if (jsonDataFromFile.Ai2.AddStopLightBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault, (DamageEffectType)1, jsonDataFromFile.Ai2.Duration, 30, 100, 100);
				}
				if (jsonDataFromFile.Ai2.AddStopHeavyBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault, (DamageEffectType)0, jsonDataFromFile.Ai2.Duration, 30, 100, 100);
				}
				if (jsonDataFromFile.Ai2.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault, "Ai2Buff", templateTable, globalTable);
				}
			}
		}
		if (jsonDataFromFile.Car.Enable)
		{
			TemplateItem valueOrDefault2 = templateTable.Items.GetValueOrDefault(ItemTpl.MEDKIT_CAR_FIRST_AID_KIT);
			if (valueOrDefault2 != null)
			{
				logger.Info("Updating CAR Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault2, jsonDataFromFile.Car);
				if (jsonDataFromFile.Car.AddStopHeavyBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault2, (DamageEffectType)0, jsonDataFromFile.Car.Duration, 30, 100, 100);
				}
				if (jsonDataFromFile.Car.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault2, "CarBuff", templateTable, globalTable);
				}
			}
		}
		if (jsonDataFromFile.Salewa.Enable)
		{
			TemplateItem valueOrDefault3 = templateTable.Items.GetValueOrDefault(ItemTpl.MEDKIT_SALEWA_FIRST_AID_KIT);
			if (valueOrDefault3 != null)
			{
				logger.Info("Updating Salewa Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault3, jsonDataFromFile.Salewa);
				if (jsonDataFromFile.Salewa.AddFixFracture)
				{
					MedkitHelper.ApplyFractureFix(valueOrDefault3, jsonDataFromFile.Salewa.Duration, 50, 100, 100);
				}
				if (jsonDataFromFile.Salewa.AddFixBlackedLimb)
				{
					MedkitHelper.ApplyDestroyedPartFix(valueOrDefault3, jsonDataFromFile.Salewa.Duration, 50, 50, 75);
				}
				if (jsonDataFromFile.Salewa.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault3, "SalewaBuff", templateTable, globalTable);
				}
			}
		}
		if (jsonDataFromFile.Ifak.Enable)
		{
			TemplateItem valueOrDefault4 = templateTable.Items.GetValueOrDefault(ItemTpl.MEDKIT_IFAK_INDIVIDUAL_FIRST_AID_KIT);
			if (valueOrDefault4 != null)
			{
				logger.Info("Updating IFAK Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault4, jsonDataFromFile.Ifak);
				if (jsonDataFromFile.Ifak.AddFixFracture)
				{
					MedkitHelper.ApplyFractureFix(valueOrDefault4, jsonDataFromFile.Ifak.Duration, 50, 100, 100);
				}
				if (jsonDataFromFile.Ifak.AddFixBlackedLimb)
				{
					MedkitHelper.ApplyDestroyedPartFix(valueOrDefault4, jsonDataFromFile.Ifak.Duration, 50, 75, 100);
				}
				if (jsonDataFromFile.Ifak.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault4, "IfakBuff", templateTable, globalTable);
				}
			}
		}
		if (jsonDataFromFile.Sanitar.Enable)
		{
			TemplateItem valueOrDefault5 = templateTable.Items.GetValueOrDefault(ItemTpl.MEDKIT_SANITARS_FIRST_AID_KIT);
			if (valueOrDefault5 != null)
			{
				logger.Info("Updating Sanitar Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault5, jsonDataFromFile.Sanitar);
				ItemResizeHelper.ResizeItem(valueOrDefault5, itemConfig, "1x1");
				if (jsonDataFromFile.Sanitar.AddStopLightBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault5, (DamageEffectType)1, jsonDataFromFile.Sanitar.Duration, 30, 10, 50);
				}
				if (jsonDataFromFile.Sanitar.AddStopHeavyBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault5, (DamageEffectType)0, jsonDataFromFile.Sanitar.Duration, 30, 10, 50);
				}
				if (jsonDataFromFile.Sanitar.AddFixFracture)
				{
					MedkitHelper.ApplyFractureFix(valueOrDefault5, jsonDataFromFile.Sanitar.Duration, 50, 20, 60);
				}
				if (jsonDataFromFile.Sanitar.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault5, "SanitarBuff", templateTable, globalTable);
				}
			}
		}
		if (jsonDataFromFile.Afak.Enable)
		{
			TemplateItem valueOrDefault6 = templateTable.Items.GetValueOrDefault(ItemTpl.MEDKIT_AFAK_TACTICAL_INDIVIDUAL_FIRST_AID_KIT);
			if (valueOrDefault6 != null)
			{
				logger.Info("Updating AFAK Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault6, jsonDataFromFile.Afak);
				if (jsonDataFromFile.Afak.AddFixFracture)
				{
					MedkitHelper.ApplyFractureFix(valueOrDefault6, jsonDataFromFile.Afak.Duration, 50, 100, 100);
				}
				if (jsonDataFromFile.Afak.AddFixBlackedLimb)
				{
					MedkitHelper.ApplyDestroyedPartFix(valueOrDefault6, jsonDataFromFile.Afak.Duration, 50, 100, 100);
				}
				if (jsonDataFromFile.Afak.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault6, "AfakBuff", templateTable, globalTable);
				}
			}
		}
		if (!jsonDataFromFile.Grizzly.Enable)
		{
			return;
		}
		TemplateItem valueOrDefault7 = templateTable.Items.GetValueOrDefault(ItemTpl.MEDKIT_GRIZZLY_MEDICAL_KIT);
		if (valueOrDefault7 != null)
		{
			logger.Info("Updating Grizzly Medkit properties...", (Exception)null);
			MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault7, jsonDataFromFile.Grizzly);
			if (jsonDataFromFile.Grizzly.AddFixBlackedLimb)
			{
				MedkitHelper.ApplyDestroyedPartFix(valueOrDefault7, jsonDataFromFile.Grizzly.Duration, 50, 80, 100);
			}
			if (jsonDataFromFile.Grizzly.HealOverTime)
			{
				BuffHelper.ApplyBuff(valueOrDefault7, "GrizzlyBuff", templateTable, globalTable);
			}
		}
	}
}
