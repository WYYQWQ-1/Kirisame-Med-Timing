using System;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;

namespace KirisameMedTiming.Client.Patches;

internal static class MedAnimatorSpeed
{
	private static object? _animator;

	private static MethodInfo? _setSpeed;

	public static bool InSurgery;

	private static FieldInfo? _animatorField;

	// 混血版(C)：缓存“原版技能同步”的基准值，移动变化时再乘自适应倍率实时重写。
	private static float _lastBase = 1f;
	private static bool _lastIsSurgicalKit;
	// C 版：当前已应用到“效果时长”的自适应倍率（用于增量缩放）。
	private static float _appliedMult = 1f;

	public static void Apply(object controller, Item item, bool isSurgicalKit, bool isBlackedLimb)
	{
		// A 版：手术动画交给并入的自适应引擎，本处不写 animator，避免两边抢 SetAnimationSpeed。
		// A 版：手术动画交给并入的自适应引擎。
		if (SurgeryCompat.AdaptiveSurgery)
		{
			return;
		}
		// C 混血版：仅当“手术可移动”开启时才交给引擎（引擎会再乘技能基准）；
		// 关闭时引擎会跳过手术包，由本处走原版技能感知同步（保证原版同步不被破坏）。
		if (SurgeryCompat.HybridSurgery && SurgeryCompat.SurgeryMobilityEnabled)
		{
			return;
		}
		if (!Plugin.EnableMedAnimSync.Value || (Plugin.SurgicalKitOnly.Value && !isSurgicalKit))
		{
			return;
		}
		try
		{
			object animator = GetAnimator(controller);
			if (animator == null)
			{
				return;
			}

			float num = Plugin.BaseAnimationScale();
			if (Plugin.SkillAwareSurgerySync.Value & isBlackedLimb)
			{
				num *= 1f + ResolveSkillBonus(controller);
			}
			num *= SurgeryCompat.ExtraScaleFor(item);

			// SkillsExtended 兼容：把它的 FirstAid 动画加成乘回来
			float seBuff = Plugin.SkillsExtendedFirstAidBuff(controller);
			if (seBuff > 0f)
			{
				// 它的时长被 ×(1-buff) 缩短，动画要按 1/(1-buff) 补回来才同步
				num *= 1f / Math.Max(0.25f, 1f - seBuff);
			}
			if (num <= 0.01f)
			{
				num = 1f;
			}

			_animator = animator;
			_lastBase = num;
			_lastIsSurgicalKit = isSurgicalKit;

			if ((object)_setSpeed == null)
			{
				_setSpeed = animator.GetType().GetMethod("SetAnimationSpeed", BindingFlags.Instance | BindingFlags.Public);
			}

			// C 混血版：开了“手术可移动”时，手术动画 = 原版技能同步 × 自适应移动倍率，
			// 并且把“效果时长”按同一倍率缩放，保证实际治疗与动画同步。
			float final = num;
			_appliedMult = 1f;
			bool hybridApplied = SurgeryCompat.HybridSurgery && isSurgicalKit && SurgeryCompat.SurgeryMobilityEnabled;
			if (hybridApplied)
			{
				float m = SurgeryCompat.AdaptiveMovementMultiplier();
				KirisameMedTiming.Client.Qm.HealSpeed.RescaleActiveSurgeryEffect(1f, m);
				_appliedMult = m;
				final = num * m;
			}

			WriteSpeed(final);

			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogInfo((object)$"[KirisameMedTiming] SetAnimationSpeed (surgical kit) = {final:F3} (blackedLimb={isBlackedLimb}, skill={Plugin.SurgerySkillSpeedBonus():P0}, hybrid={hybridApplied})");
			}
		}
		catch (Exception ex)
		{
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogWarning((object)("[KirisameMedTiming] SetAnimationSpeed failed: " + ex.Message));
			}
		}
	}

	/// <summary>
	/// 混血版(C)：移动状态变化时，用缓存的原版基准值 × 新的自适应倍率实时重写动画速度。
	/// </summary>
	public static void ReapplyForMovement()
	{
		if (!SurgeryCompat.HybridSurgery || _animator == null || !_lastIsSurgicalKit || !SurgeryCompat.SurgeryMobilityEnabled)
		{
			return;
		}
		try
		{
			float m = SurgeryCompat.AdaptiveMovementMultiplier();
			KirisameMedTiming.Client.Qm.HealSpeed.RescaleActiveSurgeryEffect(_appliedMult, m);
			_appliedMult = m;
			float final = _lastBase * m;
			WriteSpeed(final);
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogInfo((object)$"[KirisameMedTiming] Surgery animation recomputed = {final:F3} (base={_lastBase:F3} x scale)");
			}
		}
		catch
		{
		}
	}

		/// <summary>
	/// ★修复(P0)：每个肢体都从「当前本地玩家」现读游戏自己的 SurgerySpeed 值（0~0.4），
	/// 不再依赖会被 AI 覆盖的全局静态 ⇒ 任意手术等级都正确（0 级=1.00×，满级=1.40×）。
	/// </summary>
	private static float ResolveSkillBonus(object controller)
	{
		try
		{
			Player? player = MedsUseProbePatch.GetPlayer(controller);
			if (player != null && player.IsYourPlayer)
			{
				float live = Plugin.ReadSurgeryBonus(player);
				if (live >= 0f)
				{
					return live;
				}
			}
		}
		catch
		{
		}
		// 读不到时只接受「此前确认为本机读到的缓存值」；否则按 0（绝不回退 0.4）
		float cached = Plugin.CapturedSurgeryBonus;
		return (cached >= 0f) ? cached : 0f;
	}

	private static void WriteSpeed(float value)
	{
		if (value <= 0.01f)
		{
			value = 1f;
		}
		_setSpeed?.Invoke(_animator, new object[1] { value });
	}

	private static object? GetAnimator(object controller)
	{
		if ((object)_animatorField == null)
		{
			_animatorField = AccessTools.Field(controller.GetType(), "_firearmsAnimator");
		}
		return _animatorField?.GetValue(controller);
	}

	public static void Reset()
	{
		InSurgery = false;
		_lastIsSurgicalKit = false;
		_lastBase = 1f;
		_appliedMult = 1f;
		if (_animator != null)
		{
			try
			{
				_setSpeed?.Invoke(_animator, new object[1] { 1f });
			}
			catch
			{
			}
			_animator = null;
		}
	}
}
