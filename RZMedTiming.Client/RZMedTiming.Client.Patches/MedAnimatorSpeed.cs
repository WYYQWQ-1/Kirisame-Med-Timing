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

	// 混血版(C)：缓存“原版技能同步”的基准值，移动变化时再乘自适应倍率实时重写。
	private static float _lastBase = 1f;
	private static bool _lastIsSurgicalKit;
	// C 版：当前已应用到“效果时长”的自适应倍率（用于增量缩放）。
	private static float _appliedMult = 1f;
	private static bool _loggedInert;
	private static bool _loggedSkip;
	private static float _lastTickAt;

	// 诊断用只读出口（[KMTTRACE] 埋点使用，不参与逻辑）
	internal static bool DiagInSurgery => InSurgery;
	internal static float DiagLastBase => _lastBase;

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
			// mode C + 手术可移动：动画由 QuickMeds(HealSpeed) 负责，本类不写。
			// 以前这里静默返回，日志里看不到任何痕迹，排查时误以为"写入失败"。
			if (!_loggedInert)
			{
				_loggedInert = true;
				Plugin.Log.LogInfo("[KirisameMedTiming] hybrid+mobility: MedAnimatorSpeed inert (QuickMeds owns animator)");
			}
			return;
		}
		if (!Plugin.EnableMedAnimSync.Value || (Plugin.SurgicalKitOnly.Value && !isSurgicalKit))
		{
			if (Plugin.DebugLog.Value && !_loggedSkip)
			{
				_loggedSkip = true;
				Plugin.Log.LogInfo($"[KirisameMedTiming] Apply skipped: animSync={Plugin.EnableMedAnimSync.Value} surgicalKit={isSurgicalKit} kitOnly={Plugin.SurgicalKitOnly.Value}");
			}
			if (KirisameMedTiming.Client.Diag.MedTrace.Throttle("apply.skip", 1f))
			{
				KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.SKIP", $"animSync={Plugin.EnableMedAnimSync.Value} surgicalKit={isSurgicalKit} kitOnly={Plugin.SurgicalKitOnly.Value} item={item?.TemplateId}");
			}
			return;
		}
		try
		{
			if (Plugin.DebugLog.Value)
			{
				Plugin.Log.LogInfo($"[KirisameMedTiming] Apply enter: surgicalKit={isSurgicalKit} blackedLimb={isBlackedLimb} item={item?.Id} kitOnly={Plugin.SurgicalKitOnly.Value}");
			}
			object animator = GetAnimator(controller);
			if (animator == null)
			{
				// 以前这里是静默 return：日志里看不出"取不到 animator"，
				// 会被误判成"没进 Apply"。现在留痕。
				if (Plugin.DebugLog.Value)
				{
					Plugin.Log.LogWarning("[KirisameMedTiming] Apply: _firearmsAnimator is null -> animation speed NOT written");
				}
				KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.NULL", $"animator null; constructor={controller?.GetType().Name} surgical={isSurgicalKit}");
				return;
			}

			float num = Plugin.BaseAnimationScale();
			float diagSkill = 0f;
			if (Plugin.SkillAwareSurgerySync.Value & isBlackedLimb)
			{
				diagSkill = ResolveSkillBonus(controller);
				num *= 1f + diagSkill;
			}
			float diagExtra = SurgeryCompat.ExtraScaleFor(item);
			num *= diagExtra;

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

			float readBack = ((animator is FirearmsAnimator diagFa) ? (diagFa.Animator?.speed ?? -1f) : -1f);
			KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.WRITE",
				$"surgical={isSurgicalKit} blacked={isBlackedLimb} base={Plugin.BaseAnimationScale():0.000} " +
				$"skill={diagSkill:0.000} extra={diagExtra:0.000} se={seBuff:0.000} " +
				$"hybrid={hybridApplied} want={final:0.000} readBack={readBack:0.000} item={item?.TemplateId}");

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
		// mode C + 手术可移动：动画归 QuickMeds 管，本类不得再写（否则与 Tick 互相覆盖）。
		if (SurgeryCompat.HybridSurgery && SurgeryCompat.SurgeryMobilityEnabled)
		{
			return;
		}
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
		if (_animator is FirearmsAnimator fa)
		{
			fa.SetAnimationSpeed(value);
			return;
		}
		_setSpeed?.Invoke(_animator, new object[1] { value });
	}

	private static object? GetAnimator(object controller)
	{
		// SPT 5.0 / IL2CPP: interop 里 _firearmsAnimator 是属性（FieldAccessor），
		// AccessTools.Field(...) 返回 null → 手术动画速度永远写不进去。直接读属性。
		if (controller is Player.MedsController meds)
		{
			return meds._firearmsAnimator;
		}
		return null;
	}

	/// <summary>
	/// B 路径（手术可移动关闭）的自愈复核：每 0.25s 读一次实际动画速度，
	/// 与上次写入值不一致就重写。作用与 QuickMeds 的 Tick 相同，覆盖手术包这条独立路径。
	/// </summary>
	public static void Tick()
	{
		try
		{
			if (SurgeryCompat.AdaptiveSurgery) return;
			if (SurgeryCompat.HybridSurgery && SurgeryCompat.SurgeryMobilityEnabled) return;
			if (!InSurgery) return;                      // 最便宜的判断放最前
			float now = UnityEngine.Time.realtimeSinceStartup;
			if (now - _lastTickAt < 0.25f) return;       // 节流：每帧只花一次减法比较
			_lastTickAt = now;
			if (_animator == null || _lastBase <= 0.01f)
			{
				if (KirisameMedTiming.Client.Diag.MedTrace.Throttle("tick.noanim", 2f))
				{
					KirisameMedTiming.Client.Diag.MedTrace.Log("TICK.YIELD", $"animator={(_animator == null ? "null" : "set")} lastBase={_lastBase:0.000} (no self-heal possible)");
				}
				return;
			}
			if (!Plugin.EnableMedAnimSync.Value) return;
			// 安全阀：手上已经不是医疗控制器（或本地玩家不在了）就别再钉速度，
			// 避免"teardown 三个钩子全失效 ⇒ InSurgery 永远 true ⇒ 动画被钉死且不自愈"。
			try
			{
				var me = Comfort.Common.Singleton<EFT.GameWorld>.Instance?.MainPlayer as EFT.Player;
				if (me == null || me.HandsController is not EFT.Player.MedsController)
				{
					if (KirisameMedTiming.Client.Diag.MedTrace.Throttle("tick.hands", 2f))
					{
						KirisameMedTiming.Client.Diag.MedTrace.Log("TICK.YIELD", $"hands={me?.HandsController?.GetType().Name ?? "null"} inSurgery={InSurgery} want={_lastBase:0.000}");
					}
					return;
				}
			}
			catch { return; }
			// Q3：有 QuickMeds 会话在管动画时让位（避免 4Hz 互相拉扯）
			if (KirisameMedTiming.Client.Qm.HealSpeed.IsTracking)
			{
				if (KirisameMedTiming.Client.Diag.MedTrace.Throttle("tick.qm", 2f))
				{
					KirisameMedTiming.Client.Diag.MedTrace.Log("TICK.YIELD",
						$"yield to QuickMeds (tracking) want={_lastBase:0.000} qmApplied={KirisameMedTiming.Client.Qm.HealSpeed.DiagAnimatorApplied} " +
						$"qmWrite={KirisameMedTiming.Client.Qm.HealSpeed.DiagAnimatorWrite:0.000}");
				}
				return;
			}
			var fa = _animator as FirearmsAnimator;
			if (fa == null) return;
			// ObjectInHandsAnimator.Animator 返回的是 IAnimator（AnimationSystem.Types），
			// 不是 UnityEngine.Animator —— 以前 as UnityEngine.Animator 恒为 null，整个 Tick 等于死代码。
			float actual;
			try { actual = fa.Animator != null ? fa.Animator.speed : -1f; }
			catch { actual = -1f; }
			if (actual < 0f) return;
			if (Math.Abs(actual - _lastBase) > 0.05f)
			{
				WriteSpeed(_lastBase);
				if (Plugin.DebugLog.Value)
					Plugin.Log.LogInfo($"[KirisameMedTiming] ANIM REASSERT want={_lastBase:F3} was={actual:F3} source=medtick");
			}
		}
		catch { }
	}

	public static void Reset()
	{
		float readBefore = -1f;
		try
		{
			if (_animator is FirearmsAnimator resetFa)
			{
				readBefore = resetFa.Animator?.speed ?? -1f;
			}
		}
		catch
		{
		}
		KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.RESET",
			$"wasInSurgery={InSurgery} wasBase={_lastBase:0.000} appliedMult={_appliedMult:0.000} animRead={readBefore:0.000} -> force 1.000");
		if (Plugin.DebugLog.Value && InSurgery)
		{
			// 手术还没结束就 Reset，会把动画打回 1.0 —— 这是"中途失效"最常见的一种
			Plugin.Log.LogInfo($"[KirisameMedTiming] Reset while InSurgery=true (was base={_lastBase:F3}); animator speed forced to 1.0");
		}
		InSurgery = false;
		_lastIsSurgicalKit = false;
		_lastBase = 1f;
		_appliedMult = 1f;
		if (_animator != null)
		{
			try
			{
				if (_animator is FirearmsAnimator fa) fa.SetAnimationSpeed(1f);
				else _setSpeed?.Invoke(_animator, new object[1] { 1f });
			}
			catch
			{
			}
			_animator = null;
		}
	}
}
