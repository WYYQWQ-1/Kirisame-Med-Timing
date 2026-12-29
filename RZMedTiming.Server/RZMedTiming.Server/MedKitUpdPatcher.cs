using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Generators.Loot;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Helpers.Bot;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Inventory;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;

namespace KirisameMedTiming.Server;

/// <summary>
/// SPT 5.0 的服务端里，只有跳蚤随机化 / BOT 装备 / 撤离回血等少数路径会写 item.upd.MedKit。
/// 商人购买（直接克隆商人报价里的 item）、容器与地面战利品、空投、任务奖励等路径都不写 MedKit 段，
/// 物品改过 MaxHpResource 后，这些来源的医疗包在客户端上显示的耐久就和新上限对不上。
/// 这里用 Harmony 在这些路径上补 item.Upd.MedKit.HpResource = 模板当前 MaxHpResource；
/// 对用户通过 itemOverrides 改过耐久的物品，还把 BOT / 跳蚤 / 交易商的随机耐久统一拉满。
/// </summary>
public static class MedKitUpdPatcher
{
	private const string HarmonyId = "com.kirisame.medtiming.medkitupd";

	private static ISptLogger<MedTimingServer>? _logger;

	private static TemplateTable? _templateTable;

	private static MedKitDurabilitySettings _settings = new MedKitDurabilitySettings();

	private static HashSet<MongoId> _overridden = new HashSet<MongoId>();

	private static bool _installed;

	public static void Install(ISptLogger<MedTimingServer> logger, TemplateTable templateTable, IEnumerable<MongoId> overriddenTemplates, MedKitDurabilitySettings settings)
	{
		_logger = logger;
		_templateTable = templateTable;
		_settings = settings ?? new MedKitDurabilitySettings();
		_overridden = new HashSet<MongoId>(overriddenTemplates ?? Enumerable.Empty<MongoId>());
		if (!_settings.Enabled)
		{
			logger.Info("[KirisameMedTiming] MedKit durability sync disabled by config, skipping", (Exception)null);
			return;
		}
		if (_installed)
		{
			logger.Info("[KirisameMedTiming] MedKit durability sync already installed", (Exception)null);
			return;
		}
		try
		{
			Harmony harmony = new Harmony(HarmonyId);
			List<string> failed = new List<string>();
			int num = 0;
			num += Patch(harmony, failed, "InventoryHelper.AddItemToStash", typeof(InventoryHelper), "AddItemToStash", "AddItemToStashPrefix", null);
			num += Patch(harmony, failed, "LocationLootGenerator.CreateDynamicLootItem", typeof(LocationLootGenerator), "CreateDynamicLootItem", null, "LootContainerPostfix");
			num += Patch(harmony, failed, "LocationLootGenerator.CreateStaticLootItem", typeof(LocationLootGenerator), "CreateStaticLootItem", null, "LootContainerPostfix");
			num += Patch(harmony, failed, "LootGenerator.CreateItemPoolItem", typeof(LootGenerator), "CreateItemPoolItem", null, "ItemListPostfix");
			num += Patch(harmony, failed, "LootGenerator.CreateRewardItem", typeof(LootGenerator), "CreateRewardItem", null, "ItemListPostfix");
			num += Patch(harmony, failed, "RewardHelper.ProcessReward", typeof(RewardHelper), "ProcessReward", null, "ItemListPostfix");
			num += Patch(harmony, failed, "BotGeneratorHelper.GenerateExtraPropertiesForItem", typeof(BotGeneratorHelper), "GenerateExtraPropertiesForItem", null, "BotExtraPropsPostfix");
			num += Patch(harmony, failed, "RagfairOfferGenerator.RandomiseItemCondition", typeof(RagfairOfferGenerator), "RandomiseItemCondition", null, "RagfairConditionPostfix");
			num += Patch(harmony, failed, "FenceService.RandomiseItemUpdProperties", typeof(FenceService), "RandomiseItemUpdProperties", null, "FenceUpdPostfix");
			_installed = failed.Count == 0;
			logger.Info($"[KirisameMedTiming] MedKit durability sync installed: {num} patches, {failed.Count} failed, {_overridden.Count} overridden templates", (Exception)null);
			if (failed.Count > 0)
			{
				logger.Warning("[KirisameMedTiming] MedKit durability sync failed targets: " + string.Join("; ", failed), (Exception)null);
			}
		}
		catch (Exception ex)
		{
			logger.Error("[KirisameMedTiming] MedKit durability sync install failed: " + ex, (Exception)null);
		}
	}

