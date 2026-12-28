using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace KirisameMedTiming.Client.Qm
{
    /// <summary>
    /// Owns exactly one LOCAL player's medicine session.
    ///
    /// Important invariants:
    ///  - remote/Fika observed players are rejected before any shared state is touched;
    ///  - QuickMeds never patches EFT's generic AddEffect<T> factory (it is used during player spawn);
    ///  - the start-delay portion is scaled by the same multiplier as animation (A 方案), then work timing continues at MedEffect.Started;
    ///  - only the exact controller/item/effect owned by the current local session can be changed;
    ///  - animator writes are absolute (never multiplied on top of a previous QuickMeds value);
    ///  - every medicine uses the same F12 selection gate across start, retarget and animation;
    ///  - pills/injectors use category switches; other medicine can still be controlled per template;
    ///  - food/drink remain vanilla.
    /// </summary>
    internal static class HealSpeed
    {
        private const float Epsilon = 0.001f;
        private const float MinMultiplier = 0.25f;
        private const float MaxMultiplier = 2.5f;

        private static Player _ownerPlayer;
        private static Player.MedsController _controller;
        private static Item _item;
        private static ActiveHealthController.MedEffect _currentEffect;
        private static bool _awaitingEffect;
        private static float _effectMultiplier = 1f;

        // A 方案失败回滚用：记录当前效果在缩放前的原始延迟/状态时间。
        // 一旦动画写入失败，必须把延迟也恢复原值，不能留下「延迟已缩放、动画回 baseline」的半残状态。
        private static ActiveHealthController.MedEffect _delayScaledEffect;
        private static float _delayOriginalDelay;
        private static float _delayOriginalState;

        private static bool _animatorSpeedApplied;
        private static float _animatorBaseline = 1f;
        private static bool _animatorBaselineCaptured;
        private static float _lastAnimatorWrite = 1f;

        public static float Current { get; private set; } = 1f;
        public static bool IsTracking => _ownerPlayer != null && _controller != null;

        // 诊断只读出口（[KMTTRACE] 埋点使用，不参与逻辑）
        internal static bool DiagAnimatorApplied => _animatorSpeedApplied;
        internal static float DiagAnimatorWrite => _lastAnimatorWrite;

        public static float Evaluate(Player player, Item item = null)
        {
            item ??= _item;

            if (!Plugin.AdaptiveHealSpeed || !Plugin.AdaptiveHealSpeedAvailable)
                return 1f;

            if (!Plugin.IsMedicineEnabled(item))
                return 1f;

            if (!ModEnvironment.IsLocalLivingPlayer(player))
                return 1f;

            var state = player.MovementContext?.CurrentState?.Name;
            if (state == null)
                return 1f;

            float value = state.Value switch
            {
                EPlayerState.None or
                EPlayerState.Idle or
                EPlayerState.ProneIdle or
                EPlayerState.Transition => Plugin.StillHealSpeed,

                EPlayerState.Sprint => Plugin.SprintHealSpeed,
                _ => Plugin.WalkHealSpeed,
            };

            // Config ranges normally clamp this already. Clamp again because users can hand-edit
            // cfg files and because timing must never receive zero/negative/non-finite values.
            if (float.IsNaN(value) || float.IsInfinity(value))
                return 1f;

            return Mathf.Clamp(value, MinMultiplier, MaxMultiplier);
        }

        public static bool IsFoodOrDrink(Item item)
        {
            return item != null && item.TryGetItemComponent<FoodDrinkComponent>(out _);
        }

        /// <summary>
        /// Adaptive-speed ownership accepts EFT medicine items, including Drugs (pills) and
        /// Stimulator (injectors). Whether the current medicine is scaled is decided by
        /// Plugin.IsMedicineEnabled so every path uses the same F12 gate.
        /// </summary>
        public static bool IsMedicineItem(Item item)
        {
            return item is Meds && !IsFoodOrDrink(item);
        }

        /// <summary>
        /// Auto-cancel intentionally stays limited to repair/heal items. Pills/injectors can have
        /// timed effects that are not equivalent to filling a body part, so they must never inherit
        /// the medkit stop-when-full heuristic just because adaptive speed supports them.
        /// </summary>
        public static bool IsAutoCancelItem(Item item)
        {
            return IsMedicineItem(item) && item is not Drugs && item is not Stimulator;
        }

        public static void Begin(Player player, Player.MedsController controller)
        {
            try
            {
                // Critical Fika rule: reject remote players BEFORE touching any static state.
                if (!ModEnvironment.IsLocalLivingPlayer(player) || controller == null)
                {
                    Debug($"BEGIN ignored remote/invalid player controller={Id(controller)}");
                    return;
                }

                // 2026-11-21：每次新会话先清掉运行期闩锁，避免"一次异常 ⇒ 整局失效"。
                Plugin.RearmAdaptiveHealSpeed();

                KirisameMedTiming.Client.Diag.MedTrace.Log("QM.BEGIN",
                    $"ctrl={Id(controller)} item={controller.Item?.TemplateId} type={controller.Item?.GetType().Name} " +
                    $"prevCtrl={Id(_controller)} prevTracking={IsTracking} prevApplied={_animatorSpeedApplied}");

                // A genuinely new controller means the previous local session did not tear down
                // cleanly. Restore only what QuickMeds itself still owns before taking new ownership.
                if (_controller != null && !ReferenceEquals(_controller, controller))
                {
                    Debug($"BEGIN owner switch old={Id(_controller)} new={Id(controller)}; cleaning old session");
                    ClearInternal("owner-switch");
                }

                _ownerPlayer = player;
                _controller = controller;
                _item = controller.Item;

                _currentEffect = null;
                _awaitingEffect = true;
                _effectMultiplier = 1f;

                // Every new body-part application begins with EFT's start-delay timing.
                // If a previous limb left QuickMeds owning Animator.speed on the same controller,
                // release it now; A 方案随后会立刻按 Current 重写，并把 DelayTime 同步缩放。
                RestoreAnimatorIfOwned("begin-delay");

                if (!IsMedicineItem(_item))
                {
                    Current = 1f;
                    RestoreAnimatorIfOwned("begin-excluded");
                    _awaitingEffect = false;
                    Debug($"BEGIN excluded item={ItemName()} type={_item?.GetType().Name ?? "null"}");
                    KirisameMedTiming.Client.Diag.MedTrace.Log("QM.BEGIN.EXIT", $"excluded item={ItemName()} type={_item?.GetType().Name ?? "null"}");
                    return;
                }

                Current = Evaluate(player, _item);

                // A 方案：Added/start-delay 阶段也使用 Current 倍率；DelayTime 由
                // MedEffectDelayPatch 在 Init 阶段按 1/Current 缩放，两者同步。
                Debug($"ANIM delay target={Current:0.00} reads={ReadAnimatorSpeed(controller):0.000}");

                // Auto-cancel is independent from adaptive speed and still works at 1.0x/off.
                HealAutoCancel.Watch(player, _item);

                // B-mode (AdaptiveSurgery=false): surgical kits keep KirisameMedTiming's original
                // skill-aware animation sync. This engine does not drive their animator.
                if (!(KirisameMedTiming.Client.Patches.SurgeryCompat.AdaptiveSurgery
                        || (KirisameMedTiming.Client.Patches.SurgeryCompat.HybridSurgery
                            && KirisameMedTiming.Client.Patches.SurgeryCompat.SurgeryMobilityEnabled))
                        && KirisameMedTiming.Client.Patches.SurgeryCompat.IsSurgicalKit(_item))
                {
                    Current = 1f;
                    _awaitingEffect = false;
                    _controller = null;
                    _ownerPlayer = null;
                    Debug("BEGIN surgical-sync-owned (auto-cancel only)");
                    KirisameMedTiming.Client.Diag.MedTrace.Log("QM.BEGIN.EXIT",
                        $"surgical-sync-owned (mode B / mobility off) item={ItemName()} -> QuickMeds releases animator, auto-cancel watcher stays armed");
                    return;
                }

                // A 方案：起始延迟（MedEffect.Added）与动画使用同一个倍率。
                // 游戏 Spawn 可能已把 Animator.speed 写成 1.3，这里显式写到 Current，
                // 同时由 MedEffectDelayPatch 在 Init 阶段把 DelayTime 按 1/Current 缩放；
                // 两者都在 MedEffect.Started 之前完成，Fika 的 AddEffect 包会携带缩放后的 DelayTime。
                if (!ApplyDelayAnimatorSpeed(controller, Current, "begin-delay"))
                {
                    AbortAdaptiveForDelayFailure("begin-delay-animator-write-failed");
                    return;
                }

                Debug(
                    $"BEGIN ownerPlayer=true controller={Id(controller)} item={ItemName()} " +
                    $"type={_item?.GetType().Name ?? "null"} move={MovementName(player)} mult={Current:0.00} " +
                    $"selected={Plugin.IsMedicineEnabled(_item)} adaptive={Plugin.AdaptiveHealSpeed} " +
                    $"timingAvailable={Plugin.AdaptiveHealSpeedAvailable}");
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"QuickMeds: Begin failed; session cleared safely.\n{ex}");
                ClearInternal("begin-exception");
            }
        }

        public static void CaptureEffect(
            ActiveHealthController health,
            Item item,
            ActiveHealthController.MedEffect effect)
        {
            if (effect == null)
                return;

            if (!OwnsHealthController(health) || !MatchesItem(item) || !IsMedicineItem(item))
            {
                Debug(
                    $"CAPTURE ignored healthMatch={OwnsHealthController(health)} itemMatch={MatchesItem(item)} " +
                    $"item={item?.TemplateId.ToString() ?? "null"} effect={EffectSummary(effect)}");
                return;
            }

            // The effect is initialized with its MedItem before DoMedEffect returns. Verify it is the
            // exact item we own; this prevents an unrelated MedEffect from replacing local state.
            if (effect.MedItem != null && !ReferenceEquals(effect.MedItem, _item) && !SameItemId(effect.MedItem, _item))
            {
                Debug($"CAPTURE rejected mismatched MedItem effectItem={effect.MedItem.TemplateId} ownerItem={ItemName()}");
                return;
            }

            AdoptEffect(effect, "capture");
            _awaitingEffect = false;

            // ContinuousHealing 可能不经过 GoNextBodyPart/Begin，直接 DoMedEffect 续接下一个肢体。
            // AdoptEffect 的边界分支会把动画恢复成 baseline；这里必须在新效果仍处于 Added 时
            // 立刻按 A 方案重写 Current，否则延迟已缩放、动画却回到 baseline，最多 0.25s 后才由 Tick 补救。
            if (effect.State == EEffectState.Added)
            {
                if (!ApplyDelayAnimatorSpeed(_controller, Current, "capture-delay"))
                {
                    AbortAdaptiveForDelayFailure("capture-delay-animator-write-failed");
                    return;
                }
            }

            Debug($"CAPTURE {EffectSummary(effect)} target={Current:0.00} applied={_effectMultiplier:0.00}");

            // Zero-delay medicines can already be Started before DoMedEffect returns. The dedicated
            // Started postfix normally handles them, but this is a safe idempotent fallback.
            if (effect.State == EEffectState.Started)
                ApplyStartedTarget(effect, "capture-started");
        }

        public static bool OwnsHealthController(ActiveHealthController health)
        {
            return IsTracking && health != null && ReferenceEquals(_ownerPlayer.ActiveHealthController, health);
        }

        public static bool MatchesItem(Item item)
        {
            if (_item == null || item == null)
                return false;

            return ReferenceEquals(_item, item) || SameItemId(_item, item);
        }

        private static bool SameItemId(Item left, Item right)
        {
            if (left == null || right == null) return false;
            return string.Equals(left.Id.ToString(), right.Id.ToString(), StringComparison.Ordinal);
        }

        public static bool OwnsAnimator(FirearmsAnimator animator)
        {
            return animator != null && _controller?.FirearmsAnimator != null &&
                   ReferenceEquals(_controller.FirearmsAnimator, animator);
        }

        public static void Retarget(Player player, string source = "movement")
        {
            try
            {
                if (!ModEnvironment.IsLocalLivingPlayer(player))
                    return;

                if (!ReferenceEquals(player, _ownerPlayer))
                {
                    Debug($"RETARGET ignored non-owner local reference source={source}");
                    return;
                }

                if (player.HandsController is not Player.MedsController controller ||
                    !ReferenceEquals(controller, _controller))
                {
                    Debug($"RETARGET skipped controller mismatch source={source} live={Id(player.HandsController)} owner={Id(_controller)}");
                    return;
                }

                if (!IsMedicineItem(controller.Item) || !MatchesItem(controller.Item))
                {
                    Debug($"RETARGET skipped excluded/mismatched item source={source}");
                    return;
                }

                var effect = FindOwnedMedEffect(player, controller.Item) ?? _currentEffect;
                if (effect != null && (effect.State == EEffectState.Residued || effect.State == EEffectState.Removed))
                {
                    Debug($"RETARGET skipped teardown state={effect.State} source={source}");
                    return;
                }

                float updated = Evaluate(player, controller.Item);

                // During the Added/start-delay phase we scale the remaining delay and animation together.
                if ((effect != null && effect.State == EEffectState.Added) || (effect == null && _awaitingEffect))
                {
                    float deferredFrom = Current;
                    if (Math.Abs(updated - deferredFrom) <= Epsilon)
                    {
                        Debug($"RETARGET delay unchanged source={source} move={MovementName(player)} mult={updated:0.00}");
                        return;
                    }

                    // 先确保动画能写到新倍率，再缩放延迟；写失败就整体停用本次自适应，
                    // 避免出现「延迟已缩放、动画没跟上」的半残状态。
                    if (!ApplyDelayAnimatorSpeed(controller, updated, "retarget-delay"))
                    {
                        AbortAdaptiveForDelayFailure("retarget-delay-animator-write-failed");
                        return;
                    }

                    // 延迟阶段也实时跟随移动：保留已完成的进度，缩放剩余 StateTime，
                    // StateTime 改动通过 EFT 自带网络包发给 Fika peers。失败则把动画和延迟
                    // 都恢复到旧倍率，不能出现「动画新倍率、延迟旧倍率」。
                    if (effect != null && effect.State == EEffectState.Added)
                    {
                        if (!RescaleDelay(effect, deferredFrom, updated))
                        {
                            if (!ApplyDelayAnimatorSpeed(controller, deferredFrom, "retarget-delay-revert"))
                                AbortAdaptiveForDelayFailure("retarget-delay-revert-animator-write-failed");
                            return;
                        }
                    }

                    Current = updated;
                    Debug(
                        $"RETARGET delay applied source={source} move={MovementName(player)} " +
                        $"target={deferredFrom:0.00}->{updated:0.00} animator={ReadAnimatorSpeed(controller):0.000}");
                    return;
                }

                if (effect == null)
                {
                    Debug($"RETARGET skipped: no owned effect source={source}");
                    return;
                }

                if (effect.State != EEffectState.Started)
                {
                    Debug($"RETARGET skipped unsupported state={effect.State} source={source}");
                    return;
                }

                float previousTarget = Current;
                float previousApplied = _effectMultiplier;

                if (Math.Abs(updated - _effectMultiplier) > Epsilon)
                {
                    Rescale(effect, _effectMultiplier, updated);
                    _effectMultiplier = updated;
                }

                Current = updated;
                ApplyAnimatorSpeed(controller, updated, $"retarget:{source}");

                if (Math.Abs(updated - previousTarget) <= Epsilon &&
                    Math.Abs(updated - previousApplied) <= Epsilon)
                {
                    Debug($"RETARGET unchanged source={source} move={MovementName(player)} mult={updated:0.00}");
                    return;
                }

                Debug(
                    $"RETARGET applied source={source} move={MovementName(player)} " +
                    $"target={previousTarget:0.00}->{updated:0.00} effect={previousApplied:0.00}->{_effectMultiplier:0.00} " +
                    $"state={EffectSummary(effect)}");
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"QuickMeds: Retarget failed; adaptive speed disabled for safety.\n{ex}");
                Plugin.DisableAdaptiveHealSpeed();
                RestoreAnimatorIfOwned("retarget-exception");
                Current = 1f;
                _effectMultiplier = 1f;
            }
        }

        public static void RefreshFromSettings(string source)
        {
            var player = _ownerPlayer;
            if (player == null)
                return;

            Retarget(player, source);
        }

        /// <summary>
        /// Refreshes a live medicine session only when the setting that changed actually applies
        /// to the item currently in the player's hands. This keeps category toggles (all pills /
        /// all injectors) from generating unrelated retargets for an active medkit or surgery kit.
        /// </summary>
        public static void RefreshFromSettingsIfCurrentItem(string source, Func<Item, bool> predicate)
        {
            var item = _item;
            if (item == null || predicate == null || !predicate(item))
                return;

            RefreshFromSettings(source);
        }

        public static void OnEffectStarted(ActiveHealthController.MedEffect effect)
        {
            try
            {
                if (effect == null || !IsTracking)
                {
                    if (KirisameMedTiming.Client.Diag.MedTrace.Throttle("effstart.skip", 1f))
                        KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.START.SKIP", $"effect={(effect == null ? "null" : "set")} tracking={IsTracking}");
                    return;
                }

                if (effect.MedItem == null || !MatchesItem(effect.MedItem))
                {
                    if (KirisameMedTiming.Client.Diag.MedTrace.Throttle("effstart.item", 1f))
                        KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.START.SKIP", $"item mismatch effItem={effect.MedItem?.TemplateId.ToString() ?? "null"} owner={ItemName()}");
                    return;
                }

                if (!IsExactOwnedEffectLive(effect))
                {
                    Debug($"EFFECT started ignored: ownership mismatch effect={EffectSummary(effect)}");
                    KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.START.SKIP", $"ownership mismatch {EffectSummary(effect)}");
                    return;
                }

                AdoptEffect(effect, "started");
                _awaitingEffect = false;
                Debug($"EFFECT started {EffectSummary(effect)} target={Current:0.00} applied={_effectMultiplier:0.00}");
                KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.STARTED", $"{EffectSummary(effect)} target={Current:0.00} applied={_effectMultiplier:0.00}");
                ApplyStartedTarget(effect, "effect-started");
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"QuickMeds: effect-started retarget failed; adaptive speed disabled.\n{ex}");
                Plugin.DisableAdaptiveHealSpeed();
                RestoreAnimatorIfOwned("effect-started-exception");
                Current = 1f;
                _effectMultiplier = 1f;
            }
        }

        private static void ApplyStartedTarget(ActiveHealthController.MedEffect effect, string source)
        {
            if (effect == null || effect.State != EEffectState.Started || _controller == null)
                return;

            float target = Evaluate(_ownerPlayer, _item);
            float previousApplied = _effectMultiplier;

            if (Math.Abs(target - previousApplied) > Epsilon)
            {
                Rescale(effect, previousApplied, target);
                _effectMultiplier = target;
            }

            Current = target;
            ApplyAnimatorSpeed(_controller, target, source);

            Debug(
                $"STARTED target source={source} applied={previousApplied:0.00}->{_effectMultiplier:0.00} " +
                $"move={MovementName(_ownerPlayer)} animator={ReadAnimatorSpeed(_controller):0.000} " +
                $"effect={EffectSummary(effect)}");
        }

        /// <summary>
        /// A 方案：起始延迟阶段的动画速度。与 ApplyAnimatorSpeed 不同，这里即使 value==1.0
        /// 也必须**写 1.0**，不能走「恢复 baseline」分支（baseline 可能是游戏 Spawn 写入的 1.3）。
        /// </summary>
        private static bool ApplyDelayAnimatorSpeed(Player.MedsController controller, float value, string source)
        {
            try
            {
                var animator = controller?.FirearmsAnimator;
                if (animator == null)
                    return false;

                value = Mathf.Clamp(value, MinMultiplier, MaxMultiplier);
                if (!_animatorBaselineCaptured)
                {
                    float current = ReadAnimatorSpeed(controller);
                    _animatorBaseline = current > 0f && !float.IsNaN(current) && !float.IsInfinity(current) ? current : 1f;
                    _animatorBaselineCaptured = true;
                }

                animator.SetAnimationSpeed(value);
                _lastAnimatorWrite = value;
                _animatorSpeedApplied = true;
                KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.DELAY.WRITE",
                    $"source={source} set={value:0.000} readBack={ReadAnimatorSpeed(controller):0.000} " +
                    $"baseline={_animatorBaseline:0.000} item={ItemName()}");
                return true;
            }
            catch (Exception ex)
            {
                KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.DELAY.FAIL",
                    $"source={source} ex={ex.GetType().Name}");
                return false;
            }
        }

        /// <summary>
        /// 起始延迟期间移动状态变化：按 old/new 倍率缩放剩余 StateTime，保留进度。
        /// 本地保留 Init 时的 DelayTime，只改 StateTime 并发送 EFT 自带的
        /// NetworkSyncEffectStateTime 包。peers 在 Added 分支会用
        /// StateCurrentTime + RemainingStateTime 重算 DelayTime/StateTime，
        /// 因此实际剩余状态一致；本地 DelayTime 字段可能与 peers 的重算值不同，但不参与 Added 计时。
        /// </summary>
        private static bool RescaleDelay(ActiveHealthController.MedEffect effect, float oldMultiplier, float newMultiplier)
        {
            if (effect == null || effect.State != EEffectState.Added ||
                oldMultiplier <= 0f || newMultiplier <= 0f)
                return false;

            float oldState = effect.StateTime;
            if (oldState <= Epsilon || float.IsNaN(oldState) || float.IsInfinity(oldState))
                return false;

            float oldDelay = effect.DelayTime;
            float oldElapsed = effect.StateCurrentTime;
            float elapsed = Mathf.Clamp(oldElapsed, 0f, oldState);
            float progress = Mathf.Clamp01(elapsed / oldState);
            float ratio = oldMultiplier / newMultiplier;
            float newState = Math.Max(0.01f, oldState * ratio);
            float newElapsed = progress * newState;

            try
            {
                effect.SetEffectInfo(
                    effect.Id, effect.HealthController, effect.Type, effect.BodyPart,
                    effect.Strength, effect.CurrentStrength,
                    oldDelay, newState, effect.WorkStateTime, effect.BuildUpTime,
                    effect.ResidueStateTime, effect.UpdateTime, effect.State);
                effect.StateCurrentTime = newElapsed;
            }
            catch (Exception ex)
            {
                KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.RETARGET.LOCAL_FAIL", ex.GetType().Name);
                return false;
            }

            try
            {
                effect.HealthController?.NetworkSyncEffectStateTime(effect);
            }
            catch (Exception ex)
            {
                // peers 没收到新的剩余时间：本地也恢复成旧值，避免本地/peers 状态分叉。
                try
                {
                    effect.SetEffectInfo(
                        effect.Id, effect.HealthController, effect.Type, effect.BodyPart,
                        effect.Strength, effect.CurrentStrength,
                        oldDelay, oldState, effect.WorkStateTime, effect.BuildUpTime,
                        effect.ResidueStateTime, effect.UpdateTime, effect.State);
                    effect.StateCurrentTime = oldElapsed;
                }
                catch (Exception revertEx)
                {
                    KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.RETARGET.REVERT_FAIL", revertEx.GetType().Name);
                }
                KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.RETARGET.NET_FAIL", ex.GetType().Name);
                return false;
            }

            KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.RETARGET",
                $"ratio={ratio:0.000} progress={progress:0.000} state={oldState:0.000}->{newState:0.000} " +
                $"elapsed={elapsed:0.000}->{newElapsed:0.000} delay={effect.DelayTime:0.000}");
            return true;
        }

        /// <summary>
        /// A 方案失败回滚：把当前 Added 效果的 DelayTime/StateTime 恢复成缩放前的原值，
        /// 保留当前进度，并同步 peers。随后调用方再锁自适应 + 清会话。
        /// </summary>
        private static bool RollbackDelayScale()
        {
            var effect = _delayScaledEffect;
            if (effect == null || effect.State != EEffectState.Added)
                return true;

            float scaledDelay = effect.DelayTime;
            float scaledState = effect.StateTime;
            float scaledElapsed = effect.StateCurrentTime;

            try
            {
                float progress = scaledState > Epsilon
                    ? Mathf.Clamp01(scaledElapsed / scaledState)
                    : 0f;
                float newElapsed = progress * _delayOriginalState;

                effect.SetEffectInfo(
                    effect.Id, effect.HealthController, effect.Type, effect.BodyPart,
                    effect.Strength, effect.CurrentStrength,
                    _delayOriginalDelay, _delayOriginalState, effect.WorkStateTime, effect.BuildUpTime,
                    effect.ResidueStateTime, effect.UpdateTime, effect.State);
                effect.StateCurrentTime = newElapsed;
            }
            catch (Exception ex)
            {
                KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.ROLLBACK.LOCAL_FAIL", ex.GetType().Name);
                return false;
            }

            try
            {
                effect.HealthController?.NetworkSyncEffectStateTime(effect);
            }
            catch (Exception ex)
            {
                // peers 没收到回滚：把本地恢复成缩放值，避免「本地原始、peers 缩放」。
                try
                {
                    effect.SetEffectInfo(
                        effect.Id, effect.HealthController, effect.Type, effect.BodyPart,
                        effect.Strength, effect.CurrentStrength,
                        scaledDelay, scaledState, effect.WorkStateTime, effect.BuildUpTime,
                        effect.ResidueStateTime, effect.UpdateTime, effect.State);
                    effect.StateCurrentTime = scaledElapsed;
                }
                catch (Exception revertEx)
                {
                    KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.ROLLBACK.REVERT_FAIL", revertEx.GetType().Name);
                }
                KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.ROLLBACK.NET_FAIL", ex.GetType().Name);
                return false;
            }

            KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.ROLLBACK",
                $"delay={effect.DelayTime:0.000} state={effect.StateTime:0.000} " +
                $"elapsed={effect.StateCurrentTime:0.000}");
            return true;
        }

        private static void AbortAdaptiveForDelayFailure(string reason)
        {
            if (RollbackDelayScale())
            {
                Plugin.LockAdaptiveHealSpeedForSession(reason);
                ClearInternal(reason);
            }
            else
            {
                // 回滚不完整：绝不 restore baseline + clear。保持会话，让 Tick 继续重试动画、
                // 或等 Started 重新对齐，避免把半残状态固化整个 Added 阶段。
                Plugin.LogSource?.LogWarning(
                    $"[QuickMeds] delay rollback incomplete ({reason}); keeping session for recovery");
            }
        }

        /// <summary>
        /// MedEffect.Init(Item, amount) 前缀：此时 base.Init 已设置 DelayTime/_stateTime，
        /// 但 NextState()/NetworkSyncAddEffect 还没执行 ⇒ 在这里缩放，Fika 的 AddEffect 包
        /// 会携带缩放后的 DelayTime。只处理当前本地会话拥有的那一个效果。
        /// </summary>
        internal static void ScaleInitialDelay(ActiveHealthController.MedEffect effect, Item item)
        {
            if (effect == null || !IsTracking || !MatchesItem(item) ||
                !OwnsHealthController(effect.HealthController) ||
                effect.State != EEffectState.None || effect.DelayTime <= 0f)
                return;

            float multiplier = Current;
            if (multiplier <= 0.01f || float.IsNaN(multiplier) || float.IsInfinity(multiplier))
                return;

            float oldDelay = effect.DelayTime;
            float newDelay = Mathf.Clamp(oldDelay / multiplier, 0.01f, 30f);
            _delayScaledEffect = effect;
            _delayOriginalDelay = oldDelay;
            _delayOriginalState = effect.StateTime;
            effect.SetEffectInfo(
                effect.Id, effect.HealthController, effect.Type, effect.BodyPart,
                effect.Strength, effect.CurrentStrength,
                newDelay, newDelay, effect.WorkStateTime, effect.BuildUpTime,
                effect.ResidueStateTime, effect.UpdateTime, effect.State);

            KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.INIT",
                $"delay={oldDelay:0.000}->{newDelay:0.000} mult={multiplier:0.000} item={ItemName()}");
        }

        /// <summary>
        /// Takes ownership of a newly-created MedEffect without assuming GoNextBodyPart ran first.
        /// ContinuousHealing starts the next limb directly with DoMedEffect() from OnEffectRemoved,
        /// so the MedsController/item can stay the same while the effect object changes underneath it.
        ///
        /// A new EFT MedEffect always begins from vanilla 1.0x work timing. Resetting the per-effect
        /// applied multiplier here prevents the next limb from inheriting the previous limb's multiplier.
        /// A 方案下 Added/start-delay 的 DelayTime 已在 Init 阶段缩放；CaptureEffect 会把动画重新写到
        /// Current，Started 再按 Current 缩放工作阶段，两个阶段保持一致。
        /// </summary>
        private static void AdoptEffect(ActiveHealthController.MedEffect effect, string source)
        {
            if (effect == null)
                return;

            if (_currentEffect != null && !ReferenceEquals(_currentEffect, effect))
            {
                var previous = _currentEffect;
                float previousApplied = _effectMultiplier;

                RestoreAnimatorIfOwned($"effect-boundary:{source}");
                _effectMultiplier = 1f;

                Debug(
                    $"EFFECT boundary source={source} oldId={previous.Id} oldState={previous.State} " +
                    $"newId={effect.Id} newState={effect.State} applied={previousApplied:0.00}->1.00 " +
                    $"continuousHealing={ModEnvironment.IsContinuousHealingInstalled}");

                if (ModEnvironment.IsContinuousHealingInstalled)
                {
                    Debug(
                        $"COMPAT ContinuousHealing chained effect old={previous.Id} new={effect.Id}; " +
                        "new effect delay was scaled at Init; work timing starts from vanilla 1.0x");
                }
            }

            _currentEffect = effect;
        }

        private static bool IsExactOwnedEffectLive(ActiveHealthController.MedEffect effect)
        {
            var health = _ownerPlayer?.ActiveHealthController;
            if (health == null || effect == null)
                return false;

            foreach (var candidate in health.GetAllActiveEffects())
            {
                // SPT 5.0 / IL2CPP: IHealthEffect 是接口，ReferenceEquals 比较的是临时托管代理；
                // 必须比较原生对象指针才可靠。两者都是 interop 包装对象（Il2CppObjectBase）。
                if (candidate == null || effect == null)
                    continue;
                if (candidate is Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase candidateObj
                    && effect is Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase effectObj
                    && candidateObj.Pointer == effectObj.Pointer)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// C 混血版用：把“当前正在施用的手术效果”的剩余时长按倍率缩放，让实际治疗与动画同步。
        /// Scale the currently-applied surgical MedEffect so the actual heal finishes together with the animation.
        /// </summary>
        public static bool RescaleActiveSurgeryEffect(float oldMultiplier, float newMultiplier)
        {
            try
            {
                var player = Comfort.Common.Singleton<EFT.GameWorld>.Instance?.MainPlayer as Player;
                var controller = player?.HandsController as Player.MedsController;
                var item = controller?.Item;
                var effect = FindOwnedMedEffect(player, item);
                if (effect == null)
                    return false;

                Rescale(effect, oldMultiplier, newMultiplier);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static ActiveHealthController.MedEffect FindOwnedMedEffect(Player player, Item item)
        {
            var health = player?.ActiveHealthController;
            if (health == null || item == null)
                return null;

            foreach (var candidate in health.GetAllActiveEffects())
            {
                if (candidate is not ActiveHealthController.MedEffect med || !med.Existing)
                    continue;

                if (med.MedItem == null)
                    continue;

                if (ReferenceEquals(med.MedItem, item) || SameItemId(med.MedItem, item))
                    return med;
            }

            return null;
        }

        private static void Rescale(
            ActiveHealthController.MedEffect effect,
            float oldMultiplier,
            float newMultiplier)
        {
            if (effect == null || effect.State != EEffectState.Started)
            {
                Debug($"RESCALE skipped state={effect?.State.ToString() ?? "null"}");
                return;
            }

            if (oldMultiplier <= 0f || newMultiplier <= 0f)
                return;

            float oldWork = effect.WorkStateTime;
            if (oldWork <= Epsilon || float.IsInfinity(oldWork) || float.IsNaN(oldWork))
                return;

            float elapsed = Mathf.Clamp(effect.StateCurrentTime, 0f, oldWork);
            float progress = Mathf.Clamp01(elapsed / oldWork);
            float ratio = oldMultiplier / newMultiplier;
            float newWork = Math.Max(0f, oldWork * ratio);
            float newElapsed = progress * newWork;
            float newRemaining = Math.Max(0f, newWork - newElapsed);

            // Preserve treatment progress, then use EFT's own AddWorkTime(reset:true) path to set
            // the new state total. Unlike writing _stateTime directly, AddWorkTime emits the
            // EffectStateTime network packet, so Fika peers receive the new remaining duration.
            effect.StateCurrentTime = newElapsed;
            effect.AddWorkTime(newRemaining, true);

            Debug(
                $"RESCALE Started ratio={ratio:0.000} progress={progress:0.000} " +
                $"work={oldWork:0.000}->{effect.WorkStateTime:0.000} elapsed={elapsed:0.000}->{effect.StateCurrentTime:0.000} " +
                $"remaining={newRemaining:0.000}");
        }

        private static void ApplyAnimatorSpeed(Player.MedsController controller, float value, string source)
        {
            var animator = controller?.FirearmsAnimator;
            if (animator == null)
            {
                Debug($"ANIM skipped null animator source={source}");
                return;
            }

            // C 混血版：手术动画 = 引擎的自适应倍率 × 原版技能基准（效果时长仍只按自适应倍率缩放，
            // 与动画同源，所以黑肢治好与动画结束同步）。
            if (KirisameMedTiming.Client.Patches.SurgeryCompat.HybridSurgery && controller != null
                && KirisameMedTiming.Client.Patches.SurgeryCompat.IsSurgicalKit(controller.Item)
                && KirisameMedTiming.Client.Patches.SurgeryCompat.SurgeryMobilityEnabled)
            {
                value *= KirisameMedTiming.Client.Patches.SurgeryCompat.SurgerySkillBase(controller.Item);
            }

            value = Mathf.Clamp(value, MinMultiplier, MaxMultiplier);

            // Returning to vanilla multiplier means QuickMeds should release animator ownership,
            // restoring whatever value existed before we touched it. Do not assume that baseline
            // was 1.0: another compatible mod may legitimately own a different value.
            if (Math.Abs(value - 1f) <= Epsilon)
            {
                if (_animatorSpeedApplied)
                    RestoreAnimatorIfOwned($"target-vanilla:{source}");
                else
                    Debug($"ANIM no-write vanilla source={source} reads={ReadAnimatorSpeed(controller):0.000}");
                return;
            }

            if (!_animatorSpeedApplied && !_animatorBaselineCaptured)
            {
                float current = ReadAnimatorSpeed(controller);
                _animatorBaseline = current > 0f && !float.IsNaN(current) && !float.IsInfinity(current) ? current : 1f;
                _animatorBaselineCaptured = true;
            }
            else if (Math.Abs(_lastAnimatorWrite - value) <= Epsilon)
            {
                float actual = ReadAnimatorSpeed(controller);
                // 只有"记录说写过"还不够：外部（游戏 SetUseTimeMultiplier / 别的 mod）
                // 可能已把 speed 复位。实读一致才允许跳过写入。
                if (Math.Abs(actual - value) <= 0.02f)
                {
                    Debug($"ANIM no-write unchanged source={source} value={value:0.000} reads={actual:0.000}");
                    return;
                }
                Debug($"ANIM REASSERT want={value:0.000} was={actual:0.000} source={source}");
            }

            try
            {
                animator.SetAnimationSpeed(value);
            }
            catch (Exception ex)
            {
                // 动画对象可能已被销毁（换枪/切控制器）。不抛给上层，下一轮重试。
                _animatorSpeedApplied = false;
                Plugin.LogSource?.LogWarning(
                    $"QuickMeds: SetAnimationSpeed failed ({ex.GetType().Name}); will retry next tick");
                KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.FAIL",
                    $"source={source} want={value:0.000} ex={ex.GetType().Name}");
                return;
            }
            _lastAnimatorWrite = value;
            _animatorSpeedApplied = true;

            KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.QM.WRITE",
                $"source={source} set={value:0.000} readBack={ReadAnimatorSpeed(controller):0.000} " +
                $"baseline={_animatorBaseline:0.000} item={ItemName()}");

            Debug(
                $"ANIM write source={source} set={value:0.000} reads={ReadAnimatorSpeed(controller):0.000} " +
                $"baseline={_animatorBaseline:0.000} controller={Id(controller)} item={ItemName()}");
        }

        private static void RestoreAnimatorIfOwned(string source)
        {
            try
            {
                RestoreAnimatorIfOwnedCore(source);
            }
            catch (Exception ex)
            {
                // animator 可能已被销毁（死亡/撤离/换控制器）：不能让它把清除流程卡住
                Debug($"ANIM restore threw ({ex.GetType().Name}); clearing flags");
                _animatorSpeedApplied = false;
                _animatorBaseline = 1f;
                _animatorBaselineCaptured = false;
                _lastAnimatorWrite = 1f;
            }
        }

        private static void RestoreAnimatorIfOwnedCore(string source)
        {
            if (!_animatorSpeedApplied)
                return;

            var controller = _controller;
            var animator = controller?.FirearmsAnimator;
            if (animator == null)
            {
                _animatorSpeedApplied = false;
                _animatorBaselineCaptured = false;
                _animatorBaseline = 1f;
                _lastAnimatorWrite = 1f;
                Debug($"ANIM restore skipped null animator source={source}");
                return;
            }

            float current = ReadAnimatorSpeed(controller);

            // If another mod changed Animator.speed after our last write, do not stomp its value.
            // We only restore when the animator still contains the value QuickMeds last owned.
            if (Math.Abs(current - _lastAnimatorWrite) <= 0.01f)
            {
                animator.SetAnimationSpeed(_animatorBaseline);
                Debug(
                    $"ANIM restore source={source} {_lastAnimatorWrite:0.000}->{_animatorBaseline:0.000} " +
                    $"reads={ReadAnimatorSpeed(controller):0.000}");
                KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.RESTORE",
                    $"source={source} {_lastAnimatorWrite:0.000}->{_animatorBaseline:0.000} readBack={ReadAnimatorSpeed(controller):0.000}");
            }
            else
            {
                Debug(
                    $"ANIM restore ownership lost source={source} current={current:0.000} " +
                    $"lastQuickMeds={_lastAnimatorWrite:0.000}; no write performed");
                KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.RESTORE.LOST",
                    $"source={source} current={current:0.000} lastWrite={_lastAnimatorWrite:0.000} baseline={_animatorBaseline:0.000}; no write");
            }

            _animatorSpeedApplied = false;
            _animatorBaseline = 1f;
            _animatorBaselineCaptured = false;
            _lastAnimatorWrite = 1f;
        }

        public static Player.MedsController GetOperationController(
            Player.MedsController.MedsInHandsOperation operation)
        {
            // SPT 5.0 / IL2CPP: interop 把原生字段暴露成属性；AccessTools.Field("_controller") 返回 null，
            // 直接读生成的 _controller 属性。
            return operation == null ? null : operation._controller;
        }

        private static float _lastTick;

        /// <summary>
        /// 0.25 秒一次的复核：只要会话还在、animator 仍归我们写，
        /// 就读一次实际 speed，被外部复位就重写。这是"不再依赖一次性触发器"的兜底。
        /// </summary>
        public static void Tick()
        {
            try
            {
                if (!IsTracking || _controller == null)
                    return;

                // 先节流：正常状态下每帧只花一次 float 比较，不再做后面那些属性读取
                float nowEarly = Time.realtimeSinceStartup;
                if (nowEarly - _lastTick < 0.25f)
                    return;
                _lastTick = nowEarly;

                // 残留会话：玩家已经死了/换手了/对局结束，但静态字段还没清。
                // 不清掉的话 Tick 会把"已结束会话"的速度每 0.25 秒钉回去 —— 反而更难自愈。
                if (!ModEnvironment.IsLocalLivingPlayer(_ownerPlayer) ||
                    !ReferenceEquals(_ownerPlayer.HandsController, _controller))
                {
                    Debug("TICK stale session -> clear");
                    ClearInternal("stale-tick");
                    return;
                }

                // 写入从未成功（比如上次 SetAnimationSpeed 抛了）：也要补写。
                // Added/start-delay 与 Started 分开处理：Added 必须强制写 Current（即使 1.0），
                // 不能走 Started 的 target-vanilla 恢复分支。
                if (!_animatorSpeedApplied)
                {
                    if (_awaitingEffect ||
                        (_currentEffect != null && _currentEffect.State == EEffectState.Added))
                    {
                        ApplyDelayAnimatorSpeed(_controller, Current, "tick-missing-delay");
                        return;
                    }

                    if (_currentEffect != null && _currentEffect.State == EEffectState.Started &&
                        Math.Abs(Current - 1f) > Epsilon)
                    {
                        ApplyAnimatorSpeed(_controller, Current, "tick-missing");
                    }
                    return;
                }

                // 2026-11-22：这段重复节流让恒为真（_lastTick 刚被赋过），
                // 导致下面的 REASSERT 从来没执行过。删掉。
                float want = _lastAnimatorWrite;
                float actual = ReadAnimatorSpeed(_controller);
                if (want <= 0f || actual < 0f || float.IsNaN(actual))
                    return;
                if (Math.Abs(actual - want) > 0.05f)
                {
                    _controller.FirearmsAnimator.SetAnimationSpeed(want);
                    Debug($"ANIM REASSERT want={want:0.000} was={actual:0.000} source=tick");
                }
            }
            catch (Exception ex)
            {
                Debug("TICK failed: " + ex.Message);
            }
        }

        public static void ForceClear(string reason)
        {
            try { ClearInternal(reason); } catch { }
        }

        public static void ClearIfOwner(Player.MedsController controller, string reason, bool restoreAnimator = true)
        {
            try
            {
                if (controller == null)
                {
                    Debug($"CLEAR ignored reason={reason}: captured controller unavailable");
                    return;
                }

                if (!ReferenceEquals(controller, _controller))
                {
                    Debug($"CLEAR ignored foreign controller reason={reason} got={Id(controller)} owner={Id(_controller)}");
                    return;
                }

                ClearInternal(reason, restoreAnimator);
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"QuickMeds: owner-aware teardown failed ({reason}).\n{ex}");
            }
        }

        /// <summary>C 娣疯鐗堢敤锛氭妸 animator 杩樺師鎺ㄨ繜鍒版敹灏惧姩鐢绘挱瀹岋紙HideWeaponComplete锛夈€?/summary>
        public static void RestoreAnimatorDeferredIfOwner(Player.MedsController controller, string source)
        {
            if (controller == null || !ReferenceEquals(controller, _controller))
                return;

            // IEventsConsumerOnWeapOut 也会在治疗动画事件中调用 HideWeaponComplete。
            // 会话仍在 Added/Started 时绝不能还原，否则 Current 速度会被打回 baseline，
            // 直到下一次 Tick（最长 0.25s）才补写 —— 这正是移动/站立切换时的“卡一下”。
            if (IsTracking &&
                (_awaitingEffect ||
                 (_currentEffect != null &&
                  (_currentEffect.State == EEffectState.Added || _currentEffect.State == EEffectState.Started))))
            {
                KirisameMedTiming.Client.Diag.MedTrace.Log("ANIM.RESTORE.SKIP",
                    $"source={source} active state={(_currentEffect == null ? "awaiting" : _currentEffect.State.ToString())} item={ItemName()}");
                return;
            }

            RestoreAnimatorIfOwned(source);
        }

        private static void ClearInternal(string reason, bool restoreAnimator = true)
        {
            Debug(
                $"CLEAR reason={reason} controller={Id(_controller)} item={ItemName()} " +
                $"effect={(_currentEffect == null ? "null" : EffectSummary(_currentEffect))} mult={Current:0.00}");
            KirisameMedTiming.Client.Diag.MedTrace.Log("QM.CLEAR",
                $"reason={reason} ctrl={Id(_controller)} item={ItemName()} applied={_animatorSpeedApplied} " +
                $"baseline={_animatorBaseline:0.000} lastWrite={_lastAnimatorWrite:0.000} restoreAnimator={restoreAnimator}");

            if (restoreAnimator)

            {

                RestoreAnimatorIfOwned($"clear:{reason}");

            }
            HealAutoCancel.Unwatch(reason);

            Current = 1f;
            _effectMultiplier = 1f;
            _currentEffect = null;
            _awaitingEffect = false;
            _item = null;
            _controller = null;
            _ownerPlayer = null;

            // 无论有没有走 restore 分支，动画相关记账都必须归零，
            // 否则下一场会跳过 baseline 采集、收尾时把旧值写回去。
            _animatorSpeedApplied = false;
            _animatorBaselineCaptured = false;
            _animatorBaseline = 1f;
            _lastAnimatorWrite = 1f;
            _delayScaledEffect = null;
            _delayOriginalDelay = 0f;
            _delayOriginalState = 0f;
        }

        private static float ReadAnimatorSpeed(Player.MedsController controller)
        {
            return controller?.FirearmsAnimator?.Animator?.speed ?? -1f;
        }

        private static string ItemName()
        {
            return _item?.TemplateId.ToString() ?? "none";
        }

        private static string MovementName(Player player)
        {
            return player?.MovementContext?.CurrentState?.Name.ToString() ?? "?";
        }

        private static string EffectSummary(ActiveHealthController.MedEffect effect)
        {
            if (effect == null)
                return "null";

            return $"id={effect.Id} state={effect.State} body={effect.BodyPart} " +
                   $"delay={effect.DelayTime:0.000} work={effect.WorkStateTime:0.000} " +
                   $"stateTime={effect.StateTime:0.000} elapsed={effect.StateCurrentTime:0.000} " +
                   $"item={effect.MedItem?.TemplateId.ToString() ?? "null"}";
        }

        private static string Id(object value)
        {
            return value == null ? "null" : RuntimeHelpers.GetHashCode(value).ToString("X8");
        }

        private static void Debug(string message)
        {
            // 2026-11-21：以前只认 QuickMeds 自己的调试开关（默认关），
            // 主插件 DebugLog 开着也看不到真路径日志，排查全靠猜。
            if (Plugin.LogHealSpeed || KirisameMedTiming.Client.Plugin.DebugLog.Value)
                Plugin.LogSource?.LogInfo("QuickMedsDBG: " + message);
        }
    }

    /// <summary>
    /// Samples local ownership and movement before EFT starts the next body-part application.
    /// </summary>
    internal class HealSpeedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(Player.MedsController.MedsInHandsOperation),
                nameof(Player.MedsController.MedsInHandsOperation.GoNextBodyPart));
        }

        [PatchPrefix]
        private static void Prefix(Player.MedsController.MedsInHandsOperation __instance)
        {
            try
            {
                var controller = HealSpeed.GetOperationController(__instance);
                // SPT 5.0 / IL2CPP: ItemHandsController._player 是 interop 属性（不是 CLR 字段），直接读。
                var player = controller == null ? null : controller._player;
                HealSpeed.Begin(player, controller);
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"QuickMeds: heal-session prefix failed.\n{ex}");
            }
        }
    }

    /// <summary>
    /// Applies the requested multiplier at MedEffect.Started. EFT's initial Added/start-delay phase
    /// has already been scaled at Init by MedEffectDelayPatch; Started then scales work timing and
    /// keeps the animation on the same target through public/network-aware APIs.
    /// </summary>
    internal class MedEffectStartedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(ActiveHealthController.MedEffect), "Started");
        }

        [PatchPostfix]
        private static void Postfix(ActiveHealthController.MedEffect __instance)
        {
            HealSpeed.OnEffectStarted(__instance);
        }
    }

    /// <summary>
    /// A 方案：在 MedEffect.Init(Item, amount) 阶段缩放起始延迟。
    /// 该回调发生在 Effect.Create 的 base.Init 之后、NextState/NetworkSyncAddEffect 之前，
    /// 因此 Fika 的 AddEffect 包会携带缩放后的 DelayTime。
    /// </summary>
    internal class MedEffectDelayPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(ActiveHealthController.MedEffect),
                "Init",
                new[] { typeof(Item), typeof(float) });
        }

        [PatchPrefix]
        private static void Prefix(ActiveHealthController.MedEffect __instance, Item item)
        {
            try
            {
                HealSpeed.ScaleInitialDelay(__instance, item);
            }
            catch (Exception ex)
            {
                KirisameMedTiming.Client.Diag.MedTrace.Log("EFF.DELAY.INIT.FAIL", ex.GetType().Name);
            }
        }
    }

    /// <summary>
    /// Captures only the exact local MedEffect returned by DoMedEffect. Timing is applied safely at
    /// MedEffect.Started; this hook keeps exact item/effect ownership and provides a zero-delay fallback.
    /// </summary>
    internal class DoMedEffectPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoMedEffect));
        }

        [PatchPostfix]
        private static void Postfix(
            ActiveHealthController __instance,
            Item item,
            IHealthEffect __result)
        {
            try
            {
                if (__result is ActiveHealthController.MedEffect effect)
                    HealSpeed.CaptureEffect(__instance, item, effect);
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"QuickMeds: MedEffect capture failed.\n{ex}");
            }
        }
    }

    /// <summary>
    /// Diagnostic-only observer for EFT's own SetUseTimeMultiplier. QuickMeds does not change this
    /// value, avoiding the old double-multiplication (e.g. 2.5 x 2.5 = 6.25) failure.
    /// </summary>
    internal class UseTimeMultiplierPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(FirearmsAnimator), nameof(FirearmsAnimator.SetUseTimeMultiplier));
        }

        [PatchPrefix]
        private static void Prefix(FirearmsAnimator __instance, float speed)
        {
            if (!Plugin.LogHealSpeed || !HealSpeed.OwnsAnimator(__instance))
                return;

            Plugin.LogSource?.LogInfo($"QuickMedsDBG: USETIME game={speed:0.000} passed-through");
        }
    }

    /// <summary>Event-driven movement retargeting; local player only.</summary>
    internal class MovementStateChangedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.MovementContextOnStateChanged));
        }

        [PatchPostfix]
        private static void Postfix(Player __instance)
        {
            try
            {
                if (ModEnvironment.IsLocalLivingPlayer(__instance))
                    HealSpeed.Retarget(__instance, "movement");
                // C 混血版：让手术动画也跟随移动倍率实时重算（未开启混血时该调用立即返回）
                KirisameMedTiming.Client.Patches.MedAnimatorSpeed.ReapplyForMovement();
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"QuickMeds: movement retarget hook failed.\n{ex}");
            }
        }
    }
}
