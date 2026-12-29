using System;
using System.Reflection;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace KirisameMedTiming.Client.Patches;

internal class MedsGoNextBodyPartPatch : ModulePatch
{
	private static readonly EDamageEffectType[] DestroyedFx = new EDamageEffectType[1] { (EDamageEffectType)8 };

	private static readonly EBodyPart[] Limbs = new EBodyPart[]
	{
		EBodyPart.Head, EBodyPart.Chest, EBodyPart.Stomach,
		EBodyPart.LeftArm, EBodyPart.RightArm, EBodyPart.LeftLeg, EBodyPart.RightLeg
	};

	protected override MethodBase GetTargetMethod()
	{
		return AccessTools.DeclaredMethod(typeof(Player.MedsController.MedsInHandsOperation), "GoNextBodyPart")
			?? throw new MissingMethodException("GoNextBodyPart not found");
	}

	[PatchPrefix]
	private static void Prefix(Player.MedsController.MedsInHandsOperation __instance)
	{
		try
		{
			Player.MedsController controller = __instance._controller;
			if (controller != null)
			{
				Player player = MedsUseProbePatch.GetPlayer(controller);
				if (player != null && player.IsYourPlayer)
				{
					MedAnimatorSpeed.InSurgery = true;
					MedsOpTeardown.CurrentOperation = __instance;
					Item item = MedsUseProbePatch.GetItem(controller);
					Meds meds = item as Meds;
					bool isSurgicalKit = meds != null && meds.HealthEffectsComponent != null && meds.HealthEffectsComponent.AffectsAny(DestroyedFx);
					bool isBlackedLimb = HasBlackedLimb(__instance, player);
					MedAnimatorSpeed.Apply(controller, item, isSurgicalKit, isBlackedLimb);
					// SPT 5.0: 批量手术在这里 arm（局内 GoNextBodyPart 专用）。旧版挂在泛型共享的
					// BaseHealthController<Effect>.TryGetBodyPartToApply 上，会把仓库/非局内治疗一并弄坏。
					BatchSurgeryPatch.TryArmFromGoNextBodyPart(player, item);
				}
			}
		}
		catch (Exception ex)
		{
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogWarning((object)("[KirisameMedTiming] GoNextBodyPart failed: " + ex.Message));
			}
		}
	}

	private static bool HasBlackedLimb(Player.MedsController.MedsInHandsOperation operation, Player player)
	{
		ActiveHealthController health = player?.ActiveHealthController;
		if (health == null)
		{
			return true;
		}
		try
		{
			var queue = operation._bodyPartQueue;
			if (queue != null && queue.Count > 0)
			{
				EBodyPart peek = queue.Peek();
				try
				{
					return health.IsBodyPartDestroyed(peek);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		foreach (EBodyPart limb in Limbs)
		{
			try
			{
				if (health.IsBodyPartDestroyed(limb))
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}
}