	private static int Patch(Harmony harmony, List<string> failed, string label, Type type, string methodName, string? prefixName, string? postfixName)
	{
		try
		{
			MethodInfo original = AccessTools.Method(type, methodName, null, null);
			if (original == null)
			{
				failed.Add(label + " (method not found)");
				return 0;
			}
			HarmonyMethod prefix = null;
			HarmonyMethod postfix = null;
			if (prefixName != null)
			{
				MethodInfo methodInfo = typeof(MedKitUpdPatcher).GetMethod(prefixName, BindingFlags.Static | BindingFlags.NonPublic);
				if (methodInfo == null)
				{
					failed.Add(label + " (prefix missing)");
					return 0;
				}
				prefix = new HarmonyMethod(methodInfo);
			}
			if (postfixName != null)
			{
				MethodInfo methodInfo2 = typeof(MedKitUpdPatcher).GetMethod(postfixName, BindingFlags.Static | BindingFlags.NonPublic);
				if (methodInfo2 == null)
				{
					failed.Add(label + " (postfix missing)");
					return 0;
				}
				postfix = new HarmonyMethod(methodInfo2);
			}
			harmony.Patch(original, prefix, postfix, null, null, null);
			return 1;
		}
		catch (Exception ex)
		{
			failed.Add(label + " (" + ex.Message + ")");
			return 0;
		}
	}

	private static int MaxHp(TemplateItem? template)
	{
		int? maxHpResource = template?.Properties?.MaxHpResource;
		if (!maxHpResource.HasValue)
		{
			return 0;
		}
		return maxHpResource.GetValueOrDefault();
	}

	private static bool IsOverridden(MongoId tpl)
	{
		return _overridden.Contains(tpl);
	}

	/// <summary>
	/// 给缺 MedKit 段的医疗包补上满耐久；force=true 时不管原来是多少都拉满。
	/// </summary>
	private static bool TryFill(Item? item, bool force)
	{
		if (item == null || _templateTable == null)
		{
			return false;
		}
		TemplateItem value;
		if (!_templateTable.Items.TryGetValue(item.Template, out value))
		{
			return false;
		}
		int num = MaxHp(value);
		if (num <= 0)
		{
			return false;
		}
		UpdMedKit medKit = item.Upd?.MedKit;
		double? hpResource = medKit?.HpResource;
		if (!force && hpResource.HasValue && hpResource.GetValueOrDefault() > 0.0)
		{
			return false;
		}
		if (hpResource.HasValue && hpResource.GetValueOrDefault() == (double)num)
		{
			return false;
		}
		if (item.Upd == null)
		{
			item.Upd = new Upd();
		}
		if (!item.Upd.StackObjectsCount.HasValue)
		{
			item.Upd.StackObjectsCount = 1.0;
		}
		if (item.Upd.MedKit == null)
		{
			item.Upd.MedKit = new UpdMedKit();
		}
		item.Upd.MedKit.HpResource = num;
		_ = _settings;
		return true;
	}

	private static int EnsureFull(IEnumerable<Item>? items)
	{
		if (items == null)
		{
			return 0;
		}
		int num = 0;
		foreach (Item item in items)
		{
			try
			{
				if (TryFill(item, false))
				{
					num++;
				}
			}
			catch
			{
			}
		}
		return num;
	}

	// ---- 1) 入库：商人购买 / 藏身处 / 支付等 ----
	private static void AddItemToStashPrefix(AddItemDirectRequest? request)
	{
		try
		{
			if (request != null)
			{
				EnsureFull(request.ItemWithModsToAdd);
			}
		}
		catch (Exception ex)
		{
			_logger?.Warning("[KirisameMedTiming] AddItemToStash prefix failed: " + ex.Message, (Exception)null);
		}
	}

	// ---- 2) 地图战利品（容器 / 地面 / 强制点）----
	private static void LootContainerPostfix(ContainerItem? __result)
	{
		try
		{
			if (__result != null)
			{
				EnsureFull(__result.Items);
			}
		}
		catch (Exception ex)
		{
			_logger?.Warning("[KirisameMedTiming] loot container postfix failed: " + ex.Message, (Exception)null);
		}
	}

