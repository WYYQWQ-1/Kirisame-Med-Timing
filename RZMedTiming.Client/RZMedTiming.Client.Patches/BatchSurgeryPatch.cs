using Object = UnityEngine.Object;
using Effect = EFT.HealthSystem.ActiveHealthController.Effect;
using System;
using System.Collections.Generic;
using System.Reflection;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using JsonType;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace KirisameMedTiming.Client.Patches;

internal class BatchSurgeryPatch : ModulePatch
{
	private static readonly string[] SurgicalKitIds = new string[3] { "5d02778e86f774203e7dedbe", "5d02797c86f774203f38e30a", "5e99735686f7744bfc4af32c" };

	private static PlayerHealthController? _controller;

	private static Meds? _kit;

	/// <summary>v1.1.1e 诊断：本次手术 arm 时的耐久与已恢复肢体数（用于判定"中止的手术"）。</summary>
	internal static int ArmedResource = -1;
	internal static int RestoredInOp;
	internal static int ArmedCount;
	internal static int AbortedCount;
	/// <summary>本次操作里 BodyPartRestoredEvent 是否触发过（=当前肢体真的被治好了）。
	/// 用它区分「取消/中断」和「正常做完但没有额外黑肢」。 </summary>
	internal static bool TriggeredInOp;

