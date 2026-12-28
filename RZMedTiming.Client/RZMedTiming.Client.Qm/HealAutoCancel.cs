using EFT;
using EFT.Ballistics;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using System;

namespace KirisameMedTiming.Client.Qm
{
    internal static class HealAutoCancel
    {
        private static ActiveHealthController _subscribed;
        private static Item _item;
        private static bool _externalAnnounced;

        /// <summary>
        /// 外部自动取消 mod 有可能比 KMT 晚加载（BepInEx 按加载顺序注册插件），所以检测结果要等到
        /// 首次治疗调用 Watch() 时才算数。第一次发现它时补打这条 COMPAT 日志，方便确认让位已生效。
        /// </summary>
        internal static void AnnounceExternalAutoCancel()
        {
            if (_externalAnnounced)
                return;
            _externalAnnounced = true;
            Plugin.LogSource?.LogInfo(
                $"QuickMeds: COMPAT HealingAutoCancel detected guid={ModEnvironment.AutoCancelGuid} " +
                $"version={ModEnvironment.AutoCancelVersion}; internal auto-cancel disabled.");
        }

        public static void Watch(Player player, Item item)
        {
            if (!Plugin.AutoCancelWhenDone) { TraceSkip("setting-off"); return; }
            if (ModEnvironment.IsAutoCancelModInstalled)
            {
                AnnounceExternalAutoCancel();
                TraceSkip("external-mod");
                return;
            }
            if (!ModEnvironment.IsLocalLivingPlayer(player)) { TraceSkip("not-local-living"); return; }
            if (!Plugin.IsMedicineEnabled(item)) { TraceSkip("medicine-disabled"); return; }
            if (!HealSpeed.IsAutoCancelItem(item)) { TraceSkip("not-autocancel-item"); return; }

            var health = player.ActiveHealthController;
            if (health == null) { TraceSkip("no-health"); return; }

            if (ReferenceEquals(_subscribed, health))
            {
                _item = item;
                Debug($"AUTOCANCEL watch refresh item={ItemName(item)}");
                KirisameMedTiming.Client.Diag.MedTrace.Log("AUTOCANCEL.WATCH",
                    $"refresh (already subscribed) item={ItemName(item)}");
                return;
            }

            // ★ 必须在 Unwatch 之后才赋值：Unwatch 会把 _item 清空，
            //   旧顺序（先赋值再 Unwatch）会留下「订阅已建立但 _item == null」的空订阅，
            //   第一个治疗 tick 就因 IsMedicineEnabled(null)==false 自我摘除
            //   ⇒ 该次用药全程没有自动取消（表现为「治疗不取消 / 打断时好时坏」）。
            Unwatch("watch-switch");
            health.HealthChangedEvent += OnHealthChanged;
            _subscribed = health;
            _item = item;
            Debug($"AUTOCANCEL watch start item={ItemName(item)}");
            KirisameMedTiming.Client.Diag.MedTrace.Log("AUTOCANCEL.WATCH",
                $"SUBSCRIBED item={ItemName(item)} health={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(health):X8}");
        }

        private static void TraceSkip(string reason)
        {
            if (KirisameMedTiming.Client.Diag.MedTrace.Throttle("autocancel.skip." + reason, 3f))
                KirisameMedTiming.Client.Diag.MedTrace.Log("AUTOCANCEL.SKIP", $"watch refused: {reason}");
        }

        // 诊断节流 key 预生成，避免每次治疗 tick 做字符串拼接（约 10 次/秒）
        private static readonly string[] ThrottleKeys = BuildThrottleKeys("hchg.");
        private static readonly string[] KeepKeys = BuildThrottleKeys("hchg.keep.");

        private static string[] BuildThrottleKeys(string prefix)
        {
            string[] keys = new string[16];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = prefix + i;
            return keys;
        }

        private static string KeyOf(string[] table, EBodyPart bodyPart, string fallback)
        {
            int i = (int)bodyPart;
            return i >= 0 && i < table.Length ? table[i] : fallback;
        }

        public static void Unwatch(string reason = "teardown")
        {
            if (_subscribed == null)
            {
                _item = null;
                return;
            }

            _subscribed.HealthChangedEvent -= OnHealthChanged;
            Debug($"AUTOCANCEL watch stop reason={reason} item={ItemName(_item)}");
            KirisameMedTiming.Client.Diag.MedTrace.Log("AUTOCANCEL.UNWATCH",
                $"reason={reason} item={ItemName(_item)}");
            _subscribed = null;
            _item = null;
        }

