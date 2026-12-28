using Effect = EFT.HealthSystem.ActiveHealthController.Effect;
using System;
using System.Collections.Generic;
using EFT;
using EFT.Ballistics;
using EFT.HealthSystem;
using EFT.InventoryLogic;

namespace KirisameMedTiming.Client.Patches;

internal static class HealAutoCancel
{
	private static ActiveHealthController? _subscribed;

	private static Item? _item;

	private static readonly EDamageEffectType[] FractureFx = new EDamageEffectType[1] { (EDamageEffectType)2 };

	public static void Watch(Player? player, Item? item)
	{
		if (player == null || item == null || !ModEnvironment.IsLocalLivingPlayer(player))
		{
			return;
		}
		ActiveHealthController activeHealthController = player.ActiveHealthController;
		if (activeHealthController == null)
		{
			return;
		}
		_item = item;
		if (_subscribed != activeHealthController)
		{
			Unwatch();
			((BaseHealthController<Effect>)(object)activeHealthController).HealthChangedEvent += OnHealthChanged;
			_subscribed = activeHealthController;
			if (Plugin.AutoCancelHealWhenFull.Value && Plugin.DebugLog.Value)
			{
				Plugin.Log.LogInfo((object)("[KirisameMedTiming] Auto-cancel: watching heal (item=" + ((item != null) ? item.Name : null) + ")"));
			}
		}
	}

	public static void Unwatch()
	{
		if (_subscribed != null)
		{
			((BaseHealthController<Effect>)(object)_subscribed).HealthChangedEvent -= OnHealthChanged;
			_subscribed = null;
			_item = null;
		}
	}

	private static void OnHealthChanged(EBodyPart bodyPart, float amount, DamageInfo damageInfo)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Invalid comparison between Unknown and I4
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!Plugin.AutoCancelHealWhenFull.Value || (int)damageInfo.DamageType != 256)
			{
				return;
			}
			ActiveHealthController subscribed = _subscribed;
			if (subscribed != null && (!((BaseHealthController<Effect>)(object)subscribed).IsBodyPartBroken(bodyPart) || !ItemCanFixFracture()) && ShouldStop(subscribed, bodyPart))
			{
				subscribed.RemoveMedEffect();
				if (Plugin.DebugLog.Value)
				{
					Plugin.Log.LogInfo((object)$"[KirisameMedTiming] Auto-cancel: {bodyPart} is full - stopping the heal");
				}
			}
		}
		catch (Exception ex)
		{
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogWarning((object)("[KirisameMedTiming] Auto-cancel check failed: " + ex.Message));
			}
			Unwatch();
		}
	}

	private static bool ItemCanFixFracture()
	{
		Item? item = _item;
		Meds val = (Meds)(object)((item is Meds) ? item : null);
		if (val != null && val.HealthEffectsComponent != null)
		{
			return val.HealthEffectsComponent.AffectsAny(FractureFx);
		}
		return false;
	}

	private static bool ShouldStop(ActiveHealthController health, EBodyPart bodyPart)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		Item? item = _item;
		Meds val = (Meds)(object)((item is Meds) ? item : null);
		if (val != null)
		{
			MedKitComponent medKitComponent = val.MedKitComponent;
			if (medKitComponent != null && medKitComponent.HpResource <= 0f)
			{
				return true;
			}
		}
		ValueStruct bodyPartHealth = ((BaseHealthController<Effect>)(object)health).GetBodyPartHealth(bodyPart, false);
		if (!bodyPartHealth.AtMaximum)
		{
			return false;
		}
		return !IsBleeding(health, bodyPart);
	}

	private static bool IsBleeding(ActiveHealthController health, EBodyPart bodyPart)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		var dictionary = ((BaseHealthController<Effect>)(object)health).BodyPartEffects?.Effects;
		Il2CppSystem.Collections.Generic.Dictionary<string, float> value;
		if (dictionary == null || !dictionary.TryGetValue(bodyPart, out value) || value == null)
		{
			return false;
		}
		if (!value.ContainsKey("LightBleeding"))
		{
			return value.ContainsKey("HeavyBleeding");
		}
		return true;
	}
}
