using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace KirisameMedTiming.Client.Qm
{
    /// <summary>
    /// Teardown is owner-aware. Each hook captures the operation's controller BEFORE EFT runs its
    /// cleanup, then compares that captured handle to the exact local controller QuickMeds owns.
    /// A Fika observed player's operation therefore cannot clear local state.
    ///
    /// SPT 5.0 notes:
    ///  - MedsInHandsOperation.Reset shares its native body with Recorder/Grenade Reset (RVA 0x7C7DA0),
    ///    so it is intentionally NOT patched. Finish / HideWeaponComplete / RemoveWithDelay cover every
    ///    local teardown path, and the 0.25s Tick has a stale-session safety valve.
    ///  - MedsInHandsOperation.Remove is AOT-inlined into &lt;RemoveWithDelay&gt;d__27.MoveNext().
    /// </summary>
    internal class HealingFinishedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Player.MedsController.MedsInHandsOperation),
                nameof(Player.MedsController.MedsInHandsOperation.Finish));

        [PatchPrefix]
        private static void Prefix(Player.MedsController.MedsInHandsOperation __instance, out Player.MedsController __state)
        {
            __state = HealSpeed.GetOperationController(__instance);
        }

        [PatchPostfix]
        private static void Postfix(Player.MedsController __state)
        {
            try { HealSpeed.ClearIfOwner(__state, "finish", true); }
            catch (Exception ex) { Plugin.LogSource?.LogError($"QuickMeds: finish teardown failed.\n{ex}"); }
        }
    }

    internal class HealingRemovedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Player.MedsController._RemoveWithDelay_d__27),
                "MoveNext");

        [PatchPostfix]
        private static void Postfix(Player.MedsController._RemoveWithDelay_d__27 __instance)
        {
            try
            {
                if (__instance == null || __instance.__1__state != -2)
                {
                    return;
                }
                HealSpeed.ClearIfOwner(__instance.__4__this, "remove");
            }
            catch (Exception ex) { Plugin.LogSource?.LogError($"QuickMeds: remove teardown failed.\n{ex}"); }
        }
    }

    /// <summary>
    /// C 混血版：EFT 在 Finish 之后还会播一段“收包”收尾动画。不在 Finish 还原 animator，
    /// 而是在这里（收尾动画播完、物品真正离手时）才还原 → 收尾动画也能吃到加速。
    /// </summary>
    internal class HideWeaponCompletePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Player.MedsController.MedsInHandsOperation),
                nameof(Player.MedsController.MedsInHandsOperation.HideWeaponComplete));

        [PatchPostfix]
        private static void Postfix(Player.MedsController.MedsInHandsOperation __instance)
        {
            try
            {
                var controller = HealSpeed.GetOperationController(__instance);
                HealSpeed.RestoreAnimatorDeferredIfOwner(controller, "hide-weapon-complete");
            }
            catch (Exception ex) { Plugin.LogSource?.LogError($"QuickMeds: hide-weapon-complete restore failed.\n{ex}"); }
        }
    }
}
