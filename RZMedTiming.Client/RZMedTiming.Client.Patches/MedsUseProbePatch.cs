using System;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace KirisameMedTiming.Client.Patches;

internal class MedsUseProbePatch : ModulePatch
{
	private static readonly EDamageEffectType[] DestroyedFx = new EDamageEffectType[1] { (EDamageEffectType)8 };

	protected override MethodBase GetTargetMethod()
	{
		Type type = AccessTools.TypeByName("EFT.Player+MedsController") ?? typeof(Player.MedsController);
		if (type == null)
		{
			throw new MissingMemberException("[KirisameMedTiming] MedsController not found");
		}
		// SPT 5.0 / IL2CPP: Spawn(float animationSpeed, Il2CppSystem.Action callback)
		return AccessTools.Method(type, "Spawn", new Type[2]
		{
			typeof(float),
			typeof(Il2CppSystem.Action)
		}, null) ?? throw new MissingMethodException("[KirisameMedTiming] MedsController.Spawn(float, Il2CppSystem.Action) not found");
	}

	internal static Player GetPlayer(object controller)
	{
		try
		{
			if (controller is Player.MedsController meds)
			{
				return meds._player;
			}
			if (controller is Player.ItemHandsController hands)
			{
				return hands._player;
			}
			PropertyInfo prop = controller?.GetType().GetProperty("_player", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			return prop?.GetValue(controller) as Player;
		}
		catch
		{
			return null;
		}
	}

	internal static Item GetItem(object controller)
	{
		try
		{
			Item item = null;
			if (controller is Player.MedsController meds)
			{
				item = meds._item;
			}
			else if (controller is Player.ItemHandsController hands)
			{
				item = hands._item;
			}
			if (item == null)
			{
				PropertyInfo prop = controller?.GetType().GetProperty("_item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				item = prop?.GetValue(controller) as Item;
			}
			return item;
		}
		catch
		{
			return null;
		}
	}

	[PatchPrefix]
	private static void Prefix(Player.MedsController __instance)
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
			if (player != null)
			{
				if (player.IsYourPlayer)
				{
					// bot / Fika 远端玩家的 MedsController.Spawn 也会走这个前缀，只记本地玩家。
					Plugin.CapturedSurgeryBonus = Plugin.ReadSurgeryBonus(player);
				}
				if (Plugin.DebugLog.Value)
				{
					Plugin.Log.LogInfo((object)((Plugin.CapturedSurgeryBonus >= 0f) ? $"[KirisameMedTiming] Surgery speed bonus read = {Plugin.CapturedSurgeryBonus:P1} (source: SkillManager.SurgerySpeed.Value)" : $"[KirisameMedTiming] Failed to read the Surgery speed bonus - using fallback {Plugin.SurgerySpeedBonusFallback.Value:P1}"));
				}
			}
			double num = -1.0;
			Meds val = item as Meds;
			if (val != null && val.HealthEffectsComponent != null)
			{
				num = val.HealthEffectsComponent.UseTime;
				flag = val.HealthEffectsComponent.AffectsAny(DestroyedFx);
			}
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogInfo((object)("[KirisameMedTiming] Medical item use started: id=" + ((item != null) ? item.StringTemplateId : null) + " " + string.Format("name={0} isMeds={1} isStimulator={2} ", ((item != null) ? item.Name : null) ?? "?", item is Meds, item is Stimulator) + $"isSurgicalKit={flag} UseTime={num:F2}s"));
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
