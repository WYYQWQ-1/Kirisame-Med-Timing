using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KirisameMedTiming.Client.Qm
{
    internal static class Plugin
    {
        private static ConfigFile _config;

        private const string SectionMovement = "1. 移动限制 | Movement";
        private const string SectionHealing = "2. 治疗 | Healing";
        private const string SectionHealSpeed = "3. 治疗速度 | Healing Speed";
        private const string SectionMedicines = "4. 逐个药品开关 | Per-Medicine";
        private const string SectionDebug = "5. QuickMeds 调试 | Debug";

        public static ManualLogSource LogSource;

        private static bool _movementPatchApplied;
        private static bool _healSessionPatchApplied;
        private static bool _effectCapturePatchApplied;
        private static bool _effectStartedPatchApplied;
        private static bool _effectDelayPatchApplied;
        private static bool _movementRetargetPatchApplied;
        private static bool _teardownPatchesApplied;
        private static bool _adaptiveHealSpeedRuntimeDisabled;

        private static ConfigEntry<bool> _sprintWhileUsingMeds;
        private static ConfigEntry<bool> _walkWhileUsingSurgery;
        private static ConfigEntry<bool> _sprintWhileUsingSurgery;

        private static ConfigEntry<bool> _adaptiveHealSpeed;
        private static ConfigEntry<bool> _autoCancelWhenDone;
        private static ConfigEntry<bool> _logHealSpeed;
        private static ConfigEntry<bool> _allPillsEnabled;
        private static ConfigEntry<bool> _allInjectorsEnabled;
        private static ConfigEntry<float> _stillHealSpeed;
        private static ConfigEntry<float> _walkHealSpeed;
        private static ConfigEntry<float> _sprintHealSpeed;

        private static readonly Dictionary<string, ConfigEntry<bool>> MedicineEnabledSettings =
            new Dictionary<string, ConfigEntry<bool>>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, MedicineGroup> MedicineGroupCache =
            new Dictionary<string, MedicineGroup>(StringComparer.OrdinalIgnoreCase);

        private static readonly string[] InjectorUseTokens =
        {
            "injector", "injection", "syringe", "stimulator", "med_stimulator",
            "\\stim\\", "/stim/", "\\syringe", "/syringe"
        };

        private static readonly string[] PillUseTokens =
        {
            "pill", "pills", "tablet", "tablets", "capsule", "capsules"
        };

        private const string MorphineTemplateId = "544fb3f34bdc2d03748b456a";

        private static readonly HashSet<string> VanillaPillTemplateIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "544fb37f4bdc2dee738b4567", // Analgin
                "590c695186f7741e566b64a2", // Augmentin
                "5af0548586f7743a532b7e99"  // Ibuprofen
            };

        private static bool _medicineCatalogBound;

        public static bool SprintWhileUsingMeds =>
            _movementPatchApplied && KirisameMedTiming.Client.Plugin.SprintWhileUsingMeds.Value;

        public static bool WalkWhileUsingSurgery =>
            _movementPatchApplied && KirisameMedTiming.Client.Plugin.WalkWhileUsingSurgery.Value;

        public static bool SprintWhileUsingSurgery =>
            WalkWhileUsingSurgery &&
            _movementPatchApplied &&
            KirisameMedTiming.Client.Plugin.SprintWhileUsingSurgery.Value;

        public static bool AdaptiveHealSpeed =>
            !_adaptiveHealSpeedRuntimeDisabled && (_adaptiveHealSpeed?.Value ?? true);
        public static bool AutoCancelWhenDone => KirisameMedTiming.Client.Plugin.AutoCancelHealWhenFull.Value;
        public static bool LogHealSpeed => _logHealSpeed?.Value ?? false;
        public static float StillHealSpeed => _stillHealSpeed?.Value ?? 1.3f;
        public static float WalkHealSpeed => _walkHealSpeed?.Value ?? 1.0f;
        public static float SprintHealSpeed => _sprintHealSpeed?.Value ?? 0.8f;

        // Adaptive timing and animation are treated as one feature. No generic health-effect
        // factory is patched: the multiplier is applied at MedEffect.Started through EFT's own
        // network-aware AddWorkTime path, then movement changes retarget that exact effect.
        public static bool AdaptiveHealSpeedAvailable =>
            _healSessionPatchApplied &&
            _effectCapturePatchApplied &&
            _effectStartedPatchApplied &&
            _effectDelayPatchApplied &&
            _movementRetargetPatchApplied &&
            _teardownPatchesApplied;

        /// <summary>
        /// QuickMeds medicine gate. Pills share one category switch, injectors share one category
        /// switch, while medkits/medical/custom medicine retain exact per-template switches.
        /// The catalog is built from EFT's real ItemFactory after it is initialized, so custom
        /// medicine templates can still receive their own F12 toggle where individual control matters.
        /// </summary>
        public static bool IsMedicineEnabled(Item item)
        {
            if (item is not Meds || HealSpeed.IsFoodOrDrink(item))
                return false;

            // EFT has a legacy taxonomy quirk: Morphine is a Drugs item even though it is an
            // injector. Do not equate the runtime Drugs class with "pill". Classify by the
            // actual medicine/use template so Morphine and compatible syringe-style custom drugs
            // follow the injector master switch, while balms stay individually selectable.
            MedicineGroup group = ClassifyMedicineTemplate(item.Template);
            if (group == MedicineGroup.Injectors)
                return _allInjectorsEnabled?.Value ?? false;
            if (group == MedicineGroup.Pills)
                return _allPillsEnabled?.Value ?? false;

            string templateId = item.TemplateId.ToString();
            if (!string.IsNullOrEmpty(templateId) &&
                MedicineEnabledSettings.TryGetValue(templateId, out var entry) &&
                entry != null)
            {
                return entry.Value;
            }

            // Other medicine stays enabled by default if a custom template appears before/without
            // catalog binding. Food/drink were already rejected above.
            return true;
        }

        private static int _adaptiveFailureCount;

        /// <summary>
        /// 运行期失败善后：连续失败到阈值才真正钉死，且**绝不改写用户配置**。
        /// 2026-11-21 修复：旧实现在这里把 _adaptiveHealSpeed.Value 写成 false（等于替用户
        /// 关掉 F12 开关并落盘），一次异常就永久失效 —— 这就是"偶发一次、整局失效"的来源。
        /// </summary>
        /// <summary>启动期硬锁：关键 hook 没挂上，本会话直接不用自适应（不打故障计数）。</summary>
        public static void LockAdaptiveHealSpeedForSession(string reason)
        {
            _adaptiveHealSpeedRuntimeDisabled = true;
            LogSource?.LogWarning($"QuickMeds: adaptive speed locked for this session ({reason}); config untouched");
        }

        public static void DisableAdaptiveHealSpeed()
        {
            _adaptiveFailureCount++;
            if (_adaptiveFailureCount <= 5)
                LogSource?.LogWarning($"QuickMeds: adaptive speed fault #{_adaptiveFailureCount}; next medicine will retry");
            if (_adaptiveFailureCount < 3)
                return;
            _adaptiveHealSpeedRuntimeDisabled = true;
            LogSource?.LogWarning("QuickMeds: adaptive speed disabled for this session after 3 faults (config untouched)");
        }

        /// <summary>每次开始新的用药会话时重新上膛：清掉运行期闩锁，让失败只影响一次。</summary>
        public static void RearmAdaptiveHealSpeed()
        {
            _adaptiveHealSpeedRuntimeDisabled = false;
            _adaptiveFailureCount = 0;
        }

        public static void Init(ConfigFile config, ManualLogSource log)
        {
            LogSource = log;
            _config = config;

            if (ModEnvironment.IsHeadlessClient)
            {
                LogSource.LogInfo("QuickMeds: Fika headless client detected, plugin disabled.");
                return;
            }

            try
            {
                BindSettings();
            }
            catch (Exception ex)
            {
                LogSource.LogError(
                    "QuickMeds: settings could not be created. Safe defaults will be used where possible; " +
                    $"the F12 menu may be incomplete.\n{ex}");
            }

            try
            {
                EnablePatches();
            }
            catch (Exception ex)
            {
                LogSource.LogError($"QuickMeds: startup failed, plugin is inactive.\n{ex}");
                return;
            }

            // ItemFactory is created later than BepInEx plugins. Bind exact medicine-template
            // switches as soon as EFT has loaded the real template database.
            

            if (ModEnvironment.IsAutoCancelModInstalled)
            {
                LogSource.LogInfo(
                    $"QuickMeds: COMPAT HealingAutoCancel detected guid={ModEnvironment.AutoCancelGuid} " +
                    $"version={ModEnvironment.AutoCancelVersion}; internal auto-cancel disabled.");
            }

            if (ModEnvironment.IsContinuousHealingInstalled)
            {
                LogSource.LogInfo(
                    $"QuickMeds: COMPAT ContinuousHealing detected guid={ModEnvironment.ContinuousHealingGuid} " +
                    $"version={ModEnvironment.ContinuousHealingVersion}; chained MedEffect compatibility enabled.");
            }

            LogSource.LogInfo(
                $"QuickMeds: startup complete. movement={_movementPatchApplied} " +
                $"session={_healSessionPatchApplied} capture={_effectCapturePatchApplied} started={_effectStartedPatchApplied} " +
                $"retarget={_movementRetargetPatchApplied} teardown={_teardownPatchesApplied} " +
                $"adaptiveAvailable={AdaptiveHealSpeedAvailable}");
        }

        private static void BindSettings()
        {
            _adaptiveHealSpeed = _config.Bind(SectionHealSpeed, "自适应治疗速度 (Adaptive healing speed)", true,
                new ConfigDescription(
                    "【中文】随移动状态（站立/行走/冲刺）同时改变 治疗时间 与 动画速度，移动中实时生效；关=使用原版基础时间。\n\n" +
                    "Change medicine timing and its animation together based on movement.\n\n" +
                    "Turn off for normal medicine times. Use the sliders below to set the speeds.\n\n" +
                    "The per-medicine section lets you disable QuickMeds completely for individual medicine items. " +
                    "Food and drink are never affected.",
                    null, new ConfigurationManagerAttributes { Order = 100 }));

            _stillHealSpeed = _config.Bind(SectionHealSpeed, "速度-站立 (Speed - standing still)", 1.3f,
                new ConfigDescription(
                    "【中文】站立不动时的治疗速度：1.00=原速，2.00=两倍快，0.25=四倍慢。\n" + "Medicine speed while not moving. 1.00 is normal, 2.00 is twice as fast, 0.25 is four times slower.",
                    new AcceptableValueRange<float>(0.25f, 2.5f),
                    new ConfigurationManagerAttributes { Order = 99 }));

            _walkHealSpeed = _config.Bind(SectionHealSpeed, "速度-行走 (Speed - walking)", 1.0f,
                new ConfigDescription(
                    "【中文】行走时的治疗速度：1.00=原速。\n" + "Medicine speed while walking. 1.00 is normal speed.",
                    new AcceptableValueRange<float>(0.25f, 2.5f),
                    new ConfigurationManagerAttributes { Order = 98 }));

            _sprintHealSpeed = _config.Bind(SectionHealSpeed, "速度-冲刺 (Speed - sprinting)", 0.8f,
                new ConfigDescription(
                    "【中文】奔跑时的治疗速度；低于 1.00 会让施药更慢。\n\n" +
                    "Medicine speed while running. Below 1.00 makes the application take longer.\n\n" +
                    "Only matters if you can sprint while using that medicine.",
                    new AcceptableValueRange<float>(0.25f, 2.5f),
                    new ConfigurationManagerAttributes { Order = 97 }));

            // The config key intentionally changed in v1.1.7 because this setting no longer means
            // "every Drugs item". That also gives the corrected category its requested clean OFF
            // default even if an older test config saved the previous All pills switch as ON.
            _allPillsEnabled = _config.Bind(SectionMedicines, "所有药丸 (All pills)", false,
                new ConfigDescription(
                    "【中文】所有“药丸/片剂/胶囊”类药物的总开关。关=完全原版。\n" + "Master QuickMeds switch for medicines that actually use pill/tablet/capsule-style application. " +
                    "OFF leaves all pills fully vanilla. Balms and injectors are not included here.",
                    null, new ConfigurationManagerAttributes { Order = 100000, DispName = "所有药丸 (All pills)" }));

            _allInjectorsEnabled = _config.Bind(SectionMedicines, "所有注射器 (All injectors)", false,
                new ConfigDescription(
                    "【中文】所有“注射器/兴奋剂”的总开关（含兼容 mod 注射器）。关=完全原版。\n" + "Master QuickMeds switch for every injector/stimulator, including compatible modded injectors. " +
                    "OFF leaves all injectors fully vanilla. Default is OFF as the conservative compatibility choice.",
                    null, new ConfigurationManagerAttributes { Order = 99999 }));

            // Bind Debug after the medicine section so ConfigurationManager always renders Debug
            // as the last QuickMeds section. Use a fresh persisted key in v1.1.9 so old test configs
            // that had verbose logging enabled do not carry that state forward: debug is OFF by default.
            _logHealSpeed = _config.Bind(SectionDebug, "Debug logging v1.1.9", false,
                new ConfigDescription(
                    "【中文】QuickMeds 详细诊断日志（排查用）：归属、药品分类、物品/效果计时、移动重算、animator 读写、兼容与拆卸原因。\n" +
                    "Detailed QuickMeds diagnostics for bug reports: ownership, medicine classification, item/effect timing, " +
                    "movement retargets, animator writes/readback, compatibility and teardown reasons.",
                    null, new ConfigurationManagerAttributes { Order = 100, DispName = "调试日志 (Debug logging)" }));

            // F12 changes are live. If a speed/adaptive setting changes during a medicine use,
            // recalculate the current local session instead of carrying the old multiplier.
            _adaptiveHealSpeed.SettingChanged += (_, __) =>
            {
                if (_adaptiveHealSpeedRuntimeDisabled)
                {
                    // 2026-11-21：不再把用户开关按回 false（那是"写 cfg"，重启前无法恢复的元凶）。
                    // 只提示一句，本次会话不生效；用户可以在下一次启动后自然恢复。
                    LogSource?.LogWarning("QuickMeds: adaptive speed is disabled for this session; F12 toggle left untouched");
                    return;
                }

                HealSpeed.RefreshFromSettings("adaptive-setting");
            };
            _stillHealSpeed.SettingChanged += (_, __) => HealSpeed.RefreshFromSettings("still-setting");
            _walkHealSpeed.SettingChanged += (_, __) => HealSpeed.RefreshFromSettings("walk-setting");
            _sprintHealSpeed.SettingChanged += (_, __) => HealSpeed.RefreshFromSettings("sprint-setting");
            _allPillsEnabled.SettingChanged += (_, __) =>
                HealSpeed.RefreshFromSettingsIfCurrentItem(
                    "pills-master-toggle",
                    item => item != null && ClassifyMedicineTemplate(item.Template) == MedicineGroup.Pills);
            _allInjectorsEnabled.SettingChanged += (_, __) =>
                HealSpeed.RefreshFromSettingsIfCurrentItem(
                    "injectors-master-toggle",
                    item => item != null && ClassifyMedicineTemplate(item.Template) == MedicineGroup.Injectors);
        }

        private static float _nextBindTry;

        /// <summary>
        /// SPT 5.0/IL2CPP：BasePlugin 不是 MonoBehaviour，不能直接 StartCoroutine。
        /// 由 ClientHost.Update 每帧调用（内部 0.5s 节流），等 ItemFactory 就绪后绑定逐药品开关。
        /// </summary>
        public static void TryBindMedicineSettingsWhenReady()
        {
            if (_medicineCatalogBound)
                return;

            float now = UnityEngine.Time.unscaledTime;
            if (now < _nextBindTry)
                return;
            _nextBindTry = now + 0.5f;

            try
            {
                if (!Comfort.Common.Singleton<ItemFactory>.Instantiated)
                    return;

                var factory = Comfort.Common.Singleton<ItemFactory>.Instance;
                if (factory?.ItemTemplates == null || factory.ItemTemplates.Count == 0)
                    return;

                BindMedicineTemplateSettings();
            }
            catch (Exception ex)
            {
                _nextBindTry = now + 5f;
                LogSource?.LogError(
                    "QuickMeds: could not build per-medicine F12 settings. Runtime type fallbacks remain active.\n" + ex);
            }
        }

        /// <summary>插件卸载/场景销毁时清理静态状态。</summary>
        public static void Shutdown()
        {
            try { HealSpeed.ForceClear("shutdown"); } catch { }
            _patchesEnabled = false;
            _medicineCatalogBound = false;
        }

        private static void BindMedicineTemplateSettings()
        {
            if (_medicineCatalogBound)
                return;

            var templates = new List<MedicineTemplateInfo>();
            int pillTemplateCount = 0;
            int injectorTemplateCount = 0;

            foreach (var template in Singleton<ItemFactory>.Instance.ItemTemplates.Values)
            {
                // ItemFactory also exposes category/base nodes such as "Medical" and "MedKit".
                // They are not usable medicine items and should never become F12 rows.
                if (template == null || template._type != NodeType.Item)
                    continue;

                string kind;

                // Do not treat every DrugsTemplate as a pill. Morphine is a vanilla injector
                // stored under Drugs, and balm-type drugs are neither pills nor injectors.
                MedicineGroup group = ClassifyMedicineTemplate(template);
                if (group == MedicineGroup.Injectors)
                {
                    injectorTemplateCount++;
                    LogMedicineClassification(template, group);
                    continue;
                }
                if (group == MedicineGroup.Pills)
                {
                    pillTemplateCount++;
                    LogMedicineClassification(template, group);
                    continue;
                }

                if (template is DrugsTemplate)
                {
                    // Balm/ointment or an unknown custom Drugs template: keep it individually
                    // selectable rather than guessing that it is a pill.
                    kind = "药品/Drug";
                    LogMedicineClassification(template, MedicineGroup.Individual);
                }
                else if (template is MedKitTemplate)
                {
                    kind = "药包/MedKit";
                }
                else if (template is MedicalTemplate)
                {
                    kind = "医疗用品/Medical";
                }
                else if (template is MedsTemplate)
                {
                    // Custom medicine can use the generic Meds template directly.
                    kind = "药品/Medicine";
                }
                else
                {
                    continue;
                }

                string id = template.StringId;
                if (string.IsNullOrWhiteSpace(id))
                    continue;

                string name = GetMedicineDisplayName(template, id);
                templates.Add(new MedicineTemplateInfo(id, name, kind));
            }

            templates.Sort((a, b) =>
            {
                int kindCompare = string.Compare(a.Kind, b.Kind, StringComparison.OrdinalIgnoreCase);
                return kindCompare != 0
                    ? kindCompare
                    : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            int order = 90000;
            foreach (var info in templates)
            {
                if (MedicineEnabledSettings.ContainsKey(info.Id))
                    continue;

                // Keep the persisted config key stable and machine-safe by using the template ID,
                // while ConfigurationManager shows the readable medicine name in F12.
                string key = "Medicine " + info.Id;
                string displayName = $"{info.Kind} - {SanitizeConfigName(info.Name)}";
                var entry = _config.Bind(
                    SectionMedicines,
                    key,
                    true,
                    new ConfigDescription(
                        $"【中文】该药品（{info.Name}）的 QuickMeds 总开关：关=完全原版。\n" +
                        $"Master QuickMeds switch for this exact {info.Kind.ToLowerInvariant()} template ({info.Id}). " +
                        "OFF leaves this item fully vanilla: no QuickMeds movement override, adaptive timing/animation, or auto-cancel. " +
                        "ON uses the global Movement/Healing speed settings; auto-cancel still only applies where appropriate.",
                        null,
                        new ConfigurationManagerAttributes { Order = order--, DispName = displayName }));

                string capturedId = info.Id;
                entry.SettingChanged += (_, __) =>
                    HealSpeed.RefreshFromSettingsIfCurrentItem(
                        "medicine-master-toggle:" + capturedId,
                        item => string.Equals(item?.TemplateId.ToString(), capturedId, StringComparison.OrdinalIgnoreCase));

                MedicineEnabledSettings.Add(info.Id, entry);
            }

            _medicineCatalogBound = true;

            LogSource.LogInfo(
                $"QuickMeds: medicine F12 list ready. individualTemplates={MedicineEnabledSettings.Count}, " +
                $"pillsGrouped={pillTemplateCount}, injectorsGrouped={injectorTemplateCount}. " +
                "Reopen F12 if it was already open while the list was created.");
        }

        private static void NormalizeSurgerySprintDependency()
        {
            if (_walkWhileUsingSurgery == null || _sprintWhileUsingSurgery == null)
                return;

            if (!_walkWhileUsingSurgery.Value && _sprintWhileUsingSurgery.Value)
                _sprintWhileUsingSurgery.Value = false;
        }

        private static void DrawSurgerySprintToggle(ConfigEntryBase entry)
        {
            bool dependencyEnabled = _walkWhileUsingSurgery?.Value ?? true;
            bool previousGuiEnabled = GUI.enabled;
            GUI.enabled = previousGuiEnabled && dependencyEnabled;

            bool current = entry?.BoxedValue is bool value && value;
            bool updated = GUILayout.Toggle(current, current ? "Enabled" : "Disabled", GUILayout.ExpandWidth(true));

            if (dependencyEnabled && updated != current && entry != null)
                entry.BoxedValue = updated;

            GUI.enabled = previousGuiEnabled;
        }

        private enum MedicineGroup
        {
            Individual,
            Pills,
            Injectors
        }

        private static MedicineGroup ClassifyMedicineTemplate(ItemTemplate template)
        {
            if (template == null)
                return MedicineGroup.Individual;

            string templateId = template.StringId;
            if (!string.IsNullOrEmpty(templateId) &&
                MedicineGroupCache.TryGetValue(templateId, out var cached))
            {
                return cached;
            }

            MedicineGroup group = ClassifyMedicineTemplateCore(template);
            if (!string.IsNullOrEmpty(templateId))
                MedicineGroupCache[templateId] = group;

            return group;
        }

        private static MedicineGroup ClassifyMedicineTemplateCore(ItemTemplate template)
        {
            if (template is StimulatorTemplate)
                return MedicineGroup.Injectors;

            if (template is not DrugsTemplate)
                return MedicineGroup.Individual;

            // Morphine is a vanilla legacy injector stored under Drugs instead of Stimulator.
            // Keep its exact ID as a stable fallback, then use use-form signals for compatible
            // custom Drugs templates. Unknown Drugs fail safely to an individual F12 switch.
            if (string.Equals(template.StringId, MorphineTemplateId, StringComparison.OrdinalIgnoreCase))
                return MedicineGroup.Injectors;

            string signature = BuildMedicineUseSignature(template);
            if (ContainsAny(signature, InjectorUseTokens))
                return MedicineGroup.Injectors;

            if (VanillaPillTemplateIds.Contains(template.StringId) || ContainsAny(signature, PillUseTokens))
                return MedicineGroup.Pills;

            return MedicineGroup.Individual;
        }

        private static string BuildMedicineUseSignature(ItemTemplate template)
        {
            if (template == null)
                return string.Empty;

            // Some valid EFT/custom medicine templates intentionally omit Prefab or UsePrefab.
            // Never let a cosmetic grouping heuristic abort the whole per-medicine F12 catalog.
            return string.Concat(
                template.Prefab?.path ?? string.Empty, "|",
                template.UsePrefab?.path ?? string.Empty, "|",
                template.ItemSound ?? string.Empty, "|",
                template._name ?? string.Empty);
        }

        private static bool ContainsAny(string value, string[] tokens)
        {
            if (string.IsNullOrEmpty(value) || tokens == null)
                return false;

            foreach (string token in tokens)
            {
                if (value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }

        private static void LogMedicineClassification(ItemTemplate template, MedicineGroup group)
        {
            if (!LogHealSpeed || template == null)
                return;

            LogSource?.LogInfo(
                $"QuickMedsDBG: MEDCLASS id={template.StringId} name={template._name ?? "?"} group={group} " +
                $"sound={template.ItemSound ?? "-"} usePrefab={template.UsePrefab?.path ?? "-"}");
        }

        private static string GetMedicineDisplayName(ItemTemplate template, string fallbackId)
        {
            try
            {
                string localized = template?.NameLocalizationKey.Localized(null);
                if (!string.IsNullOrWhiteSpace(localized) &&
                    !string.Equals(localized, template.NameLocalizationKey, StringComparison.OrdinalIgnoreCase))
                {
                    return localized;
                }
            }
            catch
            {
                // Localization is cosmetic. Fall back to the internal name if locale services are unavailable.
            }

            if (!string.IsNullOrWhiteSpace(template?._name))
                return template._name;

            return string.IsNullOrWhiteSpace(fallbackId) ? "Medicine" : fallbackId;
        }

        private static string SanitizeConfigName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "Medicine";

            return value
                .Replace('=', '-')
                .Replace('\r', ' ')
                .Replace('\n', ' ')
                .Replace('\t', ' ')
                .Trim();
        }

        /// <summary>
        /// KirisameMedTiming merge: enable the adaptive healing-speed engine plus the movement-condition
        /// patch (which replaces KirisameMedTiming's older HealingMovementPatch).
        /// </summary>
        public static void EnableAdaptiveOnly()
        {
            // 2026-11-21：Init() 已经 EnablePatches() 过一遍；这里只是"并入方的入口"，
            // 再挂一遍会让同一批 Harmony patch 重复（每肢多一次 Begin / 日志成对重复）。
            if (_patchesEnabled)
            {
                LogSource?.LogInfo("QuickMeds: patches already enabled; skip duplicate mount");
                return;
            }
            EnablePatches();
        }

        private static bool _patchesEnabled;

        public static void EnablePatches()
        {
            if (_patchesEnabled)
                return;

            // Always install the movement hook when MMGA is absent. The prefix is cheap and reads
            // settings live, so enabling a movement option in F12 no longer requires a restart.
            if (ModEnvironment.IsMmgaInstalled)
            {
                LogSource?.LogInfo(
                    $"QuickMeds: Make Meds Great Again detected ({ModEnvironment.MmgaGuid}). " +
                    "Leaving movement features to it; healing features remain independent.");
            }
            else
            {
                _movementPatchApplied = TryEnable("movement", new PhysicalConditionPatch());
            }

            bool finishPatch = TryEnable("healing finished", new HealingFinishedPatch());
            bool removePatch = TryEnable("healing removed", new HealingRemovedPatch());
            _teardownPatchesApplied = finishPatch && removePatch;

            _healSessionPatchApplied = TryEnable("heal session tracking", new HealSpeedPatch());
            _effectCapturePatchApplied = TryEnable("heal effect capture", new DoMedEffectPatch());
            _effectStartedPatchApplied = TryEnable("heal effect started timing/animation", new MedEffectStartedPatch());
            _effectDelayPatchApplied = TryEnable("heal start-delay scaling", new MedEffectDelayPatch());

            // Diagnostic-only observer. QuickMeds does not multiply EFT's own use-time parameter.
            TryEnable("heal animation diagnostics", new UseTimeMultiplierPatch());
            _movementRetargetPatchApplied = TryEnable("heal speed follows movement", new MovementStateChangedPatch());

            // 收包完成时把动画还原（原先只在 EnableAdaptiveOnly 里挂，而那段永远早退 ⇒ 从没挂上过）
            TryEnable("hide-weapon-complete animator restore", new HideWeaponCompletePatch());

            if (!AdaptiveHealSpeedAvailable)
            {
                LockAdaptiveHealSpeedForSession("critical hook missing");
                LogSource?.LogError(
                    "QuickMeds: adaptive heal speed unavailable because a critical hook failed. " +
                    "It stays off for this session; your F12 toggle is left as-is. " +
                    "Movement and auto-cancel can continue where available.");
            }
            else
            {
                _adaptiveHealSpeedRuntimeDisabled = false;
            }

            _patchesEnabled = true;
        }

        private static bool TryEnable(string description, SPTushonka.Reflection.Patching.ModulePatch patch)
        {
            try
            {
                patch.Enable();
                LogSource.LogInfo($"QuickMeds: {description} enabled.");
                return true;
            }
            catch (Exception ex)
            {
                LogSource.LogError(
                    $"QuickMeds: could not enable {description}; only that dependent feature is disabled.\n{ex}");
                return false;
            }
        }

        private sealed class MedicineTemplateInfo
        {
            public MedicineTemplateInfo(string id, string name, string kind)
            {
                Id = id;
                Name = name;
                Kind = kind;
            }

            public string Id { get; }
            public string Name { get; }
            public string Kind { get; }
        }
    }
}
