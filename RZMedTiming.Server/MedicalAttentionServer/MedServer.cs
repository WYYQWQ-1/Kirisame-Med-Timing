using Path = System.IO.Path;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MedicalAttentionServer.Helpers;
using SPTarkov.Common.Logger;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace MedicalAttentionServer;

[Injectable(/*Could not decode attribute arguments.*/)]
public class MedServer(SptLogger<MedServer> logger, TemplateTable templateTable, GlobalTable globalTable, ItemConfig itemConfig) : IOnLoad
{
	public Task OnLoadAsync(CancellationToken cancellationToken)
	{
		//IL_0451: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0585: Unknown result type (might be due to invalid IL or missing references)
		//IL_0636: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_087f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0905: Unknown result type (might be due to invalid IL or missing references)
		//IL_0976: Unknown result type (might be due to invalid IL or missing references)
		//IL_09da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a3e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a96: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b2a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b66: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bd6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c49: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cdc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d84: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e14: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e72: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ed0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fbb: Unknown result type (might be due to invalid IL or missing references)
		//IL_105d: Unknown result type (might be due to invalid IL or missing references)
		//IL_1111: Unknown result type (might be due to invalid IL or missing references)
		//IL_111d: Unknown result type (might be due to invalid IL or missing references)
		//IL_107d: Unknown result type (might be due to invalid IL or missing references)
		//IL_1082: Unknown result type (might be due to invalid IL or missing references)
		//IL_1096: Unknown result type (might be due to invalid IL or missing references)
		//IL_10ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_10c6: Expected Obj, but got Unknown
		//IL_10d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_10d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_10eb: Expected Obj, but got Unknown
		//IL_10f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_10fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_1110: Expected Obj, but got Unknown
		//IL_1184: Unknown result type (might be due to invalid IL or missing references)
		//IL_1190: Unknown result type (might be due to invalid IL or missing references)
		//IL_119c: Unknown result type (might be due to invalid IL or missing references)
		//IL_113a: Unknown result type (might be due to invalid IL or missing references)
		//IL_113f: Unknown result type (might be due to invalid IL or missing references)
		//IL_1153: Unknown result type (might be due to invalid IL or missing references)
		//IL_116a: Unknown result type (might be due to invalid IL or missing references)
		//IL_1183: Expected Obj, but got Unknown
		//IL_1203: Unknown result type (might be due to invalid IL or missing references)
		//IL_11b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_11be: Unknown result type (might be due to invalid IL or missing references)
		//IL_11d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_11e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_1202: Expected Obj, but got Unknown
		//IL_126a: Unknown result type (might be due to invalid IL or missing references)
		//IL_1220: Unknown result type (might be due to invalid IL or missing references)
		//IL_1225: Unknown result type (might be due to invalid IL or missing references)
		//IL_1239: Unknown result type (might be due to invalid IL or missing references)
		//IL_1250: Unknown result type (might be due to invalid IL or missing references)
		//IL_1269: Expected Obj, but got Unknown
		//IL_12d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_12dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_12e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_12f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_1287: Unknown result type (might be due to invalid IL or missing references)
		//IL_128c: Unknown result type (might be due to invalid IL or missing references)
		//IL_12a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_12b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_12d0: Expected Obj, but got Unknown
		//IL_135c: Unknown result type (might be due to invalid IL or missing references)
		//IL_1368: Unknown result type (might be due to invalid IL or missing references)
		//IL_1374: Unknown result type (might be due to invalid IL or missing references)
		//IL_1380: Unknown result type (might be due to invalid IL or missing references)
		//IL_138c: Unknown result type (might be due to invalid IL or missing references)
		//IL_1398: Unknown result type (might be due to invalid IL or missing references)
		//IL_13a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_1312: Unknown result type (might be due to invalid IL or missing references)
		//IL_1317: Unknown result type (might be due to invalid IL or missing references)
		//IL_132b: Unknown result type (might be due to invalid IL or missing references)
		//IL_1342: Unknown result type (might be due to invalid IL or missing references)
		//IL_135b: Expected Obj, but got Unknown
		//IL_140b: Unknown result type (might be due to invalid IL or missing references)
		//IL_13c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_13c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_13da: Unknown result type (might be due to invalid IL or missing references)
		//IL_13f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_140a: Expected Obj, but got Unknown
		//IL_1472: Unknown result type (might be due to invalid IL or missing references)
		//IL_1428: Unknown result type (might be due to invalid IL or missing references)
		//IL_142d: Unknown result type (might be due to invalid IL or missing references)
		//IL_1441: Unknown result type (might be due to invalid IL or missing references)
		//IL_1458: Unknown result type (might be due to invalid IL or missing references)
		//IL_1471: Expected Obj, but got Unknown
		//IL_14d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_148f: Unknown result type (might be due to invalid IL or missing references)
		//IL_1494: Unknown result type (might be due to invalid IL or missing references)
		//IL_14a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_14bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_14d8: Expected Obj, but got Unknown
		string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "config.jsonc");
		ModConfig modConfig = null;
		if (File.Exists(path))
		{
			try
			{
				string json = Regex.Replace(Regex.Replace(File.ReadAllText(path), "/\\*.*?\\*/", string.Empty, RegexOptions.Singleline), "//.*?$", string.Empty, RegexOptions.Multiline);
				JsonSerializerOptions options = new JsonSerializerOptions
				{
					AllowTrailingCommas = true
				};
				modConfig = JsonSerializer.Deserialize<ModConfig>(json, options);
			}
			catch (Exception ex)
			{
				logger.Warning("[MA] Failed to parse config.jsonc: " + ex.Message, (Exception)null);
			}
		}
		if (modConfig == null)
		{
			logger.Warning("[MA] No config found or failed to parse 'config.jsonc'. Aborting SpecialSlots OnLoad.", (Exception)null);
			return Task.CompletedTask;
		}
		Dictionary<MongoId, TemplateItem> items = templateTable.Items;
		int num = 11;
		List<string> list = new List<string>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		span[0] = "bigmap";
		span[1] = "develop";
		span[2] = "factory4_day";
		span[3] = "factory4_night";
		span[4] = "interchange";
		span[5] = "laboratory";
		span[6] = "lighthouse";
		span[7] = "rezervbase";
		span[8] = "shoreline";
		span[9] = "tarkovstreets";
		span[10] = "woods";
		num = 18;
		List<string> list2 = new List<string>(num);
		CollectionsMarshal.SetCount(list2, num);
		Span<string> span2 = CollectionsMarshal.AsSpan(list2);
		span2[0] = "bigmap";
		span2[1] = "develop";
		span2[2] = "factory4_day";
		span2[3] = "factory4_night";
		span2[4] = "interchange";
		span2[5] = "laboratory";
		span2[6] = "labyrinth";
		span2[7] = "lighthouse";
		span2[8] = "privatearea";
		span2[9] = "rezervbase";
		span2[10] = "sandbox";
		span2[11] = "sandbox_high";
		span2[12] = "shoreline";
		span2[13] = "suburbs";
		span2[14] = "tarkovstreets";
		span2[15] = "terminal";
		span2[16] = "town";
		span2[17] = "woods";
		num = 22;
		List<string> list3 = new List<string>(num);
		CollectionsMarshal.SetCount(list3, num);
		Span<string> span3 = CollectionsMarshal.AsSpan(list3);
		span3[0] = "544fb3f34bdc2d03748b456a";
		span3[1] = "5c0e530286f7747fa1419862";
		span3[2] = "5c0e531286f7747fa54205c2";
		span3[3] = "5c0e531d86f7747fa23f4d42";
		span3[4] = "5c0e533786f7747fa23f4d47";
		span3[5] = "5c0e534186f7747fa1419867";
		span3[6] = "5c10c8fd86f7743d7d706df3";
		span3[7] = "5ed515c8d380ab312177c0fa";
		span3[8] = "5ed515e03a40a50460332579";
		span3[9] = "5ed515ece452db0eb56fc028";
		span3[10] = "5ed515f6915ec335206e4152";
		span3[11] = "5ed5160a87bb8443d10680b5";
		span3[12] = "5ed51652f6c34d2cc26336a1";
		span3[13] = "5ed5166ad380ab312177c100";
		span3[14] = "5fca138c2a7b221b2852a5c6";
		span3[15] = "5fca13ca637ee0341a484f46";
		span3[16] = "637b60c3b7afa97bfc3d7001";
		span3[17] = "637b612fb7afa97bfc3d7005";
		span3[18] = "637b6179104668754b72f8f5";
		span3[19] = "637b620db7afa97bfc3d7009";
		span3[20] = "637b6251104668754b72f8f9";
		span3[21] = "66507eabf5ddb0818b085b68";
		num = 2;
		List<string> list4 = new List<string>(num);
		CollectionsMarshal.SetCount(list4, num);
		Span<string> span4 = CollectionsMarshal.AsSpan(list4);
		span4[0] = "5448f3a14bdc2d27728b4569";
		span4[1] = "5448f3a64bdc2d60728b456a";
		num = 1;
		List<string> list5 = new List<string>(num);
		CollectionsMarshal.SetCount(list5, num);
		CollectionsMarshal.AsSpan(list5)[0] = "69141913b89af444ac438110";
		if (modConfig.Ai2.Enable)
		{
			TemplateItem valueOrDefault = items.GetValueOrDefault(ItemTpl.MEDKIT_AI2);
			if (valueOrDefault != null)
			{
				logger.Info("Updating AI-2 Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault, modConfig.Ai2);
				if (modConfig.Ai2.AddStopLightBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault, (DamageEffectType)1, modConfig.Ai2.Duration, 30, 100, 100);
				}
				if (modConfig.Ai2.AddStopHeavyBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault, (DamageEffectType)0, modConfig.Ai2.Duration, 30, 100, 100);
				}
				if (modConfig.Ai2.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault, "Ai2Buff", templateTable, globalTable);
				}
			}
		}
		if (modConfig.Car.Enable)
		{
			TemplateItem valueOrDefault2 = items.GetValueOrDefault(ItemTpl.MEDKIT_CAR_FIRST_AID_KIT);
			if (valueOrDefault2 != null)
			{
				logger.Info("Updating CAR Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault2, modConfig.Car);
				if (modConfig.Car.AddStopHeavyBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault2, (DamageEffectType)0, modConfig.Car.Duration, 30, 100, 100);
				}
				if (modConfig.Car.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault2, "CarBuff", templateTable, globalTable);
				}
			}
		}
		if (modConfig.Salewa.Enable)
		{
			TemplateItem valueOrDefault3 = items.GetValueOrDefault(ItemTpl.MEDKIT_SALEWA_FIRST_AID_KIT);
			if (valueOrDefault3 != null)
			{
				logger.Info("Updating Salewa Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault3, modConfig.Salewa);
				if (modConfig.Salewa.AddFixFracture)
				{
					MedkitHelper.ApplyFractureFix(valueOrDefault3, modConfig.Salewa.Duration, 50, 100, 100);
				}
				if (modConfig.Salewa.AddFixBlackedLimb)
				{
					MedkitHelper.ApplyDestroyedPartFix(valueOrDefault3, modConfig.Salewa.Duration, 50, 50, 75);
				}
				if (modConfig.Salewa.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault3, "SalewaBuff", templateTable, globalTable);
				}
			}
		}
		if (modConfig.Ifak.Enable)
		{
			TemplateItem valueOrDefault4 = items.GetValueOrDefault(ItemTpl.MEDKIT_IFAK_INDIVIDUAL_FIRST_AID_KIT);
			if (valueOrDefault4 != null)
			{
				logger.Info("Updating IFAK Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault4, modConfig.Ifak);
				if (modConfig.Ifak.AddFixFracture)
				{
					MedkitHelper.ApplyFractureFix(valueOrDefault4, modConfig.Ifak.Duration, 50, 100, 100);
				}
				if (modConfig.Ifak.AddFixBlackedLimb)
				{
					MedkitHelper.ApplyDestroyedPartFix(valueOrDefault4, modConfig.Ifak.Duration, 50, 75, 100);
				}
				if (modConfig.Ifak.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault4, "IfakBuff", templateTable, globalTable);
				}
			}
		}
		if (modConfig.Sanitar.Enable)
		{
			TemplateItem valueOrDefault5 = items.GetValueOrDefault(ItemTpl.MEDKIT_SANITARS_FIRST_AID_KIT);
			if (valueOrDefault5 != null)
			{
				logger.Info("Updating Sanitar Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault5, modConfig.Sanitar);
				ItemResizeHelper.ResizeItem(valueOrDefault5, itemConfig, "1x1");
				if (modConfig.Sanitar.AddStopLightBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault5, (DamageEffectType)1, modConfig.Sanitar.Duration, 30, 10, 50);
				}
				if (modConfig.Sanitar.AddStopHeavyBleeding)
				{
					MedkitHelper.ApplyBleedFix(valueOrDefault5, (DamageEffectType)0, modConfig.Sanitar.Duration, 30, 10, 50);
				}
				if (modConfig.Sanitar.AddFixFracture)
				{
					MedkitHelper.ApplyFractureFix(valueOrDefault5, modConfig.Sanitar.Duration, 50, 20, 60);
				}
				if (modConfig.Sanitar.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault5, "SanitarBuff", templateTable, globalTable);
				}
			}
		}
		if (modConfig.Afak.Enable)
		{
			TemplateItem valueOrDefault6 = items.GetValueOrDefault(ItemTpl.MEDKIT_AFAK_TACTICAL_INDIVIDUAL_FIRST_AID_KIT);
			if (valueOrDefault6 != null)
			{
				logger.Info("Updating AFAK Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault6, modConfig.Afak);
				if (modConfig.Afak.AddFixFracture)
				{
					MedkitHelper.ApplyFractureFix(valueOrDefault6, modConfig.Afak.Duration, 50, 100, 100);
				}
				if (modConfig.Afak.AddFixBlackedLimb)
				{
					MedkitHelper.ApplyDestroyedPartFix(valueOrDefault6, modConfig.Afak.Duration, 50, 100, 100);
				}
				if (modConfig.Afak.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault6, "AfakBuff", templateTable, globalTable);
				}
			}
		}
		if (modConfig.Grizzly.Enable)
		{
			TemplateItem valueOrDefault7 = items.GetValueOrDefault(ItemTpl.MEDKIT_GRIZZLY_MEDICAL_KIT);
			if (valueOrDefault7 != null)
			{
				logger.Info("Updating Grizzly Medkit properties...", (Exception)null);
				MedkitHelper.ApplyBaseMedkitSettings(valueOrDefault7, modConfig.Grizzly);
				if (modConfig.Grizzly.AddFixBlackedLimb)
				{
					MedkitHelper.ApplyDestroyedPartFix(valueOrDefault7, modConfig.Grizzly.Duration, 50, 80, 100);
				}
				if (modConfig.Grizzly.HealOverTime)
				{
					BuffHelper.ApplyBuff(valueOrDefault7, "GrizzlyBuff", templateTable, globalTable);
				}
			}
		}
		if (modConfig.Analgin.Enable)
		{
			TemplateItem valueOrDefault8 = items.GetValueOrDefault(ItemTpl.DRUGS_ANALGIN_PAINKILLERS);
			if (valueOrDefault8 != null)
			{
				logger.Info("Updating Analgin Pill properties...", (Exception)null);
				PillHelper.ApplyBasePillSettings(valueOrDefault8, modConfig.Analgin);
				if (modConfig.Analgin.AddEnergyIncrease)
				{
					CommonEffectsHelper.ApplyEnergyEffect(valueOrDefault8, 15);
				}
				CommonEffectsHelper.ApplyHydrationPenalty(valueOrDefault8, -2);
				if (modConfig.Analgin.AddRadExposureFix)
				{
					CommonEffectsHelper.ApplyRadExposureFix(valueOrDefault8);
				}
			}
		}
		if (modConfig.Augmentin.Enable)
		{
			TemplateItem valueOrDefault9 = items.GetValueOrDefault(ItemTpl.DRUGS_AUGMENTIN_ANTIBIOTIC_PILLS);
			if (valueOrDefault9 != null)
			{
				logger.Info("Updating Augmentin Pill properties...", (Exception)null);
				PillHelper.ApplyBasePillSettings(valueOrDefault9, modConfig.Augmentin);
				CommonEffectsHelper.ApplyEnergyEffect(valueOrDefault9, 15);
				CommonEffectsHelper.ApplyHydrationPenalty(valueOrDefault9, -2);
				if (modConfig.Augmentin.AddRadExposureFix)
				{
					CommonEffectsHelper.ApplyRadExposureFix(valueOrDefault9);
				}
			}
		}
		if (modConfig.Ibuprofen.Enable)
		{
			TemplateItem valueOrDefault10 = items.GetValueOrDefault(ItemTpl.DRUGS_IBUPROFEN_PAINKILLERS);
			if (valueOrDefault10 != null)
			{
				logger.Info("Updating Ibuprofen Pill properties...", (Exception)null);
				PillHelper.ApplyBasePillSettings(valueOrDefault10, modConfig.Ibuprofen);
				CommonEffectsHelper.ApplyEnergyEffect(valueOrDefault10, 15);
				CommonEffectsHelper.ApplyHydrationPenalty(valueOrDefault10, -2);
				if (modConfig.Ibuprofen.AddRadExposureFix)
				{
					CommonEffectsHelper.ApplyRadExposureFix(valueOrDefault10);
				}
			}
		}
		if (modConfig.Aseptic.Enable)
		{
			TemplateItem valueOrDefault11 = items.GetValueOrDefault(ItemTpl.MEDICAL_ASEPTIC_BANDAGE);
			if (valueOrDefault11 != null)
			{
				logger.Info("Updating Aseptic Bandage properties...", (Exception)null);
				BandageHelper.ApplyBaseBandageSettings(valueOrDefault11, modConfig.Aseptic);
				if (modConfig.Aseptic.AddStopHeavyBleeding)
				{
					BandageHelper.ApplyHeavyBleedFix(valueOrDefault11);
				}
			}
		}
		if (modConfig.Army.Enable)
		{
			TemplateItem valueOrDefault12 = items.GetValueOrDefault(ItemTpl.MEDICAL_ARMY_BANDAGE);
			if (valueOrDefault12 != null)
			{
				logger.Info("Updating Army Bandage properties...", (Exception)null);
				BandageHelper.ApplyBaseBandageSettings(valueOrDefault12, modConfig.Army);
				if (modConfig.Army.AddStopHeavyBleeding)
				{
					BandageHelper.ApplyHeavyBleedFix(valueOrDefault12);
				}
			}
		}
		if (modConfig.Splint.Enable)
		{
			TemplateItem valueOrDefault13 = items.GetValueOrDefault(ItemTpl.MEDICAL_IMMOBILIZING_SPLINT);
			if (valueOrDefault13 != null)
			{
				logger.Info("Updating Splint properties...", (Exception)null);
				SplintHelper.ApplyBaseSplintSettings(valueOrDefault13, modConfig.Splint);
			}
		}
		if (modConfig.AluminumSplint.Enable)
		{
			TemplateItem valueOrDefault14 = items.GetValueOrDefault(ItemTpl.MEDICAL_ALUMINUM_SPLINT);
			if (valueOrDefault14 != null)
			{
				logger.Info("Updating Aluminum Splint properties...", (Exception)null);
				SplintHelper.ApplyBaseSplintSettings(valueOrDefault14, modConfig.AluminumSplint);
			}
		}
		if (modConfig.Vaseline.Enable)
		{
			TemplateItem valueOrDefault15 = items.GetValueOrDefault(ItemTpl.DRUGS_VASELINE_BALM);
			if (valueOrDefault15 != null)
			{
				logger.Info("Updating Vaseline properties...", (Exception)null);
				TopicalHelper.ApplyBaseTopicalSettings(valueOrDefault15, modConfig.Vaseline);
				CommonEffectsHelper.ApplyPainSuppression(valueOrDefault15, 600);
				CommonEffectsHelper.ApplyEnergyEffect(valueOrDefault15, -2);
				CommonEffectsHelper.ApplyHydrationPenalty(valueOrDefault15, -2);
				if (modConfig.Vaseline.AddRadExposureFix)
				{
					CommonEffectsHelper.ApplyRadExposureFix(valueOrDefault15);
				}
			}
		}
		if (modConfig.GoldenStarBalm.Enable)
		{
			TemplateItem valueOrDefault16 = items.GetValueOrDefault(ItemTpl.DRUGS_GOLDEN_STAR_BALM);
			if (valueOrDefault16 != null)
			{
				logger.Info("Updating Golden Star Balm properties...", (Exception)null);
				TopicalHelper.ApplyBaseTopicalSettings(valueOrDefault16, modConfig.GoldenStarBalm);
				CommonEffectsHelper.ApplyPainSuppression(valueOrDefault16, 600);
				CommonEffectsHelper.ApplyEnergyEffect(valueOrDefault16, -2);
				CommonEffectsHelper.ApplyHydrationPenalty(valueOrDefault16, -2);
				if (modConfig.GoldenStarBalm.AddRadExposureFix)
				{
					CommonEffectsHelper.ApplyRadExposureFix(valueOrDefault16);
				}
			}
		}
		if (modConfig.CMSSurgicalKit.Enable)
		{
			TemplateItem valueOrDefault17 = items.GetValueOrDefault(ItemTpl.MEDICAL_CMS_SURGICAL_KIT);
			if (valueOrDefault17 != null)
			{
				logger.Info("Updating CMS Surgical Kit properties...", (Exception)null);
				SurgicalHelper.ApplyBaseSurgicalSettings(valueOrDefault17, modConfig.CMSSurgicalKit);
				if (modConfig.CMSSurgicalKit.AddStopLightBleeding)
				{
					SurgicalHelper.ApplyLightBleedFix(valueOrDefault17, 60, 30, 100, 100);
				}
				if (modConfig.CMSSurgicalKit.AddStopHeavyBleeding)
				{
					SurgicalHelper.ApplyHeavyBleedFix(valueOrDefault17, 60, 30, 100, 100);
				}
				if (modConfig.CMSSurgicalKit.AddFixFracture)
				{
					SurgicalHelper.ApplyFractureFix(valueOrDefault17, 60, 50, 70, 90);
				}
			}
		}
		if (modConfig.SanitarSurgicalKit.Enable)
		{
			TemplateItem valueOrDefault18 = items.GetValueOrDefault(ItemTpl.MEDICAL_SANITAR_KIT);
			if (valueOrDefault18 != null)
			{
				logger.Info("Updating Sanitar Surgical Kit properties...", (Exception)null);
				SurgicalHelper.ApplyBaseSurgicalSettings(valueOrDefault18, modConfig.SanitarSurgicalKit);
				ItemResizeHelper.ResizeItem(valueOrDefault18, itemConfig, "2x1");
				if (modConfig.SanitarSurgicalKit.AddStopLightBleeding)
				{
					SurgicalHelper.ApplyLightBleedFix(valueOrDefault18, 60, 30, 50, 70);
				}
				if (modConfig.SanitarSurgicalKit.AddStopHeavyBleeding)
				{
					SurgicalHelper.ApplyHeavyBleedFix(valueOrDefault18, 60, 30, 50, 70);
				}
				if (modConfig.SanitarSurgicalKit.AddFixFracture)
				{
					SurgicalHelper.ApplyFractureFix(valueOrDefault18, 60, 100, 10, 60);
				}
			}
		}
		if (modConfig.Surv12FieldSurgicalKit.Enable)
		{
			TemplateItem valueOrDefault19 = items.GetValueOrDefault(ItemTpl.MEDICAL_SURV12_FIELD_SURGICAL_KIT);
			if (valueOrDefault19 != null)
			{
				logger.Info("Updating Surv-12 Field Surgical Kit properties...", (Exception)null);
				SurgicalHelper.ApplyBaseSurgicalSettings(valueOrDefault19, modConfig.Surv12FieldSurgicalKit);
				if (modConfig.Surv12FieldSurgicalKit.AddStopLightBleeding)
				{
					SurgicalHelper.ApplyLightBleedFix(valueOrDefault19, 60, 30, 100, 100);
				}
				if (modConfig.Surv12FieldSurgicalKit.AddStopHeavyBleeding)
				{
					SurgicalHelper.ApplyHeavyBleedFix(valueOrDefault19, 60, 30, 100, 100);
				}
				if (modConfig.Surv12FieldSurgicalKit.AddFixFracture)
				{
					SurgicalHelper.ApplyFractureFix(valueOrDefault19, 60, 50, 70, 90);
				}
			}
		}
		if (modConfig.Esmarch.Enable)
		{
			TemplateItem valueOrDefault20 = items.GetValueOrDefault(ItemTpl.MEDICAL_ESMARCH_TOURNIQUET);
			if (valueOrDefault20 != null)
			{
				logger.Info("Updating Esmarch Tourniquet properties...", (Exception)null);
				valueOrDefault20.Properties.MaxHpResource = modConfig.Esmarch.hpResource;
				valueOrDefault20.Properties.MedUseTime = 1.0;
			}
		}
		if (modConfig.CalokB.Enable)
		{
			TemplateItem valueOrDefault21 = items.GetValueOrDefault(ItemTpl.MEDICAL_CALOKB_HEMOSTATIC_APPLICATOR);
			if (valueOrDefault21 != null)
			{
				logger.Info("Updating Calok-B Tourniquet properties...", (Exception)null);
				valueOrDefault21.Properties.MaxHpResource = modConfig.CalokB.hpResource;
				valueOrDefault21.Properties.MedUseTime = 1.0;
			}
		}
		if (modConfig.Cat.Enable)
		{
			TemplateItem valueOrDefault22 = items.GetValueOrDefault(ItemTpl.MEDICAL_CAT_HEMOSTATIC_TOURNIQUET);
			if (valueOrDefault22 != null)
			{
				logger.Info("Updating CAT Tourniquet properties...", (Exception)null);
				valueOrDefault22.Properties.MaxHpResource = modConfig.Cat.hpResource;
				valueOrDefault22.Properties.MedUseTime = 1.0;
			}
		}
		if (modConfig.AllInjectors.Enable)
		{
			logger.Info("Applying AllInjectors settings to all stimulators...", (Exception)null);
			List<TemplateItem> list6 = (from kvp in items.Where((KeyValuePair<MongoId, TemplateItem> kvp) =>
				{
					//IL_000c: Unknown result type (might be due to invalid IL or missing references)
					//IL_0016: Unknown result type (might be due to invalid IL or missing references)
					TemplateItem value = kvp.Value;
					return value != null && value.Parent == ((MongoId)"5448f3a64bdc2d60728b456a");
				})
				select kvp.Value into t
				where t != (TemplateItem)null
				select t).ToList();
			TemplateItem valueOrDefault23 = items.GetValueOrDefault(((MongoId)"544fb3f34bdc2d03748b456a"));
			if (valueOrDefault23 != null)
			{
				list6.Add(valueOrDefault23);
			}
			logger.Info($"Detected {list6.Count} stimulators (including Morphine).", (Exception)null);
			foreach (TemplateItem item in list6)
			{
				item.Properties.MaxHpResource = modConfig.AllInjectors.Uses;
			}
			TemplateItem valueOrDefault24 = items.GetValueOrDefault(ItemTpl.DRUGS_MORPHINE_INJECTOR);
			if (valueOrDefault24 != null)
			{
				valueOrDefault24.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.Morphine.Duration,
					FadeOut = 0.0
				};
				valueOrDefault24.Properties.EffectsHealth[(HealthFactor)3] = new EffectsHealthProperties
				{
					Value = -2.0
				};
				valueOrDefault24.Properties.EffectsHealth[(HealthFactor)2] = new EffectsHealthProperties
				{
					Value = -2.0
				};
			}
			items.GetValueOrDefault(ItemTpl.STIM_SJ1_TGLABS_COMBAT_STIMULANT_INJECTOR);
			TemplateItem valueOrDefault25 = items.GetValueOrDefault(ItemTpl.STIM_ETGCHANGE_REGENERATIVE_STIMULANT_INJECTOR);
			if (valueOrDefault25 != null)
			{
				valueOrDefault25.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.eTGchange.Duration,
					FadeOut = 0.0
				};
			}
			items.GetValueOrDefault(ItemTpl.STIM_SJ6_TGLABS_COMBAT_STIMULANT_INJECTOR);
			items.GetValueOrDefault(ItemTpl.STIM_SJ9_TGLABS_COMBAT_STIMULANT_INJECTOR);
			TemplateItem valueOrDefault26 = items.GetValueOrDefault(ItemTpl.STIM_PROPITAL_REGENERATIVE_STIMULANT_INJECTOR);
			if (valueOrDefault26 != null)
			{
				valueOrDefault26.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.Propital.Duration,
					FadeOut = 0.0
				};
			}
			TemplateItem valueOrDefault27 = items.GetValueOrDefault(ItemTpl.STIM_ZAGUSTIN_HEMOSTATIC_DRUG_INJECTOR);
			if (valueOrDefault27 != null)
			{
				valueOrDefault27.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.Zagustin.Duration,
					FadeOut = 0.0
				};
			}
			TemplateItem valueOrDefault28 = items.GetValueOrDefault(ItemTpl.STIM_ADRENALINE_INJECTOR);
			if (valueOrDefault28 != null)
			{
				valueOrDefault28.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.Adrenaline.Duration,
					FadeOut = 0.0
				};
			}
			items.GetValueOrDefault(ItemTpl.STIM_MELDONIN_INJECTOR);
			items.GetValueOrDefault(ItemTpl.STIM_AHF1M_STIMULANT_INJECTOR);
			items.GetValueOrDefault(ItemTpl.STIM_3BTG_STIMULANT_INJECTOR);
			TemplateItem valueOrDefault29 = items.GetValueOrDefault(ItemTpl.STIM_L1_NOREPINEPHRINE_INJECTOR);
			if (valueOrDefault29 != null)
			{
				valueOrDefault29.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.Norepinephrine.Duration,
					FadeOut = 0.0
				};
			}
			items.GetValueOrDefault(ItemTpl.STIM_P22_PRODUCT_22_STIMULANT_INJECTOR);
			items.GetValueOrDefault(ItemTpl.STIM_OBDOLBOS_COCKTAIL_INJECTOR);
			items.GetValueOrDefault(ItemTpl.STIM_MULE_STIMULANT_INJECTOR);
			items.GetValueOrDefault(ItemTpl.STIM_XTG12_ANTIDOTE_INJECTOR);
			items.GetValueOrDefault(ItemTpl.STIM_OBDOLBOS_2_COCKTAIL_INJECTOR);
			items.GetValueOrDefault(ItemTpl.STIM_SJ12_TGLABS_COMBAT_STIMULANT_INJECTOR);
			TemplateItem valueOrDefault30 = items.GetValueOrDefault(ItemTpl.STIM_PERFOTORAN_BLUE_BLOOD_STIMULANT_INJECTOR);
			if (valueOrDefault30 != null)
			{
				valueOrDefault30.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.Perfotoran.Duration,
					FadeOut = 0.0
				};
			}
			TemplateItem valueOrDefault31 = items.GetValueOrDefault(ItemTpl.STIM_TRIMADOL_STIMULANT_INJECTOR);
			if (valueOrDefault31 != null)
			{
				valueOrDefault31.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.Trimadol.Duration,
					FadeOut = 0.0
				};
			}
			TemplateItem valueOrDefault32 = items.GetValueOrDefault(ItemTpl.STIM_PNB_PRODUCT_16_STIMULANT_INJECTOR);
			if (valueOrDefault32 != null)
			{
				valueOrDefault32.Properties.EffectsDamage[(DamageEffectType)7] = new EffectsDamageProperties
				{
					Delay = 0.0,
					Duration = modConfig.Pnb.Duration,
					FadeOut = 0.0
				};
			}
			items.GetValueOrDefault(ItemTpl.STIM_2A2BTG_STIMULANT_INJECTOR);
		}
		return Task.CompletedTask;
	}
}