        private static void OnHealthChanged(EBodyPart bodyPart, float amount, DamageInfo damageInfo)
        {
            try
            {
                if (damageInfo.DamageType != EDamageType.Medicine)
                    return;

                var health = _subscribed;
                if (health == null)
                    return;

                if (KirisameMedTiming.Client.Diag.MedTrace.Throttle(KeyOf(ThrottleKeys, bodyPart, "hchg.other"), 1f))
                {
                    string atMax = "?";
                    string broken = "?";
                    string bleeding = "?";
                    try { atMax = health.GetBodyPartHealth(bodyPart).AtMaximum.ToString(); } catch { }
                    try { broken = health.IsBodyPartBroken(bodyPart).ToString(); } catch { }
                    try { bleeding = IsBleeding(health, bodyPart).ToString(); } catch { }
                    KirisameMedTiming.Client.Diag.MedTrace.Log("HCHG",
                        $"body={bodyPart} amount={amount:0.00} dmg={damageInfo.DamageType} atMax={atMax} broken={broken} bleeding={bleeding} item={ItemName(_item)}");
                }

                // Per-medicine master OFF must stop QuickMeds auto-cancel from acting even if the
                // setting is changed while this application is already in progress.
                if (!Plugin.IsMedicineEnabled(_item))
                {
                    Unwatch("medicine-disabled");
                    return;
                }

                // Fracture treatment is finalized at the end of the application; never cut it short.
                if (health.IsBodyPartBroken(bodyPart))
                {
                    Debug($"AUTOCANCEL keep body={bodyPart} reason=fracture");
                    return;
                }

                string reason;
                if (!ShouldStop(health, bodyPart, out reason))
                {
                    if (KirisameMedTiming.Client.Diag.MedTrace.Throttle(KeyOf(KeepKeys, bodyPart, "hchg.keep.other"), 1f))
                        KirisameMedTiming.Client.Diag.MedTrace.Log("AUTOCANCEL.KEEP", $"body={bodyPart} why={reason} item={ItemName(_item)}");
                    return;
                }

                Debug($"AUTOCANCEL stop body={bodyPart} reason={reason} amount={amount:0.000} item={ItemName(_item)}");
                KirisameMedTiming.Client.Diag.MedTrace.Log("AUTOCANCEL.STOP",
                    $"body={bodyPart} reason={reason} amount={amount:0.00} -> RemoveMedEffect() item={ItemName(_item)}");
                // Keep EFT's normal progression: remove ONLY the current (now-full) effect so
                // OnEffectRemoved advances to the next queued limb (continuous healing) or Finishes.
                // Do NOT clear the body-part queue here, or continuous healing breaks.
                health.RemoveMedEffect();
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"QuickMeds: auto-cancel check failed; watcher removed safely.\n{ex}");
                Unwatch("exception");
            }
        }

        private static bool ShouldStop(ActiveHealthController health, EBodyPart bodyPart, out string reason)
        {
            if (_item != null &&
                _item.TryGetItemComponent<MedKitComponent>(out var medKit) &&
                medKit.HpResource <= 0f)
            {
                reason = "resource-empty";
                return true;
            }

            var partHealth = health.GetBodyPartHealth(bodyPart);
            if (!partHealth.AtMaximum)
            {
                reason = "not-full";
                return false;
            }

            if (IsBleeding(health, bodyPart))
            {
                reason = "still-bleeding";
                return false;
            }

            reason = "full";
            return true;
        }

        private static bool IsBleeding(ActiveHealthController health, EBodyPart bodyPart)
        {
            var effects = health.BodyPartEffects?.Effects;
            if (effects == null || !effects.TryGetValue(bodyPart, out var partEffects) || partEffects == null)
                return false;

            return partEffects.ContainsKey("LightBleeding") || partEffects.ContainsKey("HeavyBleeding");
        }

        private static string ItemName(Item item) => item?.TemplateId.ToString() ?? "none";

        private static void Debug(string message)
        {
            // 2026-11-22：以前只认 QuickMeds 自己的开关，主插件 DebugLog 开着也看不到自动取消的痕迹，
            // 排查时完全瞎。与 HealSpeed.Debug 对齐。
            if (Plugin.LogHealSpeed || KirisameMedTiming.Client.Plugin.DebugLog.Value)
                Plugin.LogSource?.LogInfo("QuickMedsDBG: " + message);
        }
    }
}
