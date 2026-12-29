using Path = System.IO.Path;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables.Globals;
using SPTarkov.Server.Core.Servers;

namespace KirisameMedTiming.Server;

[Injectable(/*Could not decode attribute arguments.*/)]
public class MedTimingServer(ISptLogger<MedTimingServer> logger, ModHelper modHelper, TemplateTable templateTable, GlobalTable globalTable, SaveServer saveServer) : IOnLoad
{
	private sealed class BuffOverride
	{
		public string Type = "";

		public double Duration;

		public double Value;

		public bool HasValue;

		public double Delay;

		public bool HasDelay;

		public string SkillName = "";

		public bool HasSkill;

		public bool Enabled = true;

		/// <summary>位置/正向标记（客户端 JSON 的 pos）。原代码把 pos 误当成 Enabled 使用，这里独立出来。</summary>
		public bool Pos;
	}

	private static readonly MongoId[] SurgicalKitIds = new MongoId[3]
	{
		new MongoId("5d02778e86f774203e7dedbe"),
		new MongoId("5d02797c86f774203f38e30a"),
		new MongoId("5e99735686f7744bfc4af32c")
	};

	private static readonly MongoId InjectorParentId = new MongoId("5448f3a64bdc2d60728b456a");

	private static readonly MongoId DrugsParentId = new MongoId("5448f3a14bdc2d27728b4569");

	private readonly Dictionary<string, List<BuffOverride>> _injectorBuffOverrides = new Dictionary<string, List<BuffOverride>>();

