using Object = UnityEngine.Object;
using System;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace KirisameMedTiming.Client.Patches;

internal class MedsUseProbePatch : ModulePatch
{
	private static readonly EDamageEffectType[] DestroyedFx = new EDamageEffectType[1] { (EDamageEffectType)8 };

	private static FieldInfo? _playerField;

	private static FieldInfo? _itemField;

	protected override MethodBase GetTargetMethod()
	{
		Type type = AccessTools.TypeByName("EFT.Player+MedsController") ?? AccessTools.TypeByName("MedsController");
		if (type == null)
		{
			throw new MissingMemberException("[KirisameMedTiming] MedsController not found — game version mismatch?");
		}
		return AccessTools.Method(type, "Spawn", new Type[2]
		{
			typeof(float),
			typeof(Action)
		}, (Type[])null) ?? throw new MissingMethodException("[KirisameMedTiming] MedsController.Spawn not found — game version mismatch?");
	}

	internal static Player? GetPlayer(object controller)
	{
		if ((object)_playerField == null)
		{
			_playerField = AccessTools.Field(controller.GetType(), "_player");
		}
		object? obj = _playerField?.GetValue(controller);
		return (Player?)((obj is Player) ? obj : null);
	}

	internal static Item? GetItem(object controller)
	{
		if ((object)_itemField == null)
		{
			_itemField = AccessTools.Field(controller.GetType(), "_item");
		}
		object? obj = _itemField?.GetValue(controller);
		object? obj2 = ((obj is Item) ? obj : null);
		if (obj2 == null)
		{
			object? obj3 = AccessTools.Property(controller.GetType(), "Item")?.GetValue(controller);
			obj2 = ((obj3 is Item) ? obj3 : null);
		}
		return (Item?)obj2;
	}

	[PatchPrefix]
	private static void Prefix(object __instance)
	{
		bool flag = false;
		try
		{
			if (__instance == null)
			{
				return;
			}
			Item item = GetItem(__instance);
			Player player = GetPlayer(__instance);
			if ((Object)(object)player != (Object)null)
			{
				if (player.IsYourPlayer)
				{
					// ★修复(P0)：bot / Fika 远端玩家的 MedsController.Spawn 也会走这个前缀。
					//   以前无条件写全局静态 ⇒ 被 AI 的技能值(0%/0.8%/1.6%)覆盖，手术动画倍率从 1.4 掉到 1.0。
					Plugin.CapturedSurgeryBonus = Plugin.ReadSurgeryBonus(player);
				}
				Plugin.Log.LogInfo((object)((Plugin.CapturedSurgeryBonus >= 0f) ? $"[KirisameMedTiming] Surgery speed bonus read = {Plugin.CapturedSurgeryBonus:P1} (source: SkillManager.SurgerySpeed.Value)" : $"[KirisameMedTiming] Failed to read the Surgery speed bonus - using fallback {Plugin.SurgerySpeedBonusFallback.Value:P1}"));
				if (item != null)
				{
					/* auto-cancel handled by merged QuickMeds HealAutoCancel */
				}
			}
			double num = -1.0;
			Meds val = (Meds)(object)((item is Meds) ? item : null);
			if (val != null && val.HealthEffectsComponent != null)
			{
				num = val.HealthEffectsComponent.UseTime;
				flag = val.HealthEffectsComponent.AffectsAny(DestroyedFx);
			}
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogInfo((object)("[KirisameMedTiming] Medical item use started: id=" + (((item != null) ? item.StringTemplateId : null) ?? "?") + " " + string.Format("name={0} isMeds={1} isStimulator={2} ", ((item != null) ? item.Name : null) ?? "?", item is Meds, item is Stimulator) + $"isSurgicalKit={flag} UseTime={num:F2}s"));
			}
		}
		catch (Exception ex)
		{
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogWarning((object)("[KirisameMedTiming] probe failed: " + ex.Message));
			}
		}
		finally
		{
			Plugin.CurrentUseIsSurgicalKit = flag;
			MedAnimatorSpeed.InSurgery = true;
		}
	}
}
