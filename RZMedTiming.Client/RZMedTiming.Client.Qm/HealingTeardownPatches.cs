using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using System;
using System.Reflection;

namespace KirisameMedTiming.Client.Qm
{
    /// <summary>
    /// Teardown is owner-aware. Each hook captures the operation's controller BEFORE EFT runs its
    /// cleanup, then compares that captured controller to the exact local controller QuickMeds owns.
    /// A Fika observed player's operation therefore cannot clear local state.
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
            try { HealSpeed.ClearIfOwner(__state, "finish", true); } // 修复(P2)：混血版原来传 false，而 ClearInternal 会先把 _controller 置空 ⇒ HideWeaponComplete 的延迟还原永远失败，速度残留
            catch (Exception ex) { Plugin.LogSource?.LogError($"QuickMeds: finish teardown failed.\n{ex}"); }
        }
    }

    internal class HealingResetPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Player.MedsController.MedsInHandsOperation),
                nameof(Player.MedsController.MedsInHandsOperation.Reset));

        [PatchPrefix]
        private static void Prefix(Player.MedsController.MedsInHandsOperation __instance, out Player.MedsController __state)
        {
            __state = HealSpeed.GetOperationController(__instance);
        }

        [PatchPostfix]
        private static void Postfix(Player.MedsController __state)
        {
            try { HealSpeed.ClearIfOwner(__state, "reset"); }
            catch (Exception ex) { Plugin.LogSource?.LogError($"QuickMeds: reset teardown failed.\n{ex}"); }
        }
    }

    internal class HealingRemovedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Player.MedsController.MedsInHandsOperation),
                nameof(Player.MedsController.MedsInHandsOperation.Remove));

        [PatchPrefix]
        private static void Prefix(Player.MedsController.MedsInHandsOperation __instance, out Player.MedsController __state)
        {
            __state = HealSpeed.GetOperationController(__instance);
        }

        [PatchPostfix]
        private static void Postfix(Player.MedsController __state)
        {
            try { HealSpeed.ClearIfOwner(__state, "remove"); }
            catch (Exception ex) { Plugin.LogSource?.LogError($"QuickMeds: remove teardown failed.\n{ex}"); }
        }
    }

    /// <summary>
    /// C 混血版用：EFT 在 Finish 之后还会播一段“收包”收尾动画。不在 Finish 还原 animator，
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
