using Object = UnityEngine.Object;
using Effect = EFT.HealthSystem.ActiveHealthController.Effect;
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace KirisameMedTiming.Client.Patches;

internal class MedsGoNextBodyPartPatch : ModulePatch
{
	private static readonly EDamageEffectType[] DestroyedFx = new EDamageEffectType[1] { (EDamageEffectType)8 };

	private static readonly EBodyPart[] Limbs;

	private static readonly FieldInfo? ControllerField;

	private static readonly FieldInfo? QueueField;

	protected override MethodBase GetTargetMethod()
	{
		return AccessTools.DeclaredMethod(AccessTools.TypeByName("EFT.Player+MedsController+MedsInHandsOperation") ?? throw new MissingMemberException("MedsInHandsOperation not found"), "GoNextBodyPart", (Type[])null, (Type[])null) ?? throw new MissingMethodException("GoNextBodyPart not found");
	}

	[PatchPrefix]
	private static void Prefix(object __instance)
	{
		try
		{
			MedAnimatorSpeed.InSurgery = true;
			MedsOpTeardown.CurrentOperation = __instance;
			object obj = ControllerField?.GetValue(__instance);
			if (obj != null)
			{
				Item item = MedsUseProbePatch.GetItem(obj);
				Meds val = (Meds)(object)((item is Meds) ? item : null);
				bool isSurgicalKit = val != null && val.HealthEffectsComponent != null && val.HealthEffectsComponent.AffectsAny(DestroyedFx);
				Player player = MedsUseProbePatch.GetPlayer(obj);
				bool isBlackedLimb = HasBlackedLimb(__instance, player);
				MedAnimatorSpeed.Apply(obj, item, isSurgicalKit, isBlackedLimb);
				if ((Object)(object)player != (Object)null && item != null)
				{
					/* auto-cancel handled by merged QuickMeds HealAutoCancel (per-item + mod compat) */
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

	private static bool HasBlackedLimb(object operation, Player? player)
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		ActiveHealthController val = ((player != null) ? player.ActiveHealthController : null);
		if (val == null)
		{
			return true;
		}
		try
		{
			object obj = QueueField?.GetValue(operation);
			if (obj?.GetType().GetMethod("Peek")?.Invoke(obj, null) is EBodyPart val2)
			{
				try
				{
					return ((BaseHealthController<Effect>)(object)val).IsBodyPartDestroyed(val2);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		EBodyPart[] limbs = Limbs;
		foreach (EBodyPart val3 in limbs)
		{
			try
			{
				if (((BaseHealthController<Effect>)(object)val).IsBodyPartDestroyed(val3))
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

	static MedsGoNextBodyPartPatch()
	{
		EBodyPart[] array = new EBodyPart[7];
		array = new EBodyPart[] { EBodyPart.Head, EBodyPart.Chest, EBodyPart.Stomach, EBodyPart.LeftArm, EBodyPart.RightArm, EBodyPart.LeftLeg, EBodyPart.RightLeg };
		Limbs = array;
		ControllerField = AccessTools.Field(AccessTools.TypeByName("EFT.Player+MedsController+MedsInHandsOperation"), "_controller");
		QueueField = AccessTools.Field(AccessTools.TypeByName("EFT.Player+MedsController+MedsInHandsOperation"), "_bodyPartQueue");
	}
}