	// ---- 3) 空投箱 / 奖励容器 / 任务奖励 ----
	private static void ItemListPostfix(List<Item>? __result)
	{
		try
		{
			if (__result != null)
			{
				EnsureFull(__result);
			}
		}
		catch (Exception ex)
		{
			_logger?.Warning("[KirisameMedTiming] item list postfix failed: " + ex.Message, (Exception)null);
		}
	}

	// ---- 4) BOT 装备：改过耐久的物品直接满耐久 ----
	private static void BotExtraPropsPostfix(Upd? __result, TemplateItem? itemTemplate)
	{
		try
		{
			if (__result?.MedKit == null || itemTemplate == null)
			{
				return;
			}
			if (!_settings.ForceFullForOverridden || !IsOverridden(itemTemplate.Id))
			{
				return;
			}
			int num = MaxHp(itemTemplate);
			if (num > 0)
			{
				__result.MedKit.HpResource = num;
			}
		}
		catch (Exception ex)
		{
			_logger?.Warning("[KirisameMedTiming] bot extra props postfix failed: " + ex.Message, (Exception)null);
		}
	}

	// ---- 5) 跳蚤报价：改过耐久的物品拉满 ----
	private static void RagfairConditionPostfix(IEnumerable<Item>? itemWithMods, TemplateItem? itemDetails)
	{
		try
		{
			if (itemDetails == null || !_settings.ForceFullForOverridden || !IsOverridden(itemDetails.Id))
			{
				return;
			}
			Item? item = itemWithMods?.FirstOrDefault();
			if (item?.Upd?.MedKit != null)
			{
				int num = MaxHp(itemDetails);
				if (num > 0)
				{
					item.Upd.MedKit.HpResource = num;
				}
			}
		}
		catch (Exception ex)
		{
			_logger?.Warning("[KirisameMedTiming] ragfair condition postfix failed: " + ex.Message, (Exception)null);
		}
	}

	// ---- 6) Fence 报价随机耐久：改过耐久的物品拉满 ----
	private static void FenceUpdPostfix(TemplateItem? itemDetails, Item? itemToAdjust)
	{
		try
		{
			if (itemDetails == null || itemToAdjust?.Upd?.MedKit == null)
			{
				return;
			}
			if (!_settings.ForceFullForOverridden || !IsOverridden(itemDetails.Id))
			{
				return;
			}
			int num = MaxHp(itemDetails);
			if (num > 0)
			{
				itemToAdjust.Upd.MedKit.HpResource = num;
			}
		}
		catch (Exception ex)
		{
			_logger?.Warning("[KirisameMedTiming] fence upd postfix failed: " + ex.Message, (Exception)null);
		}
	}

	/// <summary>
	/// 启动时把存档里已有的、改过耐久但没带 MedKit 段的医疗包补满（只动 itemOverrides 里有 hpResource 的物品）。
	/// </summary>
	public static void SweepProfiles(SaveServer saveServer)
	{
		if (!_settings.Enabled || !_settings.FixExistingProfileItems)
		{
			return;
		}
		try
		{
			Dictionary<MongoId, SptProfile> profiles = saveServer.GetProfiles();
			if (profiles == null || profiles.Count == 0)
			{
				_logger?.Warning("[KirisameMedTiming] No profiles loaded yet at OnLoad; existing-item sweep skipped", (Exception)null);
				return;
			}
			int num = 0;
			int num2 = 0;
			foreach (KeyValuePair<MongoId, SptProfile> profile in profiles)
			{
				SptProfile value = profile.Value;
				if (value == null)
				{
					continue;
				}
				SweepInventory(value.CharacterData?.PmcData?.Inventory?.Items, ref num, ref num2);
				SweepInventory(value.CharacterData?.ScavData?.Inventory?.Items, ref num, ref num2);
			}
			_logger?.Info($"[KirisameMedTiming] Existing-item MedKit sweep: {num} items filled across {profiles.Count} profiles ({num2} scanned)", (Exception)null);
		}
		catch (Exception ex)
		{
			_logger?.Error("[KirisameMedTiming] Existing-item MedKit sweep failed: " + ex, (Exception)null);
		}
	}

	private static void SweepInventory(List<Item>? items, ref int fixedCount, ref int scanned)
	{
		if (items == null)
		{
			return;
		}
		foreach (Item item in items)
		{
			scanned++;
			try
			{
				if (item != null && IsOverridden(item.Template) && TryFill(item, false))
				{
					fixedCount++;
				}
			}
			catch
			{
			}
		}
	}
}
