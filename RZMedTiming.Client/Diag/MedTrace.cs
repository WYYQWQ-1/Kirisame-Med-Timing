using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace KirisameMedTiming.Client.Diag
{
    /// <summary>
    /// 诊断构建专用埋点：**只写日志，不改任何行为**。
    /// 全部日志带 [KMTTRACE] 前缀，可直接在 BepInEx 日志里 grep。
    /// 目的：一次性定位「满部位不打断」与「手术动画同步中途失效」到底断在
    /// A) 自动取消 watcher 被摘 / B) ShouldStop 判 false / C) 队列被掏空走了 Finish /
    /// D) 动画速度被 1.0 覆盖或 4Hz 自愈让位 这四条里的哪一条。
    ///
    /// 约束：埋点自身**绝不允许抛出**，也绝不允许改变调用方控制流
    /// （Throttle 内部已 try/catch，异常时返回 false = 不打日志）。
    /// </summary>
    internal static class MedTrace
    {
        public const string Tag = "[KMTTRACE]";

        private static int _use;
        private static readonly Dictionary<string, float> LastAt =
            new Dictionary<string, float>(StringComparer.Ordinal);
        private static readonly object Gate = new object();
        private static float _lastSample = -100f;
        private static float _lastIdleSample = -100f;

        /// <summary>最近一次「本地玩家」的用药操作实例。
        /// 不能用 MedsOpTeardown.CurrentOperation：那个字段会被 bot / Fika 远端的操作覆盖。</summary>
        private static object _localOperation;

        internal static bool Enabled
        {
            get
            {
                try
                {
                    return KirisameMedTiming.Client.Plugin.DebugLog?.Value ?? false;
                }
                catch
                {
                    return false;
                }
            }
        }

        internal static float Now => UnityEngine.Time.realtimeSinceStartup;

        internal static int UseId => _use;

        internal static object LocalOperation => _localOperation;

        internal static void TrackLocal(object operation)
        {
            if (operation != null)
                _localOperation = operation;
        }

        /// <summary>清掉本地操作引用，避免静态字段把上一局的操作（→Player→GameWorld）钉住，
        /// 也避免新一局的 q= 读到上一局的队列。</summary>
        internal static void ClearLocal()
        {
            _localOperation = null;
        }

        internal static void NewUse(string reason)
        {
            _use++;
            Log("USE", $"#{_use} {reason}");
        }

        /// <summary>同一个 key 在 interval 秒内只返回一次 true，用于压住高频日志。
        /// 任何异常都返回 false（=不打这条日志），保证不会跳过调用方的 return。</summary>
        internal static bool Throttle(string key, float interval)
        {
            try
            {
                if (!Enabled)
                    return false;
                float now = Now;
                lock (Gate)
                {
                    if (LastAt.TryGetValue(key, out float t) && now - t < interval)
                        return false;
                    LastAt[key] = now;
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        internal static void Log(string tag, string msg)
        {
            try
            {
                if (!Enabled)
                    return;
                KirisameMedTiming.Client.Plugin.Log?.LogInfo($"{Tag} t={Now:0.000} use={_use} | {tag} {msg}");
            }
            catch
            {
            }
        }

        internal static float Speed(Player.MedsController controller)
        {
            try { return controller?.FirearmsAnimator?.Animator?.speed ?? -1f; }
            catch { return -1f; }
        }

        /// <summary>读指定操作实例的待治部位队列长度（必须传**本地玩家**的操作实例）。</summary>
        internal static int QueueCount(object operation)
        {
            try
            {
                if (operation == null)
                    return -1;
                // SPT 5.0 / IL2CPP: _bodyPartQueue 是 interop 属性（FieldAccessor），直接读。
                if (operation is Player.MedsController.MedsInHandsOperation op)
                {
                    var queue = op._bodyPartQueue;
                    return queue != null ? queue.Count : -1;
                }
                return -1;
            }
            catch
            {
                return -2;
            }
        }

        internal static string Effect()
        {
            try
            {
                var player = Singleton<GameWorld>.Instance?.MainPlayer as Player;
                var health = player?.ActiveHealthController;
                if (health == null)
                    return "eff=no-health";
                foreach (var e in health.GetAllActiveEffects())
                {
                    if (e is ActiveHealthController.MedEffect med)
                    {
                        return $"eff#{med.Id} st={med.State} body={med.BodyPart} " +
                               $"delay={med.DelayTime:0.00} work={med.WorkStateTime:0.00} el={med.StateCurrentTime:0.00}";
                    }
                }
                return "eff=none";
            }
            catch (Exception ex)
            {
                return "eff=err(" + ex.GetType().Name + ")";
            }
        }

        /// <summary>状态采样：手持医疗物品或 QuickMeds 有会话时 1Hz，其余情况 5s 一次（省日志量）。</summary>
        internal static void SampleTick()
        {
            try
            {
                if (!Enabled)
                    return;
                float now = Now;

                string hands = "none";
                float speed = -1f;
                bool relevant = false;
                try
                {
                    var me = Singleton<GameWorld>.Instance?.MainPlayer as Player;
                    if (me != null)
                    {
                        hands = me.HandsController?.GetType().Name ?? "null";
                        if (me.HandsController is Player.MedsController mc)
                        {
                            speed = Speed(mc);
                            relevant = true;
                        }
                    }
                    if (KirisameMedTiming.Client.Qm.HealSpeed.IsTracking ||
                        KirisameMedTiming.Client.Patches.MedAnimatorSpeed.DiagInSurgery)
                    {
                        relevant = true;
                    }
                }
                catch
                {
                }

                float interval = relevant ? 1f : 5f;
                float last = relevant ? _lastSample : _lastIdleSample;
                if (now - last < interval)
                    return;
                if (relevant)
                    _lastSample = now;
                else
                    _lastIdleSample = now;

                Log("SAMPLE",
                    $"hands={hands} animSpeed={speed:0.000} " +
                    $"surgInSurgery={KirisameMedTiming.Client.Patches.MedAnimatorSpeed.DiagInSurgery} " +
                    $"surgWant={KirisameMedTiming.Client.Patches.MedAnimatorSpeed.DiagLastBase:0.000} " +
                    $"qmTracking={KirisameMedTiming.Client.Qm.HealSpeed.IsTracking} " +
                    $"qmApplied={KirisameMedTiming.Client.Qm.HealSpeed.DiagAnimatorApplied} " +
                    $"qmWrite={KirisameMedTiming.Client.Qm.HealSpeed.DiagAnimatorWrite:0.000} " +
                    $"q={QueueCount(_localOperation)} {Effect()}");
            }
            catch
            {
            }
        }
    }

    /// <summary>每次用药入口：MedsController.Spawn(float animationSpeed, Action callback)。
    /// 只记录本地玩家（bot / Fika 远端走同一个 Spawn）。</summary>
    internal class SpawnTracePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(Player.MedsController),
                "Spawn",
                // SPT 5.0 / IL2CPP: 回调参数是 Il2CppSystem.Action，不是 System.Action。
                new[] { typeof(float), typeof(Il2CppSystem.Action) },
                null);
        }

        [PatchPrefix]
        private static void Prefix(Player.MedsController __instance, float animationSpeed)
        {
            try
            {
                if (!MedTrace.Enabled)
                    return;
                var owner = KirisameMedTiming.Client.Patches.MedsUseProbePatch.GetPlayer(__instance);
                if (owner == null || !owner.IsYourPlayer)
                    return;

                var item = __instance?.Item;
                MedTrace.NewUse("spawn");
                MedTrace.Log("SPAWN",
                    $"item={item?.TemplateId} type={item?.GetType().Name} argSpeed={animationSpeed:0.000} " +
                    $"surgical={KirisameMedTiming.Client.Patches.SurgeryCompat.IsSurgicalKit(item)} " +
                    $"animBeforeWrite={MedTrace.Speed(__instance):0.000}");
            }
            catch (Exception ex)
            {
                MedTrace.Log("SPAWN", "err " + ex.GetType().Name);
            }
        }
    }

    /// <summary>游戏在 GoNextBodyPart 末尾会调用 SetUseTimeMultiplier：这里记录它之后实际读到的速度。
    /// 同时把本地操作实例登记给 MedTrace（替代会被 bot 覆盖的全局 CurrentOperation）。</summary>
    internal class GoNextTracePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(Player.MedsController.MedsInHandsOperation),
                nameof(Player.MedsController.MedsInHandsOperation.GoNextBodyPart));
        }

        [PatchPostfix]
        private static void Postfix(Player.MedsController.MedsInHandsOperation __instance)
        {
            try
            {
                if (!MedTrace.Enabled)
                    return;
                var controller = KirisameMedTiming.Client.Qm.HealSpeed.GetOperationController(__instance);
                var owner = controller == null ? null : KirisameMedTiming.Client.Patches.MedsUseProbePatch.GetPlayer(controller);
                if (owner == null || !owner.IsYourPlayer)
                    return;

                MedTrace.TrackLocal(__instance);
                MedTrace.Log("GONEXT",
                    $"afterGame animSpeed={MedTrace.Speed(controller):0.000} q={MedTrace.QueueCount(__instance)} {MedTrace.Effect()}");
            }
            catch (Exception ex)
            {
                MedTrace.Log("GONEXT", "err " + ex.GetType().Name);
            }
        }
    }

    /// <summary>效果被移除（= 切下一个肢体 / 收手）的唯一分叉点。</summary>
    internal class EffectRemovedTracePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(Player.MedsController.MedsInHandsOperation),
                "OnEffectRemoved");
        }

        [PatchPrefix]
        private static void Prefix(Player.MedsController.MedsInHandsOperation __instance, IHealthEffect effect)
        {
            try
            {
                if (!MedTrace.Enabled)
                    return;
                var controller = KirisameMedTiming.Client.Qm.HealSpeed.GetOperationController(__instance);
                var owner = controller == null ? null : KirisameMedTiming.Client.Patches.MedsUseProbePatch.GetPlayer(controller);
                if (owner == null || !owner.IsYourPlayer)
                    return;

                MedTrace.TrackLocal(__instance);
                MedTrace.Log("EFFREMOVED",
                    $"effect={effect?.GetType().Name} q={MedTrace.QueueCount(__instance)} animSpeed={MedTrace.Speed(controller):0.000}");
            }
            catch (Exception ex)
            {
                MedTrace.Log("EFFREMOVED", "err " + ex.GetType().Name);
            }
        }
    }
}