	private static readonly HashSet<string> PositiveBuffTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "HealthRate", "SkillRate", "MaxStamina", "StaminaRate", "WeightLimit" };

	public Task OnLoadAsync(CancellationToken cancellationToken)
	{
		try
		{
			Execute();
		}
		catch (Exception value)
		{
			logger.Error($"[KirisameMedTiming] Fatal: {value}", (Exception)null);
		}
		return Task.CompletedTask;
	}

	private void Execute()
	{
		string absolutePathToModFolder = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
		string configPath = Path.Combine(absolutePathToModFolder, "config.json");
		MedTimingConfig medTimingConfig = (File.Exists(configPath) ? (modHelper.GetJsonDataFromFile<MedTimingConfig>(absolutePathToModFolder, "config.json") ?? new MedTimingConfig()) : new MedTimingConfig());
		Dictionary<MongoId, TemplateItem> items = templateTable.Items;
		Dictionary<MongoId, CategorySettings> table = LoadClientOverrides(absolutePathToModFolder, medTimingConfig);
		if (medTimingConfig.Surgery.Enabled)
		{
			ApplySurgeryNoPenalty(items, medTimingConfig.Surgery);
		}
		else
		{
			logger.Info("[KirisameMedTiming] Surgery feature disabled by config, skipping", (Exception)null);
		}
		if (medTimingConfig.MedUseTime.Enabled)
		{
			ApplyMedUseTime(items, medTimingConfig.MedUseTime);
		}
		else
		{
			logger.Info("[KirisameMedTiming] MedUseTime feature disabled by config, skipping", (Exception)null);
		}
		if (medTimingConfig.DrugBuffs.Enabled)
		{
			ApplyDrugBuffDurations(medTimingConfig.DrugBuffs);
		}
		else
		{
			logger.Info("[KirisameMedTiming] DrugBuffs feature disabled by config, skipping", (Exception)null);
		}
		ApplyCategoryOverrides(items, medTimingConfig.Categories);
		ApplyItemOverrides(items, table);
		InstallMedKitDurabilitySync(medTimingConfig, items, table);
		ApplyInjectorBuffs(items, table, globalTable);
		DumpInjectorBuffs(items, globalTable, absolutePathToModFolder);
		ApplyInjectorBuffOverrides(items, globalTable);
		DumpMedicalItems(items, absolutePathToModFolder);
	}

	private void DumpMedicalItems(Dictionary<MongoId, TemplateItem> items, string modPath)
	{
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			List<string> list = new List<string> { "id\tcategory\tuseTime\thpResource\thpResourceRate\tduration\tstopLight\tstopHeavy\tfixFracture\tfixBlacked\tpainKiller\tradFix\tbuffPositive\tbuffNegative" };
			foreach (TemplateItem value in items.Values)
			{
				TemplateItemProperties properties = value.Properties;
				if (!((properties != null) ? properties.MedUseTime : ((double?)null)).HasValue)
				{
					continue;
				}
				string text;
				if (value.Parent == InjectorParentId)
				{
					text = "injector";
				}
				else
				{
					text = ((value.Parent == DrugsParentId) ? "pill" : "medkit");
				}
				Dictionary<DamageEffectType, EffectsDamageProperties> effectsDamage = properties.EffectsDamage;
				int num = 0;
				if (effectsDamage != null)
				{
					foreach (EffectsDamageProperties value2 in effectsDamage.Values)
					{
						double? num2 = ((value2 != null) ? value2.Duration : ((double?)null));
						if (num2.HasValue)
						{
							double valueOrDefault = num2.GetValueOrDefault();
							if (valueOrDefault > (double)num)
							{
								num = (int)valueOrDefault;
							}
						}
					}
				}
				InlineArray14<string> buffer = default;
				buffer[0] = ((object)value.Id/*cast due to constrained. prefix*/).ToString();
				buffer[1] = text;
				buffer[2] = properties.MedUseTime.Value.ToString("F2", invariantCulture);
				buffer[3] = properties.MaxHpResource?.ToString(invariantCulture) ?? string.Empty;
				buffer[4] = properties.HpResourceRate?.ToString(invariantCulture) ?? string.Empty;
				buffer[5] = num.ToString(invariantCulture);
				buffer[6] = Flag(effectsDamage, (DamageEffectType)1);
				buffer[7] = Flag(effectsDamage, (DamageEffectType)0);
				buffer[8] = Flag(effectsDamage, (DamageEffectType)2);
				buffer[9] = Flag(effectsDamage, (DamageEffectType)8);
				buffer[10] = Flag(effectsDamage, (DamageEffectType)7);
				buffer[11] = Flag(effectsDamage, (DamageEffectType)6);
				buffer[12] = ((text == "injector") ? "1" : string.Empty);
				buffer[13] = ((text == "injector") ? "1" : string.Empty);
				list.Add(string.Join('\t', (ReadOnlySpan<string?>)buffer));
			}
			File.WriteAllLines(Path.Combine(modPath, "medical_items.tsv"), list);
			logger.Info($"[KirisameMedTiming] Exported medical item list: {list.Count - 1} entries -> medical_items.tsv", (Exception)null);
		}
		catch (Exception ex)
		{
			logger.Warning("[KirisameMedTiming] Failed to export the medical item list: " + ex.Message, (Exception)null);
		}
	}

	private void ApplyCategoryOverrides(Dictionary<MongoId, TemplateItem> items, CategoryConfig cfg)
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		if (cfg == null || (!cfg.AllMedical.Enable && !cfg.Injectors.Enable && !cfg.Pills.Enable && !cfg.Medkits.Enable))
		{
			return;
		}
		int num = 0;
		foreach (TemplateItem value in items.Values)
		{
			TemplateItemProperties properties = value.Properties;
			if (((properties != null) ? properties.MedUseTime : ((double?)null)).HasValue)
			{
				bool flag = value.Parent == InjectorParentId;
				bool flag2 = value.Parent == DrugsParentId;
				bool flag3 = !flag && !flag2 && properties.MaxHpResource.HasValue;
				CategorySettings categorySettings = (cfg.AllMedical.Enable ? cfg.AllMedical : null);
				if (flag && cfg.Injectors.Enable)
				{
					categorySettings = Overlay(categorySettings, cfg.Injectors);
				}
				else if (flag2 && cfg.Pills.Enable)
				{
					categorySettings = Overlay(categorySettings, cfg.Pills);
				}
				else if (flag3 && cfg.Medkits.Enable)
				{
					categorySettings = Overlay(categorySettings, cfg.Medkits);
				}
				if (categorySettings != null && ApplySettings(value, categorySettings, flag))
				{
					num++;
				}
			}
		}
		logger.Info($"[KirisameMedTiming] Category overrides applied to {num} medical items", (Exception)null);
	}

	private static CategorySettings Overlay(CategorySettings? b, CategorySettings o)
	{
		if (b == null)
		{
			return o;
		}
		return new CategorySettings
		{
			Enable = true,
			UseTimeMultiplier = (o.UseTimeMultiplier ?? b.UseTimeMultiplier),
			HpResource = (o.HpResource ?? b.HpResource),
			HpResourceRate = (o.HpResourceRate ?? b.HpResourceRate),
			Duration = (o.Duration ?? b.Duration),
			Uses = (o.Uses ?? b.Uses),
			UseTime = (o.UseTime ?? b.UseTime),
			StopLight = (o.StopLight ?? b.StopLight),
			StopHeavy = (o.StopHeavy ?? b.StopHeavy),
			FixFracture = (o.FixFracture ?? b.FixFracture),
			FixBlacked = (o.FixBlacked ?? b.FixBlacked),
			PainKiller = (o.PainKiller ?? b.PainKiller),
			RadFix = (o.RadFix ?? b.RadFix),
			BuffPositive = (o.BuffPositive ?? b.BuffPositive),
			BuffNegative = (o.BuffNegative ?? b.BuffNegative)
		};
	}

	private static bool ApplySettings(TemplateItem item, CategorySettings s, bool isInjector)
	{
		TemplateItemProperties properties = item.Properties;
		if (properties == null)
		{
			return false;
		}
		bool result = false;
		double? useTime = s.UseTime;
		if (useTime.HasValue)
		{
			double valueOrDefault = useTime.GetValueOrDefault();
			if (valueOrDefault > 0.0)
			{
				properties.MedUseTime = Math.Round(valueOrDefault, 2);
				result = true;
				goto IL_00b0;
			}
		}
		useTime = s.UseTimeMultiplier;
		if (useTime.HasValue)
		{
			double valueOrDefault2 = useTime.GetValueOrDefault();
			if (valueOrDefault2 > 0.0)
			{
				useTime = properties.MedUseTime;
				if (useTime.HasValue)
				{
					double valueOrDefault3 = useTime.GetValueOrDefault();
					properties.MedUseTime = Math.Max(0.05, Math.Round(valueOrDefault3 * valueOrDefault2, 2));
					result = true;
				}
			}
		}
		goto IL_00b0;
		IL_00b0:
		useTime = s.HpResourceRate;
		if (useTime.HasValue)
		{
			double valueOrDefault4 = useTime.GetValueOrDefault();
			properties.HpResourceRate = valueOrDefault4;
			result = true;
		}
		double? num = ((!isInjector) ? s.HpResource : (s.Uses ?? s.HpResource));
		if (num.HasValue)
		{
			double valueOrDefault5 = num.GetValueOrDefault();
			properties.MaxHpResource = (int)valueOrDefault5;
			result = true;
		}
		useTime = s.Duration;
		if (useTime.HasValue)
		{
			double valueOrDefault6 = useTime.GetValueOrDefault();
			TemplateItemProperties val = properties;
			if (val.EffectsDamage == null)
			{
				Dictionary<DamageEffectType, EffectsDamageProperties> dictionary = (val.EffectsDamage = new Dictionary<DamageEffectType, EffectsDamageProperties>());
			}
			foreach (KeyValuePair<DamageEffectType, EffectsDamageProperties> item2 in properties.EffectsDamage)
			{
				if (item2.Value != null)
				{
					item2.Value.Duration = (int)valueOrDefault6;
				}
			}
			result = true;
		}
		int duration = (int)s.Duration.GetValueOrDefault();
		if (ApplyEffectFlag(item, s.StopLight, (DamageEffectType)1, duration))
		{
			result = true;
		}
		if (ApplyEffectFlag(item, s.StopHeavy, (DamageEffectType)0, duration))
		{
			result = true;
		}
		if (ApplyEffectFlag(item, s.FixFracture, (DamageEffectType)2, duration))
		{
			result = true;
		}
		if (ApplyEffectFlag(item, s.FixBlacked, (DamageEffectType)8, duration))
		{
			result = true;
		}
		if (ApplyEffectFlag(item, s.PainKiller, (DamageEffectType)7, duration))
		{
			result = true;
		}
		if (ApplyEffectFlag(item, s.RadFix, (DamageEffectType)6, duration))
		{
			result = true;
		}
		return result;
	}

	private static bool ApplyEffectFlag(TemplateItem item, bool? flag, DamageEffectType type, int duration)
	{
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected Obj, but got Unknown
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		if (!flag.HasValue)
		{
			return false;
		}
		TemplateItemProperties properties = item.Properties;
		TemplateItemProperties val = properties;
		if (val.EffectsDamage == null)
		{
			Dictionary<DamageEffectType, EffectsDamageProperties> dictionary = (val.EffectsDamage = new Dictionary<DamageEffectType, EffectsDamageProperties>());
		}
		if (flag == false)
		{
			properties.EffectsDamage.Remove(type);
			return true;
		}
		properties.EffectsDamage[type] = new EffectsDamageProperties
		{
			Delay = 0.0,
			Duration = duration,
			FadeOut = 0.0,
			Cost = 0.0,
			HealthPenaltyMin = 0.0,
			HealthPenaltyMax = 0.0
		};
		return true;
	}

	private void ApplyItemOverrides(Dictionary<MongoId, TemplateItem> items, Dictionary<MongoId, CategorySettings> table)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if (table.Count == 0)
		{
			return;
		}
		int num = 0;
		foreach (KeyValuePair<MongoId, CategorySettings> item in table)
		{
			if (items.TryGetValue(item.Key, out TemplateItem value) && value.Properties != null)
			{
				bool isInjector = value.Parent == InjectorParentId;
				if (ApplySettings(value, item.Value, isInjector))
				{
					num++;
				}
			}
		}
		logger.Info($"[KirisameMedTiming] Per-item overrides applied to {num} items", (Exception)null);
	}

	private void InstallMedKitDurabilitySync(MedTimingConfig cfg, Dictionary<MongoId, TemplateItem> items, Dictionary<MongoId, CategorySettings> table)
	{
		try
		{
			MedKitDurabilitySettings medKitDurability = cfg.MedKitDurability ?? new MedKitDurabilitySettings();
			HashSet<MongoId> hashSet = new HashSet<MongoId>();
			foreach (KeyValuePair<MongoId, CategorySettings> item in table)
			{
				CategorySettings value = item.Value;
				if (value != null && value.Enable && (value.HpResource.HasValue || value.Uses.HasValue) && items.TryGetValue(item.Key, out TemplateItem value2) && (value2?.Properties?.MaxHpResource ?? 0) > 0)
				{
					hashSet.Add(item.Key);
				}
			}
			MedKitUpdPatcher.Install(logger, templateTable, hashSet, medKitDurability);
			MedKitUpdPatcher.SweepProfiles(saveServer);
		}
		catch (Exception ex)
		{
			logger.Error("[KirisameMedTiming] InstallMedKitDurabilitySync failed: " + ex, (Exception)null);
		}
	}

	private void ApplyInjectorBuffs(Dictionary<MongoId, TemplateItem> items, Dictionary<MongoId, CategorySettings> table, GlobalTable globals)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		if (table.Count == 0)
		{
			return;
		}
		GlobalConfig configuration = globals.Configuration;
		object obj;
		if (configuration == null)
		{
			obj = null;
		}
		else
		{
			HealthGlobals health = configuration.Health;
			if (health == null)
			{
				obj = null;
			}
			else
			{
				HealthEffects effects = health.Effects;
				obj = ((effects != null) ? effects.Stimulator : null);
			}
		}
		StimulatorSettings val = (StimulatorSettings)obj;
		if (((val != null) ? val.Buffs : null) == null)
		{
			return;
		}
		int num = 0;
		foreach (KeyValuePair<MongoId, CategorySettings> item in table)
		{
			CategorySettings value = item.Value;
			if ((!value.BuffPositive.HasValue && !value.BuffNegative.HasValue) || !items.TryGetValue(item.Key, out TemplateItem value2) || value2.Properties == null || value2.Parent != InjectorParentId)
			{
				continue;
			}
			string stimulatorBuffs = value2.Properties.StimulatorBuffs;
			if (string.IsNullOrEmpty(stimulatorBuffs) || !val.Buffs.TryGetValue(stimulatorBuffs, out var value3) || value3 == null)
			{
				continue;
			}
			foreach (StimulatorBuff item2 in value3)
			{
				if (item2 == null || item2.Duration <= 0.0)
				{
					continue;
				}
				bool flag = PositiveBuffTypes.Contains(item2.BuffType);
				double? buffPositive;
				if (flag)
				{
					buffPositive = value.BuffPositive;
					if (buffPositive.HasValue)
					{
						double valueOrDefault = buffPositive.GetValueOrDefault();
						if (valueOrDefault > 0.0)
						{
							item2.Duration = Math.Round(item2.Duration * valueOrDefault, 2);
							num++;
							continue;
						}
					}
				}
				if (flag)
				{
					continue;
				}
				buffPositive = value.BuffNegative;
				if (buffPositive.HasValue)
				{
					double valueOrDefault2 = buffPositive.GetValueOrDefault();
					if (valueOrDefault2 > 0.0)
					{
						item2.Duration = Math.Round(item2.Duration * valueOrDefault2, 2);
						num++;
					}
				}
			}
		}
		if (num > 0)
		{
			logger.Info($"[KirisameMedTiming] Injector buff duration overrides: {num} entries", (Exception)null);
		}
	}

	private void ApplyInjectorBuffOverrides(Dictionary<MongoId, TemplateItem> items, GlobalTable globals)
	{
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		if (_injectorBuffOverrides.Count == 0)
		{
			return;
		}
		GlobalConfig configuration = globals.Configuration;
		object obj;
		if (configuration == null)
		{
			obj = null;
		}
		else
		{
			HealthGlobals health = configuration.Health;
			if (health == null)
			{
				obj = null;
			}
			else
			{
				HealthEffects effects = health.Effects;
				obj = ((effects != null) ? effects.Stimulator : null);
			}
		}
		StimulatorSettings val = (StimulatorSettings)obj;
		if (((val != null) ? val.Buffs : null) == null)
		{
			return;
		}
		int num = 0;
		foreach (KeyValuePair<string, List<BuffOverride>> injectorBuffOverride in _injectorBuffOverrides)
		{
			if (!items.TryGetValue(new MongoId(injectorBuffOverride.Key), out TemplateItem value) || value.Properties == null || value.Parent != InjectorParentId)
			{
				continue;
			}
			string stimulatorBuffs = value.Properties.StimulatorBuffs;
			if (string.IsNullOrEmpty(stimulatorBuffs) || !val.Buffs.TryGetValue(stimulatorBuffs, out var value2) || value2 == null)
			{
				continue;
			}
			IList list = value2;
			List<object> list2 = new List<object>();
			foreach (object item in list)
			{
				list2.Add(item);
			}
			List<object> list3 = new List<object>(list2);
			List<BuffOverride> value3 = injectorBuffOverride.Value;
			list.Clear();
			foreach (BuffOverride o in value3)
			{
				if (!o.Enabled)
				{
					num++;
					continue;
				}
				object obj2 = null;
				int num2 = list3.FindIndex((object x) => string.Equals((string)GetProp(x, "BuffType"), o.Type, StringComparison.OrdinalIgnoreCase));
				if (num2 >= 0)
				{
					obj2 = list3[num2];
					list3.RemoveAt(num2);
				}
				else
				{
					obj2 = CreateBuff(list2, value2, o.Type);
				}
				if (obj2 != null)
				{
					if (o.Duration > 0.0)
					{
						SetProp(obj2, "Duration", o.Duration);
					}
					if (o.HasValue)
					{
						SetProp(obj2, "Value", (float)o.Value);
					}
					if (o.HasDelay)
					{
						SetProp(obj2, "Delay", (float)o.Delay);
					}
					if (o.HasSkill)
					{
						SetProp(obj2, "SkillName", o.SkillName);
					}
					list.Add(obj2);
					num++;
				}
			}
		}
		if (num > 0)
		{
			logger.Info($"[KirisameMedTiming] Per-buff injector overrides: {num} entries", (Exception)null);
		}
	}

	private static object? GetProp(object? o, string name)
	{
		return o?.GetType().GetProperty(name)?.GetValue(o);
	}

	private static void SetProp(object o, string name, object? value)
	{
		if (value == null)
		{
			return;
		}
		PropertyInfo property = o.GetType().GetProperty(name);
		if ((object)property == null || !property.CanWrite)
		{
			return;
		}
		try
		{
			Type conversionType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
			property.SetValue(o, Convert.ChangeType(value, conversionType));
		}
		catch
		{
		}
	}

	private static object? CreateBuff(List<object> baseline, object src, string type)
	{
		Type type2 = ((baseline.Count > 0) ? baseline[0].GetType() : null);
		if ((object)type2 == null)
		{
			Type[] genericArguments = src.GetType().GetGenericArguments();
			if (genericArguments.Length != 0)
			{
				type2 = genericArguments[0];
			}
		}
		if ((object)type2 == null)
		{
			return null;
		}
		object obj = Activator.CreateInstance(type2);
		if (obj == null)
		{
			return null;
		}
		SetProp(obj, "BuffType", type);
		// ★ 修复：SPT 的 Buff.Chance 默认 0 = 永远不触发。
		//   原代码只设了 BuffType，所以任何"新增"的 buff 都是「几率 0%」且不生效。
		SetProp(obj, "Chance", 1.0);
		return obj;
	}

	private void DumpInjectorBuffs(Dictionary<MongoId, TemplateItem> items, GlobalTable globals, string modPath)
	{
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			GlobalConfig configuration = globals.Configuration;
			object obj;
			if (configuration == null)
			{
				obj = null;
			}
			else
			{
				HealthGlobals health = configuration.Health;
				if (health == null)
				{
					obj = null;
				}
				else
				{
					HealthEffects effects = health.Effects;
					obj = ((effects != null) ? effects.Stimulator : null);
				}
			}
			Dictionary<string, List<StimulatorBuff>> dictionary = ((obj != null) ? ((StimulatorSettings)obj).Buffs : null);
			if (dictionary == null)
			{
				return;
			}
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append('{');
			bool flag = true;
			int num = 0;
			foreach (TemplateItem value5 in items.Values)
			{
				if (value5.Parent != InjectorParentId || value5.Properties == null)
				{
					continue;
				}
				string stimulatorBuffs = value5.Properties.StimulatorBuffs;
				if (string.IsNullOrEmpty(stimulatorBuffs) || !dictionary.TryGetValue(stimulatorBuffs, out var value) || value == null)
				{
					continue;
				}
				if (!flag)
				{
					stringBuilder.Append(',');
				}
				flag = false;
				num++;
				stringBuilder.Append('"').Append(((object)value5.Id/*cast due to constrained. prefix*/).ToString()).Append("\":[");
				bool flag2 = true;
				foreach (StimulatorBuff item in value)
				{
					if (item != null)
					{
						if (!flag2)
						{
							stringBuilder.Append(',');
						}
						flag2 = false;
						bool flag3 = PositiveBuffTypes.Contains(item.BuffType);
						sortedSet.Add(item.BuffType);
						object prop = GetProp(item, "Value");
						string value2 = ((prop == null) ? "0" : Convert.ToDouble(prop).ToString(invariantCulture));
						string value3 = (GetProp(item, "SkillName") as string) ?? "";
						object prop2 = GetProp(item, "Delay");
						string value4 = ((prop2 == null) ? "0" : Convert.ToDouble(prop2).ToString(invariantCulture));
						stringBuilder.Append("{\"t\":\"").Append(item.BuffType).Append("\",\"d\":")
							.Append(item.Duration.ToString(invariantCulture))
							.Append(",\"v\":")
							.Append(value2)
							.Append(",\"dl\":")
							.Append(value4)
							.Append(",\"s\":\"")
							.Append(value3)
							.Append("\",\"pos\":")
							.Append(flag3 ? "1" : "0")
							.Append('}');
					}
				}
				stringBuilder.Append(']');
			}
			stringBuilder.Append('}');
			File.WriteAllText(Path.Combine(modPath, "injector_buffs.json"), stringBuilder.ToString());
			File.WriteAllLines(Path.Combine(modPath, "buff_types.tsv"), sortedSet);
			logger.Info($"[KirisameMedTiming] Exported injector list: {num} injectors -> injector_buffs.json ({sortedSet.Count} buff types)", (Exception)null);
		}
		catch (Exception ex)
		{
			logger.Warning("[KirisameMedTiming] Failed to export the injector list: " + ex.Message, (Exception)null);
		}
	}

	private Dictionary<MongoId, CategorySettings> LoadClientOverrides(string modPath, MedTimingConfig config)
	{
		//IL_023d: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<MongoId, CategorySettings> dictionary = new Dictionary<MongoId, CategorySettings>();
		string path = Path.Combine(modPath, "client_overrides.json");
		if (!File.Exists(path))
		{
			return dictionary;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.TryGetProperty("medUseTime", out var value) && value.ValueKind == JsonValueKind.Object)
			{
				if (TryNum(value, "multiplier", out var v))
				{
					config.MedUseTime.Multiplier = v;
				}
				if (value.TryGetProperty("surgicalKitsOnly", out var value2) && (value2.ValueKind == JsonValueKind.True || value2.ValueKind == JsonValueKind.False))
				{
					config.MedUseTime.SurgicalKitsOnly = value2.GetBoolean();
				}
				if (value.TryGetProperty("surgicalKitMultiplier", out var value3))
				{
					config.MedUseTime.SurgicalKitMultiplier = ((value3.ValueKind == JsonValueKind.Number) ? new double?(value3.GetDouble()) : ((double?)null));
				}
			}
			if (rootElement.TryGetProperty("surgery", out var value4) && value4.ValueKind == JsonValueKind.Object)
			{
				if (value4.TryGetProperty("enabled", out var value5) && (value5.ValueKind == JsonValueKind.True || value5.ValueKind == JsonValueKind.False))
				{
					config.Surgery.Enabled = value5.GetBoolean();
				}
				if (TryNum(value4, "keepMaxHealthPercent", out var v2))
				{
					config.Surgery.KeepMaxHealthPercent = v2;
				}
			}
			if (rootElement.TryGetProperty("drugBuffs", out var value6) && value6.ValueKind == JsonValueKind.Object)
			{
				if (value6.TryGetProperty("enabled", out var value7) && (value7.ValueKind == JsonValueKind.True || value7.ValueKind == JsonValueKind.False))
				{
					config.DrugBuffs.Enabled = value7.GetBoolean();
				}
				if (TryNum(value6, "multiplier", out var v3))
				{
					config.DrugBuffs.Multiplier = v3;
				}
			}
			if (rootElement.TryGetProperty("categoryOverrides", out var value8) && value8.ValueKind == JsonValueKind.Object)
			{
				ApplyCategoryJson(config.Categories, value8);
			}
			if (rootElement.TryGetProperty("itemOverrides", out var value9) && value9.ValueKind == JsonValueKind.Object)
			{
				foreach (JsonProperty item in value9.EnumerateObject())
				{
					if (item.Value.ValueKind == JsonValueKind.Object)
					{
						dictionary[new MongoId(item.Name)] = ParseSettings(item.Value);
					}
				}
			}
			if (rootElement.TryGetProperty("injectorBuffs", out var value10) && value10.ValueKind == JsonValueKind.Object)
			{
				foreach (JsonProperty item2 in value10.EnumerateObject())
				{
					if (item2.Value.ValueKind != JsonValueKind.Array)
					{
						continue;
					}
					List<BuffOverride> list = new List<BuffOverride>();
					foreach (JsonElement item3 in item2.Value.EnumerateArray())
					{
						if (item3.ValueKind == JsonValueKind.Object)
						{
							BuffOverride buffOverride = new BuffOverride();
							if (item3.TryGetProperty("t", out var value11) && value11.ValueKind == JsonValueKind.String)
							{
								buffOverride.Type = value11.GetString() ?? "";
							}
							if (item3.TryGetProperty("d", out var value12) && value12.ValueKind == JsonValueKind.Number)
							{
								buffOverride.Duration = value12.GetDouble();
							}
							if (item3.TryGetProperty("v", out var value13) && value13.ValueKind == JsonValueKind.Number)
							{
								buffOverride.Value = value13.GetDouble();
								buffOverride.HasValue = true;
							}
							if (item3.TryGetProperty("s", out var value14) && value14.ValueKind == JsonValueKind.String)
							{
								buffOverride.SkillName = value14.GetString() ?? "";
								buffOverride.HasSkill = true;
							}
							if (item3.TryGetProperty("dl", out var value15) && value15.ValueKind == JsonValueKind.Number)
							{
								buffOverride.Delay = value15.GetDouble();
								buffOverride.HasDelay = true;
							}
							// ★ 修复：p 与 pos 是两个不同字段，原代码用 || 回退到 "pos"，
							//   导致客户端序列化出的 "pos":0（buff 位置标记）被误当成"未启用"，
							//   整条 buff 被跳过 —— 表现就是「几率 0% 且效果不生效」。
							//   p   = 启用开关（缺省 true）
							//   pos = 位置/正向标记（与启用无关）
							if (item3.TryGetProperty("p", out var value16))
							{
								buffOverride.Enabled = value16.ValueKind switch
								{
									JsonValueKind.True => true, 
									JsonValueKind.False => false, 
									JsonValueKind.Number => value16.GetDouble() != 0.0, 
									_ => true, 
								};
							}
							if (item3.TryGetProperty("pos", out var value16b) && value16b.ValueKind == JsonValueKind.Number)
							{
								buffOverride.Pos = value16b.GetDouble() != 0.0;
							}
							list.Add(buffOverride);
						}
					}
					_injectorBuffOverrides[item2.Name] = list;
				}
			}
			logger.Info($"[KirisameMedTiming] Read client_overrides.json from the client ({dictionary.Count} per-item entries)", (Exception)null);
		}
		catch (Exception ex)
		{
			logger.Warning("[KirisameMedTiming] Failed to parse client_overrides.json - falling back to config.json: " + ex.Message, (Exception)null);
		}
		return dictionary;
	}

	private static bool TryNum(JsonElement el, string name, out double v)
	{
		v = 0.0;
		if (el.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number)
		{
			v = value.GetDouble();
			return true;
		}
		return false;
	}

	private static CategorySettings ParseSettings(JsonElement el)
	{
		CategorySettings categorySettings = new CategorySettings
		{
			Enable = true
		};
		if (el.TryGetProperty("enable", out var value) && (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False))
		{
			categorySettings.Enable = value.GetBoolean();
		}
		if (TryNum(el, "useTimeMultiplier", out var v))
		{
			categorySettings.UseTimeMultiplier = v;
		}
		if (TryNum(el, "useTime", out var v2))
		{
			categorySettings.UseTime = v2;
		}
		if (TryNum(el, "hpResource", out var v3))
		{
			categorySettings.HpResource = v3;
		}
		if (TryNum(el, "hpResourceRate", out var v4))
		{
			categorySettings.HpResourceRate = v4;
		}
		if (TryNum(el, "duration", out var v5))
		{
			categorySettings.Duration = v5;
		}
		if (TryNum(el, "uses", out var v6))
		{
			categorySettings.Uses = v6;
		}
		if (TryNum(el, "buffPositive", out var v7))
		{
			categorySettings.BuffPositive = v7;
		}
		if (TryNum(el, "buffNegative", out var v8))
		{
			categorySettings.BuffNegative = v8;
		}
		categorySettings.StopLight = TryBool(el, "stopLight");
		categorySettings.StopHeavy = TryBool(el, "stopHeavy");
		categorySettings.FixFracture = TryBool(el, "fixFracture");
		categorySettings.FixBlacked = TryBool(el, "fixBlacked");
		categorySettings.PainKiller = TryBool(el, "painKiller");
		categorySettings.RadFix = TryBool(el, "radFix");
		return categorySettings;
	}

	private static bool? TryBool(JsonElement el, string name)
	{
		if (!el.TryGetProperty(name, out var value))
		{
			return null;
		}
		return value.ValueKind switch
		{
			JsonValueKind.True => (bool?)true, 
			JsonValueKind.False => false, 
			_ => null, 
		};
	}

	private static void ApplyCategoryJson(CategoryConfig cfg, JsonElement cats)
	{
		if (cats.TryGetProperty("allMedical", out var value) && value.ValueKind == JsonValueKind.Object)
		{
			cfg.AllMedical = ParseSettings(value);
		}
		if (cats.TryGetProperty("injectors", out var value2) && value2.ValueKind == JsonValueKind.Object)
		{
			cfg.Injectors = ParseSettings(value2);
		}
		if (cats.TryGetProperty("pills", out var value3) && value3.ValueKind == JsonValueKind.Object)
		{
			cfg.Pills = ParseSettings(value3);
		}
		if (cats.TryGetProperty("medkits", out var value4) && value4.ValueKind == JsonValueKind.Object)
		{
			cfg.Medkits = ParseSettings(value4);
		}
	}

	private void ApplySurgeryNoPenalty(Dictionary<MongoId, TemplateItem> items, SurgerySettings cfg)
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Expected Obj, but got Unknown
		int num = 0;
		foreach (TemplateItem value2 in items.Values)
		{
			if (!CanRestoreDestroyedPart(value2))
			{
				continue;
			}
			TemplateItemProperties properties = value2.Properties;
			Dictionary<DamageEffectType, EffectsDamageProperties> dictionary = ((properties != null) ? properties.EffectsDamage : null);
			if (dictionary != null)
			{
				if (!dictionary.TryGetValue((DamageEffectType)8, out var value) || value == null)
				{
					value = (dictionary[(DamageEffectType)8] = new EffectsDamageProperties { Delay = 0, Duration = 0 });
				}
				value.HealthPenaltyMin = cfg.KeepMaxHealthPercent;
				value.HealthPenaltyMax = cfg.KeepMaxHealthPercent;
				num++;
				logger.Info($"[KirisameMedTiming] {value2.Name}: surgery keep-ratio set to {cfg.KeepMaxHealthPercent}%", (Exception)null);
			}
		}
		logger.Info($"[KirisameMedTiming] Surgery no-penalty applied to {num} surgical kits", (Exception)null);
	}

	private static bool CanRestoreDestroyedPart(TemplateItem item)
	{
		TemplateItemProperties properties = item.Properties;
		return ((properties != null) ? properties.EffectsDamage : null)?.ContainsKey((DamageEffectType)8) ?? false;
	}

	private void ApplyMedUseTime(Dictionary<MongoId, TemplateItem> items, MedUseTimeSettings cfg)
	{
		int num = 0;
		foreach (TemplateItem value2 in items.Values)
		{
			TemplateItemProperties properties = value2.Properties;
			double? num2 = ((properties != null) ? properties.MedUseTime : ((double?)null));
			if (!num2.HasValue)
			{
				continue;
			}
			double valueOrDefault = num2.GetValueOrDefault();
			if (valueOrDefault <= 0.0 || (cfg.SurgicalKitsOnly && !CanRestoreDestroyedPart(value2)))
			{
				continue;
			}
			double num3 = cfg.Multiplier;
			num2 = cfg.SurgicalKitMultiplier;
			if (num2.HasValue)
			{
				double valueOrDefault2 = num2.GetValueOrDefault();
				if (CanRestoreDestroyedPart(value2))
				{
					num3 = valueOrDefault2;
				}
			}
			double value = Math.Max(cfg.MinSeconds, Math.Round(valueOrDefault * num3, 2));
			properties.MedUseTime = value;
			num++;
		}
		logger.Info($"[KirisameMedTiming] MedUseTime scaled on {num} items (x{cfg.Multiplier}, floor {cfg.MinSeconds}s)", (Exception)null);
	}

	private void ApplyDrugBuffDurations(DrugBuffSettings cfg)
	{
		double multiplier = cfg.Multiplier;
		if (multiplier <= 0.0 || Math.Abs(multiplier - 1.0) < 0.001)
		{
			logger.Info($"[KirisameMedTiming] DrugBuffs multiplier is {multiplier}, nothing to do", (Exception)null);
			return;
		}
		Dictionary<MongoId, TemplateItem> items = templateTable.Items;
		int num = 0;
		foreach (TemplateItem value2 in items.Values)
		{
			TemplateItemProperties properties = value2.Properties;
			Dictionary<DamageEffectType, EffectsDamageProperties> dictionary = ((properties != null) ? properties.EffectsDamage : null);
			if (dictionary == null)
			{
				continue;
			}
			foreach (KeyValuePair<DamageEffectType, EffectsDamageProperties> item in dictionary)
			{
				EffectsDamageProperties value = item.Value;
				double? num2 = ((value != null) ? value.Duration : ((double?)null));
				if (num2.HasValue)
				{
					double valueOrDefault = num2.GetValueOrDefault();
					if (valueOrDefault > 0.0)
					{
						value.Duration = Math.Round(valueOrDefault * multiplier, 2);
						num++;
					}
				}
			}
		}
		logger.Info($"[KirisameMedTiming] Drug effect durations scaled: {num} entries (x{multiplier})", (Exception)null);
		GlobalConfig configuration = globalTable.Configuration;
		object obj;
		if (configuration == null)
		{
			obj = null;
		}
		else
		{
			HealthGlobals health = configuration.Health;
			if (health == null)
			{
				obj = null;
			}
			else
			{
				HealthEffects effects = health.Effects;
				obj = ((effects != null) ? effects.Stimulator : null);
			}
		}
		StimulatorSettings val = (StimulatorSettings)obj;
		if (((val != null) ? val.Buffs : null) == null)
		{
			logger.Warning("[KirisameMedTiming] Stimulator buffs not found in globals, skipping", (Exception)null);
			return;
		}
		int num3 = 0;
		foreach (List<StimulatorBuff> value3 in val.Buffs.Values)
		{
			if (value3 == null)
			{
				continue;
			}
			foreach (StimulatorBuff item2 in value3)
			{
				if (item2 != null && !(item2.Duration <= 0.0) && PositiveBuffTypes.Contains(item2.BuffType))
				{
					item2.Duration = Math.Round(item2.Duration * multiplier, 2);
					num3++;
				}
			}
		}
		logger.Info($"[KirisameMedTiming] Stimulator positive-buff durations scaled: {num3} entries (x{multiplier})", (Exception)null);
	}

	private static string Flag(Dictionary<DamageEffectType, EffectsDamageProperties>? fx, DamageEffectType t)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		if (fx == null || !fx.ContainsKey(t))
		{
			return "0";
		}
		return "1";
	}

	private static bool IsSurgicalKit(MongoId id)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		MongoId[] surgicalKitIds = SurgicalKitIds;
		for (int i = 0; i < surgicalKitIds.Length; i++)
		{
			MongoId val = surgicalKitIds[i];
			if (val.Equals(id))
			{
				return true;
			}
		}
		return false;
	}

	static MedTimingServer()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
	}
}
