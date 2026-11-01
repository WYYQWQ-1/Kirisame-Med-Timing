using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;
using QmPlugin = KirisameMedTiming.Client.Qm.Plugin;

namespace KirisameMedTiming.Client.Patches;

/// <summary>
/// 手术动画 A/B/C 三种模式（编译常量选择）：
///   A 适配版  (RZMT_SURGERY_ADAPTIVE)：手术动画完全交给并入的自适应引擎（移动/速率实时）。
///   B 原版同步 (默认)               ：手术动画走 KirisameMedTiming 原版技能感知同步，自适应只作用于普通医疗。
///   C 混血版  (RZMT_SURGERY_HYBRID) ：手术动画 = 原版技能同步 × 自适应移动倍率（移动中实时）；
///                                     未开启“手术可移动”时退回原版逻辑动画同步。
/// </summary>
internal static class SurgeryCompat
{
    private static readonly EDamageEffectType[] DestroyedFx = new EDamageEffectType[1] { (EDamageEffectType)8 };

#if RZMT_SURGERY_ADAPTIVE
    public const bool AdaptiveSurgery = true;
    public const bool HybridSurgery = false;
#elif RZMT_SURGERY_HYBRID
    public const bool AdaptiveSurgery = false;
    public const bool HybridSurgery = true;
#else
    public const bool AdaptiveSurgery = false;
    public const bool HybridSurgery = false;
#endif

    /// <summary>当前编译出的手术动画模式名（写进日志便于核对）。</summary>
    public static string ModeName =>
        AdaptiveSurgery ? "A - adaptive (surgery also runs through the adaptive engine)" :
        (HybridSurgery ? "C - hybrid (vanilla skill sync x adaptive movement scale)" : "B - vanilla sync (surgery keeps the original logic)");

    /// <summary>能修复黑肢的物品 = 手术包（CMS / Surv12 / Sanitar 等）。</summary>
    public static bool IsSurgicalKit(Item item)
    {
        Meds meds = item as Meds;
        return meds != null && meds.HealthEffectsComponent != null && meds.HealthEffectsComponent.AffectsAny(DestroyedFx);
    }

    /// <summary>“手术可移动（走/跑）”是否开启——决定混血版是否给手术动画乘自适应倍率。</summary>
    public static bool SurgeryMobilityEnabled
    {
        get
        {
            try
            {
                return Plugin.WalkWhileUsingSurgery.Value || Plugin.SprintWhileUsingSurgery.Value;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>C 混血版：原版“技能感知同步”的动画基准值（BaseAnimationScale × 技能加成 × ExtraAnimScale）。</summary>
    public static float SurgerySkillBase(Item item)
    {
        try
        {
            float b = Plugin.BaseAnimationScale();
            if (Plugin.SkillAwareSurgerySync.Value)
            {
                b *= 1f + Plugin.SurgerySkillSpeedBonus();
            }
            b *= ExtraScaleFor(item);
            if (b <= 0.01f)
            {
                b = 1f;
            }
            return b;
        }
        catch
        {
            return 1f;
        }
    }

    // 稳定判定：按模板 ID（tpl）或模板内部名（_name），而不是“可用次数”（次数会被改）。
    // 大手术包 = Surv12 战地手术包；其余（CMS 等，含 BOSS 专属 Sanitar 包）算小包。
    // 两套都写 = 跨 EFT/SPT 版本双保险（tpl 与 _name 都是 BSG 固定值；若某版改了 tpl，靠 _name 仍能匹配）。
    private static readonly HashSet<string> LargeSurgeryKitTpls =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "5d02797c86f774203f38e30a", // Surv12 战地手术包 (EFT 0.16.x / SPT 4.1.x)
        };

    private static readonly HashSet<string> LargeSurgeryKitNames =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "survival_first_aid_rollup_kit", // Surv12 的 _name（跨版本更稳）
        };

    /// <summary>大手术包判断（按 tpl 或内部名，稳定，不受可用次数影响）。</summary>
    public static bool IsLargeSurgeryKit(Item item)
    {
        try
        {
            if (item == null)
            {
                return false;
            }
            if (LargeSurgeryKitTpls.Contains(item.TemplateId.ToString()))
            {
                return true;
            }
            string name = item.Template?._name;
            return !string.IsNullOrEmpty(name) && LargeSurgeryKitNames.Contains(name);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>按大/小手术包取对应的“额外倍率微调”；非手术包用大包那条。</summary>
    public static float ExtraScaleFor(Item item)
    {
        try
        {
            if (IsSurgicalKit(item))
            {
                bool large = IsLargeSurgeryKit(item);
                float scale = large ? Plugin.ExtraAnimScaleBig.Value : Plugin.ExtraAnimScaleSmall.Value;
                if (Plugin.DebugLog.Value)
                {
                    Plugin.Log.LogInfo((object)$"[KirisameMedTiming] Surgical kit classified tpl={item?.TemplateId} name={item?.Template?._name} large={large} extraScale={scale:F3}");
                }
                return scale;
            }
            return Plugin.ExtraAnimScaleBig.Value;
        }
        catch
        {
            return 1f;
        }
    }

    /// <summary>当前移动状态对应的自适应倍率（0.25~2.5），取自并入 QuickMeds 的三档速度设置。</summary>
    public static float AdaptiveMovementMultiplier()
    {
        try
        {
            if (!QmPlugin.AdaptiveHealSpeed)
            {
                return 1f;
            }

            Player player = Singleton<GameWorld>.Instance?.MainPlayer as Player;
            var state = player?.MovementContext?.CurrentState?.Name;
            if (state == null)
            {
                return 1f;
            }

            float value = state.Value switch
            {
                EPlayerState.None or
                EPlayerState.Idle or
                EPlayerState.ProneIdle or
                EPlayerState.Transition => QmPlugin.StillHealSpeed,
                EPlayerState.Sprint => QmPlugin.SprintHealSpeed,
                _ => QmPlugin.WalkHealSpeed,
            };

            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return 1f;
            }

            return Mathf.Clamp(value, 0.25f, 2.5f);
        }
        catch
        {
            return 1f;
        }
    }
}
