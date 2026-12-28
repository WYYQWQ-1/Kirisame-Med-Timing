using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace KirisameMedTiming.Client.Patches;

internal class HealingMovementPatch : ModulePatch
{
	private static readonly EDamageEffectType[] SurgeryEffect = new EDamageEffectType[1] { (EDamageEffectType)8 };

	private static readonly EDamageEffectType[] FractureEffect = new EDamageEffectType[1] { (EDamageEffectType)2 };

	private static PropertyInfo? _handsCtrlProp;

	private static readonly Dictionary<Type, FieldInfo?> ItemFieldCache = new Dictionary<Type, FieldInfo>();

	protected override MethodBase GetTargetMethod()
	{
		return AccessTools.Method(typeof(MovementContext), "SetPhysicalCondition", (Type[])null, (Type[])null) ?? throw new MissingMethodException("[KirisameMedTiming] MovementContext.SetPhysicalCondition not found — game version mismatch?");
	}

	[PatchPrefix]
	private static bool Prefix(MovementContext __instance, EPhysicalCondition c, bool val, ref bool __result)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Invalid comparison between Unknown and I4
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Invalid comparison between Unknown and I4
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Invalid comparison between Unknown and I4
		if ((int)c != 128 && (int)c != 256)
		{
			return true;
		}
		// SPT 5.0 / IL2CPP: MovementContext._player 是 interop 属性，Harmony 的 ____player 注入会失效。
		Player player = __instance?._player;
		if (!ModEnvironment.IsLocalLivingPlayer(player))
		{
			return true;
		}
		if (!val)
		{
			return true;
		}
		bool flag = IsSurgeryOrSplint(player);
		if ((int)c == 256)
		{
			if (Plugin.WalkWhileUsingSurgery.Value)
			{
				__result = false;
				return false;
			}
			return true;
		}
		if (flag ? Plugin.SprintWhileUsingSurgery.Value : Plugin.SprintWhileUsingMeds.Value)
		{
			__result = false;
			return false;
		}
		return true;
	}

	private static bool IsSurgeryOrSplint(Player player)
	{
		try
		{
			Meds heldMeds = GetHeldMeds(player);
			if (heldMeds == null)
			{
				return false;
			}
			HealthEffectsComponent healthEffectsComponent = heldMeds.HealthEffectsComponent;
			if (healthEffectsComponent == null)
			{
				return false;
			}
			if (healthEffectsComponent.AffectsAny(SurgeryEffect))
			{
				return true;
			}
			if (!healthEffectsComponent.AffectsAny(FractureEffect))
			{
				return false;
			}
			MedKitComponent medKitComponent = heldMeds.MedKitComponent;
			return medKitComponent == null || medKitComponent.MaxHpResource <= 0;
		}
		catch
		{
			return false;
		}
	}

	private static Meds? GetHeldMeds(Player player)
	{
		try
		{
			if ((object)_handsCtrlProp == null)
			{
				_handsCtrlProp = AccessTools.Property(typeof(Player), "HandsController");
			}
			object obj = _handsCtrlProp?.GetValue(player);
			if (obj == null)
			{
				return null;
			}
			Type type = obj.GetType();
			if (!ItemFieldCache.TryGetValue(type, out FieldInfo value))
			{
				value = AccessTools.Field(type, "_item");
				ItemFieldCache[type] = value;
			}
			object? obj2 = ((value != null) ? value.GetValue(obj) : null);
			object? obj3 = ((obj2 is Item) ? obj2 : null);
			if (obj3 == null)
			{
				object? obj4 = AccessTools.Property(type, "Item")?.GetValue(obj);
				obj3 = ((obj4 is Item) ? obj4 : null);
			}
			return (Meds?)((obj3 is Meds) ? obj3 : null);
		}
		catch
		{
			return null;
		}
	}
}