	/// <summary>
	/// 在 Finish / Reset / Remove 时调用：如果 arm 过但一次都没恢复，就是"消耗耐久但没治疗"的那类手术。
	/// </summary>
	internal static void LogTeardown(string reason)
	{
		try
		{
			if (ArmedResource < 0)
			{
				return;
			}
			int now = -1;
			try { now = (int)(_kit?.MedKitComponent?.HpResource ?? -1f); } catch { }
			bool aborted = RestoredInOp == 0 && now >= 0 && now < ArmedResource;
			bool canceled = !TriggeredInOp && aborted;
			if (aborted)
			{
				AbortedCount++;
			}
			// v1.1.2 可选：手术「一个肢体都没治好」就被取消/中断时，把原版扣掉的 1 点耐久还回去
			bool refunded = false;
			if (canceled && Plugin.RefundSurgeryOnCancel != null && Plugin.RefundSurgeryOnCancel.Value)
			{
				try
				{
					MedKitComponent? medKit = _kit?.MedKitComponent;
					if (medKit != null && now >= 0)
					{
						medKit.HpResource = now + 1f;
						medKit.Item?.RaiseRefreshEvent();
						refunded = true;
					}
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning((object)("[KirisameMedTiming] Refund-on-cancel failed: " + ex.Message));
				}
			}
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogInfo((object)$"[KirisameMedTiming] Batch op teardown: reason={reason}, armed@={ArmedResource}, restored={RestoredInOp}, resourceNow={now}, triggered={TriggeredInOp}, canceled={canceled}, aborted={aborted}, refunded={refunded} (armedTotal={ArmedCount}, abortedTotal={AbortedCount})");
			}
			ArmedResource = -1;
			RestoredInOp = 0;
			TriggeredInOp = false;
		}
		catch
		{
		}
	}

	protected override MethodBase GetTargetMethod()
	{
		// SPT 5.0 / IL2CPP: 生成的方法签名使用 Il2CppSystem.Nullable<EBodyPart>&，不是 System.Nullable<EBodyPart>&。
		Type[] array = new Type[4]
		{
			typeof(Item),
			typeof(EBodyPart),
			typeof(bool),
			typeof(Il2CppSystem.Nullable<EBodyPart>).MakeByRefType()
		};
		return AccessTools.Method(typeof(BaseHealthController<Effect>), "TryGetBodyPartToApply", array, (Type[])null) ?? AccessTools.Method(typeof(PlayerHealthController), "TryGetBodyPartToApply", array, (Type[])null) ?? throw new InvalidOperationException("[KirisameMedTiming] TryGetBodyPartToApply not found — game version mismatch?");
	}

	[PatchPostfix]
	private static void Postfix(BaseHealthController<Effect> __instance, Item item, EBodyPart bodyPart, bool fastSearch, ref Il2CppSystem.Nullable<EBodyPart> damagedBodyPart, ref bool __result)
	{
		// SPT 5.0 / IL2CPP: TryGetBodyPartToApply 声明在泛型基类 BaseHealthController<T> 上（泛型共享原生体）。
		// 只对本地玩家的 PlayerHealthController 生效，其它实例直接放行。
		if (__instance is not PlayerHealthController playerController)
		{
			return;
		}
		if (!Plugin.EnableBatchSurgery.Value || fastSearch)
		{
			return;
		}
		Meds val = (Meds)(object)((item is Meds) ? item : null);
		if (val != null && val.MedKitComponent != null && IsSurgicalKit(item.StringTemplateId) && !(val.MedKitComponent.HpResource <= 1f))
		{
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogInfo((object)$"[KirisameMedTiming] Batch surgery armed (kit resource: {val.MedKitComponent.HpResource})");
			}
			_controller = playerController;
			_kit = val;
			ArmedResource = (int)val.MedKitComponent.HpResource;
			RestoredInOp = 0;
			TriggeredInOp = false;
			ArmedCount++;
			__instance.BodyPartRestoredEvent -= OnBodyPartRestored;
			__instance.BodyPartRestoredEvent += OnBodyPartRestored;
		}
	}

	/// <summary>
	/// v1.1.1e：改为「先恢复 → 回读校验 → 只有确认恢复成功才扣 1 点耐久」，失败则保持耐久不变并记日志。
	/// 原实现只要 RestoreBodyPart 返回 true 就扣耐久；一旦实际没落地（或后续被覆盖），
	/// 就会出现「消耗次数但肢体没治疗」。现在每一步的 before/after 都写日志，便于用真实数据定位。
	/// </summary>
	private static void OnBodyPartRestored(EBodyPart body, ValueStruct health)
	{
		PlayerHealthController controller = _controller;
		Meds kit = _kit;
		MedKitComponent medKit = kit?.MedKitComponent;
		if (controller == null || medKit == null)
		{
			return;
		}
		((BaseHealthController<Effect>)(object)controller).BodyPartRestoredEvent -= OnBodyPartRestored;
		TriggeredInOp = true;

		float surgeryPenalty = GetSurgeryPenalty(kit);
		int restored = 0;
		foreach (EBodyPart realBodyPart in HealthHelper.RealBodyParts)
		{
			try
			{
				if (!((BaseHealthController<Effect>)(object)controller).IsBodyPartDestroyed(realBodyPart))
				{
					continue;
				}
				if (medKit.HpResource < 2f)
				{
					if (Plugin.DebugLog.Value)
					{
						Plugin.Log.LogInfo((object)"[KirisameMedTiming] Batch surgery stopped: not enough resource");
					}
					break;
				}

				float before = medKit.HpResource;
				bool ok;
				try
				{
					ok = ((ActiveHealthController)controller).RestoreBodyPart(realBodyPart, surgeryPenalty);
				}
				catch (Exception ex)
				{
					// 调用抛异常：绝不扣耐久
					medKit.HpResource = before;
					Plugin.Log.LogError((object)$"[KirisameMedTiming] Batch surgery: {realBodyPart} threw -> resource kept at {before}: {ex}");
					continue;
				}

				// ★ 关键：用真实回读判断是否真的恢复了，而不是只看返回值
				bool stillDestroyed = ((BaseHealthController<Effect>)(object)controller).IsBodyPartDestroyed(realBodyPart);
				if (ok && !stillDestroyed)
				{
					medKit.HpResource = before - 1f;
					restored++;
					RestoredInOp++;
					if (Plugin.DebugLog.Value)
					{
						Plugin.Log.LogInfo((object)$"[KirisameMedTiming] Batch surgery: restored {realBodyPart}, resource {before} -> {medKit.HpResource}");
					}
				}
				else
				{
					// 没落地 ⇒ 不扣耐久（这一条就是「消耗次数但肢体没治疗」的防线）
					medKit.HpResource = before;
					if (Plugin.DebugLog.Value)
					{
						Plugin.Log.LogWarning((object)$"[KirisameMedTiming] Batch surgery: {realBodyPart} NOT committed (ok={ok}, stillDestroyed={stillDestroyed}) -> resource kept at {before}");
					}
				}
			}
			catch (Exception arg)
			{
				Plugin.Log.LogError((object)$"[KirisameMedTiming] Batch surgery step failed: {arg}");
			}
		}
		if (Plugin.DebugLog.Value)
		{
			Plugin.Log.LogInfo((object)$"[KirisameMedTiming] Batch surgery complete: {restored} limb(s) restored, resource left {medKit.HpResource}");
		}
	}

	private static float GetSurgeryPenalty(Meds kit)
	{
		try
		{
			HealthEffectsComponent healthEffectsComponent = kit.HealthEffectsComponent;
			var dictionary = ((healthEffectsComponent != null) ? healthEffectsComponent.DamageEffects : null);
			JsonType.DamageEffectSpecification value;
			if (dictionary != null && dictionary.TryGetValue((EDamageEffectType)8, out value) && value != null)
			{
				float num = value.HealthPenaltyMin;
				float num2 = value.HealthPenaltyMax;
				if (num2 > 0f || num > 0f)
				{
					return UnityEngine.Random.Range(num, num2) / 100f;
				}
			}
		}
		catch
		{
		}
		return 1f;
	}

	private static bool IsSurgicalKit(string templateId)
	{
		string[] surgicalKitIds = SurgicalKitIds;
		for (int i = 0; i < surgicalKitIds.Length; i++)
		{
			if (surgicalKitIds[i] == templateId)
			{
				return true;
			}
		}
		return false;
	}
}
