using Object = UnityEngine.Object;
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using EFT;
using KirisameMedTiming.Client.Patches;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace KirisameMedTiming.Client;

[BepInPlugin("com.kirisame.medtiming", "Kirisame Med Timing (Surgery)", Plugin.PluginVersion)]
public class Plugin : BasePlugin
{
	/// <summary>与 [BepInPlugin] 的 GUID 保持一致（旧值是 com.kirisame.medtiming.client，
	/// 与实际注册的 GUID 不符，导致 BepInDependency 找不到本插件）。</summary>
	public const string PluginGuid = "com.kirisame.medtiming";

	public const string PluginName = "Kirisame Med Timing (Surgery)";

	/// <summary>版本号单一来源：BepInPlugin 和启动横幅都从这里取。
	/// 必须是合法 System.Version（BepInEx 用 Version.Parse 校验，带 -suffix 会整插件被跳过）。</summary>
	public const string PluginVersion = "1.1.8";

	/// <summary>构建标记：只进日志，不进 [BepInPlugin] 版本号。</summary>
	public const string BuildTag = "dtrace5";

	internal static Plugin Instance = null;

	internal static ManualLogSource Log = null;

	public static ConfigEntry<bool> EnableMedAnimSync = null;

	public static ConfigEntry<float> MedAnimSpeedScale = null;

	public static ConfigEntry<float> ServerUseTimeMultiplier = null;

	public static ConfigEntry<bool> ServerSurgicalKitsOnly = null;

	public static ConfigEntry<float> ServerSurgicalKitMultiplier = null;

	public static ConfigEntry<float> ServerKeepMaxHealthPercent = null;

	public static ConfigEntry<bool> ServerKeepMaxHealth = null;

	public static ConfigEntry<float> ServerDrugBuffMultiplier = null;

	public static ConfigEntry<string> ItemOverridesJson = null;

	public static ConfigEntry<string> CategoryOverridesJson = null;

	public static ConfigEntry<string> InjectorBuffsJson = null;

	public static ConfigEntry<bool> AutoCancelHealWhenFull = null;

	public static ConfigEntry<KeyboardShortcut> EditorHotkey = null;

	public static ConfigEntry<bool> SurgicalKitOnly = null;

	public static ConfigEntry<bool> SkillAwareSurgerySync = null;

	public static ConfigEntry<float> SurgerySpeedBonusFallback = null;

	public static ConfigEntry<float> SurgerySpeedBonusManual = null;

	public static ConfigEntry<float> ExtraAnimScaleBig = null;
	public static ConfigEntry<float> ExtraAnimScaleSmall = null;

	internal static bool CurrentUseIsSurgicalKit;

	public static ConfigEntry<bool> EnableBatchSurgery = null;

	/// <summary>v1.1.2：手术在「一个肢体都没治好」时被取消/中断，是否退还原版扣掉的 1 点耐久（默认关=原版行为）。</summary>
	public static ConfigEntry<bool> RefundSurgeryOnCancel = null;

	public static ConfigEntry<bool> SprintWhileUsingMeds = null;

	public static ConfigEntry<bool> WalkWhileUsingSurgery = null;

	public static ConfigEntry<bool> SprintWhileUsingSurgery = null;

	internal static bool MovementPatchApplied;

	public static ConfigEntry<bool> DebugLog = null;

	internal static float CapturedSurgeryBonus = -1f;

	private static string? _cachedModFolder;

	private static bool _modFolderSearched;

	public override void Load()
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Expected Obj, but got Unknown
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Expected Obj, but got Unknown
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Expected Obj, but got Unknown
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Expected Obj, but got Unknown
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Expected Obj, but got Unknown
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Expected Obj, but got Unknown
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c3: Expected Obj, but got Unknown
		//IL_02f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Expected Obj, but got Unknown
		//IL_03bf: Unknown result type (might be due to invalid IL or missing references)
		Instance = this;
		Log = base.Log;
		EnableMedAnimSync = base.Config.Bind<bool>("1. 手术动画同步 | Surgery Animation", "启用动画同步 (Enable Animation Sync)", true, "让医疗/手术动画速度与治疗时间同步，避免「治疗已完成、动画还在合包」。\nMatches med/surgery animation speed to the treatment time.");
		MedAnimSpeedScale = base.Config.Bind<float>("1. 手术动画同步 | Surgery Animation", "基础动画倍率 (Base Animation Speed Scale)", 2f, new ConfigDescription("基础倍率 = 1 / 服务端 config.json 的 medUseTime multiplier。\n例如服务端 0.5（时间减半）这里填 2.0。技能感知校正会在此基础上自动微调。\nBase scale = 1 / server medUseTime multiplier (e.g. server 0.5 -> 2.0).", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.5f, 8f), Array.Empty<object>()));
		ServerUseTimeMultiplier = base.Config.Bind<float>("0. 服务端设置 | Server", "使用时间倍率 (Use-Time Multiplier)", 1f, new ConfigDescription("服务端医疗使用时间倍率：0.5=减半(快)、1.0=原版、>1=更慢。在客户端改这里即可，会同步给服务端；手术动画倍率也自动跟随此值。\nServer med use-time multiplier (0.5=half, 1.0=vanilla). Changing it here also updates the server.", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.1f, 3f), Array.Empty<object>()));
		ServerSurgicalKitsOnly = base.Config.Bind<bool>("0. 服务端设置 | Server", "仅手术包 (Surgical Kits Only)", true, "只对手术包调整使用时间；注射器/医疗包保持原版。");
		ServerSurgicalKitMultiplier = base.Config.Bind<float>("0. 服务端设置 | Server", "手术包专属倍率 (Surgical Kit Multiplier)", -1f, new ConfigDescription("手术包单独倍率；-1 = 用上面的全局倍率。", (AcceptableValueBase)(object)new AcceptableValueRange<float>(-1f, 3f), Array.Empty<object>()));
		ServerKeepMaxHealthPercent = base.Config.Bind<float>("0. 服务端设置 | Server", "手术后保留血量% (Keep Max HP %)", 100f, new ConfigDescription("100 = 手术后完全不掉血量。", (AcceptableValueBase)(object)new AcceptableValueRange<float>(1f, 100f), Array.Empty<object>()));
		ServerKeepMaxHealth = base.Config.Bind<bool>("0. 服务端设置 | Server", "手术后保留血量上限 (Keep Max HP after surgery)", false, "手术后【不掉血量上限】的独立开关。\n关掉 = 完全按原版逻辑：手术后该肢体血量上限会掉。\nMaster switch for keeping max HP after surgery. Off = vanilla (max HP drops after surgery).");
		ServerDrugBuffMultiplier = base.Config.Bind<float>("0. 服务端设置 | Server", "药物时长倍率 (Drug Buff x)", 1f, new ConfigDescription("药物正面效果（止痛/抗辐射等）持续时间倍率。", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.1f, 20f), Array.Empty<object>()));
		ItemOverridesJson = base.Config.Bind<string>("0. 服务端设置 | Server", "逐物品覆盖JSON (Per-Item Overrides)", "", "按物品 id 覆盖任意物品（含 mod 物品），例如：\n{\"5d02778e86f774203e7dedbe\":{\"hpResource\":10,\"useTimeMultiplier\":0.8},\n \"你的mod物品id\":{\"hpResource\":5,\"uses\":3,\"duration\":300}}\n可用字段：useTimeMultiplier / hpResource / hpResourceRate / duration / uses。留空=不用。");
		CategoryOverridesJson = base.Config.Bind<string>("0. 服务端设置 | Server", "分类覆盖JSON (Category Overrides)", "", "按分类覆盖所有该类物品（含 mod 物品），例如：\n{\"injectors\":{\"enable\":true,\"uses\":4},\"pills\":{\"enable\":true,\"duration\":600}}\n可用分类：allMedical / injectors / pills / medkits。留空=不用。");
		InjectorBuffsJson = base.Config.Bind<string>("0. 服务端设置 | Server", "注射器逐条覆盖JSON (Injector Buffs Overrides)", "", "由【医疗物品编辑器·注射器栏】自动写入；一般不用手改。\n格式：{\"物品id\":[{\"t\":\"buff类型\",\"d\":时长秒,\"p\":1}]}。留空=不用。");
		SurgicalKitOnly = base.Config.Bind<bool>("1. 手术动画同步 | Surgery Animation", "仅作用于手术包 (Surgical Kits Only)", true, "勾上后：只调整【手术包】（能修复黑肢的物品，CMS / Surv12 / Sanitar 等）的动画速度；\n注射器、医疗包等一律不碰，保持原版动画。强烈建议保持勾选。\nWhen on, only surgical kits (items that can restore blacked-out limbs) are affected.");
		SkillAwareSurgerySync = base.Config.Bind<bool>("1. 手术动画同步 | Surgery Animation", "按手术技能自动补偿 (Skill-Aware Sync)", true, "治疗黑肢时游戏会按「手术」技能 /(1+技能) 缩短治疗，但动画没补；本项把动画补回来，避免收包被切。\nWhen on, the animation is compensated for the treatment's /(1+Surgery skill) reduction on blacked-out limbs.");
		SurgerySpeedBonusFallback = base.Config.Bind<float>("1. 手术动画同步 | Surgery Animation", "技能加成兜底值 (Skill Bonus Fallback)", 0.4f, new ConfigDescription("当读不到玩家手术技能时使用的速度加成（0.4 = 满级 +40%）。\nSpeed bonus used when the player's Surgery skill cannot be read (0.4 = maxed).", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 1f), Array.Empty<object>()));
		SurgerySpeedBonusManual = base.Config.Bind<float>("1. 手术动画同步 | Surgery Animation", "手术速度加成-手动 (Surgery Speed Bonus, Manual)", -1f, new ConfigDescription("-1 = 自动读取玩家「手术」技能的当前加成；若自动读取失败或想固定，就填具体数字（0.4 = 满级 +40%）。\n-1 = auto-read the player's Surgery skill bonus; or set an explicit value (0.4 = maxed).", (AcceptableValueBase)(object)new AcceptableValueRange<float>(-1f, 1f), Array.Empty<object>()));
		ExtraAnimScaleBig = base.Config.Bind<float>("1. 手术动画同步 | Surgery Animation", "大手术包额外倍率 (Extra Scale - Big Kits)", 1f, new ConfigDescription("大手术包(Surv12 等)在自动结果上再乘的微调倍数。默认 1.0。\nExtra scale for large surgery kits, default 1.0.", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.5f, 2f), Array.Empty<object>()));
		ExtraAnimScaleSmall = base.Config.Bind<float>("1. 手术动画同步 | Surgery Animation", "小手术包额外倍率 (Extra Scale - Small Kits)", 0.96f, new ConfigDescription("小手术包(CMS 等)在自动结果上再乘的微调倍数。默认 1.0；小包略有不同步就调这里。\nExtra scale for small surgery kits, default 1.0.", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.5f, 2f), Array.Empty<object>()));
		EnableBatchSurgery = base.Config.Bind<bool>("2. 批量手术 | Batch Surgery", "启用批量手术 (Enable Batch Surgery)", false, "启用后：使用手术包（CMS / Surv12 / Sanitar）时，一次使用依次治疗所有残疾肢体，每个肢体消耗 1 点耐久。\nOne use of a surgical kit treats ALL blacked-out limbs (1 durability per limb).");
		RefundSurgeryOnCancel = base.Config.Bind<bool>("2. 批量手术 | Batch Surgery", "取消也退耐久 (Refund Durability On Cancel)", false, "默认关闭 = 保持原版行为。开启后：手术在「一个肢体都没治好」的情况下被右键取消 / 移动打断时，把原版扣掉的 1 点耐久退还给你（只影响被中断的手术）。\nOff (vanilla). When on, a surgery cancelled before healing anything refunds the 1 durability the base game consumed.");
		SprintWhileUsingMeds = base.Config.Bind<bool>("3. 移动限制 | Movement", "用药时可奔跑 (Sprint While Using Meds)", false, new ConfigDescription("用绷带/医疗包/药片/止痛时允许奔跑。手术包/夹板另有开关。\nRun while using bandages, medkits and pills.", null, new KirisameMedTiming.Client.Qm.ConfigurationManagerAttributes { Order = 3 }));
		WalkWhileUsingSurgery = base.Config.Bind<bool>("3. 移动限制 | Movement", "手术/夹板时可走路 (Walk While Using Splints or Surgery Kits)", false, new ConfigDescription("做手术或上夹板时允许移动，而不是全程站定。\nMove while splinting or doing surgery.", null, new KirisameMedTiming.Client.Qm.ConfigurationManagerAttributes { Order = 2 }));
		SprintWhileUsingSurgery = base.Config.Bind<bool>("3. 移动限制 | Movement", "手术/夹板时可冲刺 (Sprint While Using Splints or Surgery Kits)", false, new ConfigDescription("做手术/上夹板时允许奔跑（需先开上面的‘可走路’）。\nRun while splinting or doing surgery (requires the walk setting above).", null, new KirisameMedTiming.Client.Qm.ConfigurationManagerAttributes { Order = 1 }));
		AutoCancelHealWhenFull = base.Config.Bind<bool>("4. 治疗 | Healing", "部位满血后自动取消 (Auto-cancel when part is full)", true, "治疗的部位一旦满血就立刻结束这次治疗（不再把剩下的动画跑完）；\n断骨/夹板不取消；流血或资源耗尽按原逻辑处理。\nStop the heal the moment the treated body part is full.");
		EditorHotkey = base.Config.Bind<KeyboardShortcut>("0. 服务端设置 | Server", "打开编辑器的按键 (Editor Hotkey)", new KeyboardShortcut((KeyCode)288, Array.Empty<KeyCode>()), "游戏内按此键打开【医疗物品编辑器】：自动扫描所有医疗物品（含 mod），可视化填数字修改。\nPress this key in-game to open the Medical Item Editor.");
		DebugLog = base.Config.Bind<bool>("5. 调试 | Debug", "输出调试日志 (Debug Logging)", false, "排查问题时开启。\nEnable verbose logging for troubleshooting.");
		WriteClientOverrides();
		ServerUseTimeMultiplier.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		ServerSurgicalKitsOnly.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		ServerSurgicalKitMultiplier.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		ServerKeepMaxHealthPercent.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		ServerKeepMaxHealth.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		ServerDrugBuffMultiplier.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		ItemOverridesJson.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		CategoryOverridesJson.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		InjectorBuffsJson.SettingChanged += (object _, EventArgs _) =>
		{
			WriteClientOverrides();
		};
		TryEnable("MedAnimSpeed", () =>
		{
			((ModulePatch)new MedAnimSpeedPatch()).Enable();
		});
		TryEnable("MedsGoNextBodyPart", () =>
		{
			((ModulePatch)new MedsGoNextBodyPartPatch()).Enable();
		});
		// SPT 5.0 / IL2CPP: 批量手术不再给 BaseHealthController<T>.TryGetBodyPartToApply 打 Harmony 补丁。
		// 该泛型方法在 IL2CPP 里是共享原生体（ActiveHealthController.Effect 与 OfflineHealthController.Effect
		// 同一份机器码），detour 后仓库（OfflineHealthController）治疗会走 DMD 重建体 → 泛型实参不匹配 →
		// "Failed to compare two elements in the array" → 仓库治疗不可用/崩溃。
		// 现在 arm 挪到 MedsGoNextBodyPartPatch 的 GoNextBodyPart 前缀里（局内专用、非泛型），这里只留日志。
		Log.LogInfo((object)"[KirisameMedTiming] Patch enabled: BatchSurgery (armed from GoNextBodyPart prefix; no TryGetBodyPartToApply patch on SPT 5.0)");
		TryEnable("MedsUseProbe", () =>
		{
			((ModulePatch)new MedsUseProbePatch()).Enable();
		});
		TryEnable("MedsOpFinish", () =>
		{
			((ModulePatch)new MedsOpFinishPatch()).Enable();
		});
		// SPT 5.0：MedsInHandsOperation.Reset 与 Recorder/Grenade 共享原生体（RVA 0x7C7DA0），不再打补丁；
		// Finish / HideWeaponComplete / RemoveWithDelay.MoveNext 已覆盖本地收尾路径。
		TryEnable("MedsOpRemove", () =>
		{
			((ModulePatch)new MedsOpRemovePatch()).Enable();
		});
		// 诊断构建（dtrace）：只埋点，不改行为。抓满部位打断 / 手术同步失效的真实断点。
		TryEnable("Trace-Spawn", () =>
		{
			((ModulePatch)new KirisameMedTiming.Client.Diag.SpawnTracePatch()).Enable();
		});
		TryEnable("Trace-GoNextBodyPart", () =>
		{
			((ModulePatch)new KirisameMedTiming.Client.Diag.GoNextTracePatch()).Enable();
		});
		TryEnable("Trace-OnEffectRemoved", () =>
		{
			((ModulePatch)new KirisameMedTiming.Client.Diag.EffectRemovedTracePatch()).Enable();
		});
		if (ModEnvironment.IsHeadlessClient)
		{
			Log.LogInfo((object)"[KirisameMedTiming] Headless client detected - movement patches disabled.");
		}
		else if (ModEnvironment.IsMmgaInstalled)
		{
			Log.LogInfo((object)("[KirisameMedTiming] Detected Make Meds Great Again (" + ModEnvironment.MmgaGuid + "); leaving movement handling to it."));
		}
		else
		{
			TryEnable("HealingMovement", () =>
			{
				/* movement handled by merged QuickMeds PhysicalConditionPatch (correct splint detection + fail-open) */
				MovementPatchApplied = true;
			});
		}
		Log.LogInfo((object)("[KirisameMedTiming] Surgery animation mode = " + KirisameMedTiming.Client.Patches.SurgeryCompat.ModeName));
		if (!ModEnvironment.IsHeadlessClient)
		{
			try
			{
				KirisameMedTiming.Client.Qm.Plugin.Init(base.Config, base.Log);
				KirisameMedTiming.Client.Qm.Plugin.EnableAdaptiveOnly();
			}
			catch (Exception ex)
			{
				Log.LogError((object)("[KirisameMedTiming] QuickMeds subsystem init failed: " + ex));
			}
		}
		Log.LogInfo((object)("[KirisameMedTiming] Client plugin " + PluginVersion + "-" + BuildTag + " loaded — SPT 5.0 edition " + $"(animSync: {EnableMedAnimSync.Value}, kitOnly: {SurgicalKitOnly.Value}, " + $"base: {MedAnimSpeedScale.Value}, skillAware: {SkillAwareSurgerySync.Value}, " + $"extraBig: {ExtraAnimScaleBig.Value}, extraSmall: {ExtraAnimScaleSmall.Value}, batchSurgery: {EnableBatchSurgery.Value})"));
		if (!string.IsNullOrEmpty(BuildTag))
		{
			if (KirisameMedTiming.Client.Diag.MedTrace.Enabled)
			{
				Log.LogInfo((object)("[KirisameMedTiming] TRACE BUILD ACTIVE — look for [KMTTRACE] lines; this build also scales the MedEffect start delay"));
			}
			else
			{
				Log.LogInfo((object)("[KirisameMedTiming] TRACE BUILD present but OFF — enable 【5. 调试 | Debug】→ 输出调试日志 to get [KMTTRACE] lines"));
			}
		}
		try
		{
			AddComponent<ClientHost>();
		}
		catch (Exception ex)
		{
			Log.LogError("[KirisameMedTiming] Failed to create ClientHost: " + ex);
		}
	}

	public override bool Unload()
	{
		try { KirisameMedTiming.Client.Qm.Plugin.Shutdown(); } catch { }
		return true;
	}

	internal static void Tick()
	{
		try
		{
			KeyboardShortcut value = EditorHotkey.Value;
			if (value.IsDown())
			{
				MedicalItemsEditor.Toggle();
			}
		}
		catch
		{
		}
		try
		{
			// 动画速度复核（0.25s 节流，内部各自判断路径/会话）
			KirisameMedTiming.Client.Qm.HealSpeed.Tick();
			KirisameMedTiming.Client.Patches.MedAnimatorSpeed.Tick();
			KirisameMedTiming.Client.Qm.Plugin.TryBindMedicineSettingsWhenReady();
			// 诊断构建：1Hz 状态采样（[KMTTRACE] SAMPLE）
			if (KirisameMedTiming.Client.Diag.MedTrace.Enabled)
			{
				KirisameMedTiming.Client.Diag.MedTrace.SampleTick();
			}
		}
		catch
		{
		}
	}

	internal static void OnGui()
	{
		try
		{
			MedicalItemsEditor.Draw();
		}
		catch
		{
		}
	}

	/// <summary>
	/// SkillsExtended 兼容：它的 FirstAid 会缩短实际治疗时长（× (1 - FirstAidItemSpeedBuff)）。
	/// 我们覆盖了动画倍率，所以要按 1/(1-buff) 把它那部分缩时补回动画，两者才同步。
	/// 按「类型名含 SkillsExtended」搜索字段，避免 prepatch 改名字导致读不到。
	/// </summary>
	private static float _seBuff = float.NaN;
	private static bool _seDiagLogged;

	private static bool _seEnterLogged;

	internal static float SkillsExtendedFirstAidBuff(object playerHint = null)
	{
		if (!_seEnterLogged)
		{
			_seEnterLogged = true;
			Log.LogInfo((object)"[KirisameMedTiming] SE compat: entered SkillsExtendedFirstAidBuff()");
		}
		if (!float.IsNaN(_seBuff))
		{
			return _seBuff;
		}
		try
		{
			object obj = TrySkillManagerFromPlayer(playerHint) ?? FindSkillManager();
			if (obj == null)
			{
				if (!_seDiagLogged)
				{
					_seDiagLogged = true;
					Log.LogWarning((object)("[KirisameMedTiming] SE compat: SkillManager unavailable (playerHint=" + (playerHint == null ? "null" : playerHint.GetType().Name) + ")"));
				}
				return 0f;
			}
			Type st = obj.GetType();
			object mgr = null;
			foreach (FieldInfo f in st.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (f.FieldType.Name.IndexOf("SkillsExtended", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					mgr = f.GetValue(obj);
					break;
				}
			}
			foreach (PropertyInfo pr in st.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (mgr != null)
				{
					break;
				}
				if (pr.PropertyType.Name.IndexOf("SkillsExtended", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					mgr = pr.GetValue(obj);
				}
			}
			if (mgr == null)
			{
				if (!_seDiagLogged)
				{
					_seDiagLogged = true;
					Log.LogInfo((object)("[KirisameMedTiming] SkillsExtended not found on SkillManager (field/property scan) - compat off"));
				}
				_seBuff = 0f;
				return 0f;
			}

			Type t = mgr.GetType();
			object buffObj = null;
			foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (f.Name.IndexOf("FirstAidItemSpeed", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					buffObj = f.GetValue(mgr);
					break;
				}
			}
			float value = 0f;
			if (buffObj is float direct)
			{
				value = direct;
			}
			else if (buffObj != null)
			{
				Type bt = buffObj.GetType();
				object v = bt.GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(buffObj)
					?? bt.GetField("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(buffObj);
				if (v is float f2)
				{
					value = f2;
				}
			}
			if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f || value >= 1f)
			{
				value = 0f;
			}
			if (!_seDiagLogged)
			{
				_seDiagLogged = true;
				Log.LogInfo((object)("[KirisameMedTiming] SkillsExtended detected - FirstAidItemSpeedBuff=" + value.ToString("F3") + " -> animation x" + (1f / Math.Max(0.25f, 1f - value)).ToString("F3")));
			}
			_seBuff = value;
			return value;
		}
		catch (Exception ex)
		{
			if (!_seDiagLogged)
			{
				_seDiagLogged = true;
				Log.LogWarning((object)("[KirisameMedTiming] SE compat failed: " + ex.GetType().Name + ": " + ex.Message));
			}
		}
		return 0f;
	}


	/// <summary>从玩家对象（或 MedsController）反查 SkillManager。</summary>
	private static object? TrySkillManagerFromPlayer(object hint)
	{
		try
		{
			object cur = hint;
			for (int depth = 0; cur != null && depth < 4; depth++)
			{
				Type t = cur.GetType();
				object next = t.GetProperty("Profile", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(cur)
					?? t.GetProperty("Player", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(cur)
					?? t.GetField("_player", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(cur);
				if (next == null)
				{
					break;
				}
				object skills = next.GetType().GetProperty("Skills", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(next)
					?? next.GetType().GetProperty("SkillsInfo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(next);
				if (skills != null && HasSkillsExtended(skills))
				{
					return skills;
				}
				cur = next;
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool HasSkillsExtended(object skillManager)
	{
		try
		{
			Type t = skillManager.GetType();
			foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (f.FieldType.Name.IndexOf("SkillsExtended", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	public static float SurgerySkillSpeedBonus()
	{
		if (SurgerySpeedBonusManual.Value >= 0f)
		{
			return SurgerySpeedBonusManual.Value;
		}
		if (CapturedSurgeryBonus >= 0f)
		{
			return CapturedSurgeryBonus;
		}
		float num = TryReadSurgerySpeedBonus();
		if (num >= 0f)
		{
			return num;
		}
		return 0f; // 修复(P1)：读不到就按 0，不再回退 0.4（否则低等级玩家动画会被凭空加速 40%）
	}

	internal static float ReadSurgeryBonus(Player player)
	{
		try
		{
			object obj = typeof(Player).GetProperty("Skills", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(player);
			if (obj == null)
			{
				return -1f;
			}
			Type type = obj.GetType();
			object obj2 = type.GetField("SurgerySpeed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(obj) ?? type.GetProperty("SurgerySpeed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(obj);
			if (obj2 == null)
			{
				return -1f;
			}
			if (obj2 is float v)
			{
				return Normalize(v);
			}
			Type type2 = obj2.GetType();
			if (type2.GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(obj2) is float v2)
			{
				return Normalize(v2);
			}
			if (type2.GetField("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(obj2) is float v3)
			{
				return Normalize(v3);
			}
		}
		catch
		{
		}
		return -1f;
	}

	private static float TryReadSurgerySpeedBonus()
	{
		try
		{
			object obj = FindSkillManager();
			if (obj == null)
			{
				if (DebugLog.Value)
				{
					Log.LogWarning((object)"[KirisameMedTiming] SkillManager not found - using the fallback skill bonus.");
				}
				return -1f;
			}
			Type type = obj.GetType();
			object obj2 = null;
			if (type.GetProperty("Skills")?.GetValue(obj) is IEnumerable enumerable)
			{
				foreach (object item in enumerable)
				{
					Type type2 = item.GetType();
					object obj3 = (type2.GetProperty("Id") ?? type2.GetProperty("SkillId"))?.GetValue(item);
					if (obj3 != null && obj3.ToString() == "Surgery")
					{
						obj2 = item;
						break;
					}
				}
			}
			if (obj2 == null)
			{
				Type type3 = type.Assembly.GetType("ESkillId") ?? FindType("ESkillId");
				if (type3 != null && Enum.IsDefined(type3, "Surgery"))
				{
					object obj4 = Enum.Parse(type3, "Surgery");
					MethodInfo[] methods = type.GetMethods();
					bool flag = default;
					foreach (MethodInfo methodInfo in methods)
					{
						if (methodInfo.Name != "TryGetSkill")
						{
							continue;
						}
						ParameterInfo[] parameters = methodInfo.GetParameters();
						if (parameters.Length < 1 || parameters.Length > 2 || !parameters[0].ParameterType.IsAssignableFrom(type3))
						{
							continue;
						}
						object[] array = new object[parameters.Length];
						array[0] = obj4;
						object obj5 = methodInfo.Invoke(obj, array);
						if (parameters.Length == 2 && array[1] != null)
						{
							obj2 = array[1];
							break;
						}
						int num;
						if (parameters.Length == 1)
						{
							if (obj5 is bool)
							{
								flag = (bool)obj5;
								num = 1;
							}
							else
							{
								num = 0;
							}
						}
						else
						{
							num = 0;
						}
						if (((uint)num & (flag ? 1u : 0u)) != 0)
						{
							obj2 = ((methodInfo.ReturnType != typeof(bool)) ? obj5 : obj2);
							break;
						}
					}
				}
			}
			if (obj2 == null)
			{
				if (DebugLog.Value)
				{
					Log.LogWarning((object)"[KirisameMedTiming] Surgery skill not found - using the fallback bonus.");
				}
				return -1f;
			}
			float num2 = ExtractSurgerySpeedBonus(obj2);
			if (num2 >= 0f && DebugLog.Value)
			{
				Log.LogInfo((object)$"[KirisameMedTiming] Surgery speed bonus read = {num2:P1}");
			}
			return num2;
		}
		catch (Exception ex)
		{
			if (DebugLog.Value)
			{
				Log.LogWarning((object)("[KirisameMedTiming] Failed to read the Surgery skill: " + ex.Message));
			}
			return -1f;
		}
	}

	private static float ExtractSurgerySpeedBonus(object skill)
	{
		PropertyInfo[] properties = skill.GetType().GetProperties();
		foreach (PropertyInfo propertyInfo in properties)
		{
			object value = propertyInfo.GetValue(skill);
			if (value == null)
			{
				continue;
			}
			if (value.GetType().Name.Contains("FloatBuff") && propertyInfo.Name.Contains("Surgery") && value.GetType().GetProperty("Value")?.GetValue(value) is float v)
			{
				return Normalize(v);
			}
			if (!(value is IEnumerable enumerable) || !propertyInfo.Name.Contains("Buff"))
			{
				continue;
			}
			foreach (object item in enumerable)
			{
				Type type = item.GetType();
				if ((type.Name + " " + type.GetProperty("Type")?.GetValue(item)).Contains("SurgerySpeed") && (type.GetProperty("Value")?.GetValue(item) ?? type.GetProperty("FloatValue")?.GetValue(item)) is float v2)
				{
					return Normalize(v2);
				}
			}
		}
		return -1f;
	}

	private static float Normalize(float v)
	{
		float num = Math.Abs(v);
		if (num > 2f)
		{
			num /= 100f;
		}
		return Math.Min(num, 1f);
	}

	internal static float BaseAnimationScale()
	{
		float value = ServerUseTimeMultiplier.Value;
		if (!(value > 0f))
		{
			return MedAnimSpeedScale.Value;
		}
		return 1f / value;
	}

	private static string? ServerModFolder()
	{
		if (_modFolderSearched)
		{
			return _cachedModFolder;
		}
		_modFolderSearched = true;
		try
		{
			string text = Directory.GetParent(Application.dataPath)?.FullName;
			if (text == null)
			{
				return null;
			}
			string path = Path.Combine(text, "SPT_Runtime", "user", "mods");
			if (!Directory.Exists(path))
			{
				return null;
			}
			string[] directories = Directory.GetDirectories(path);
			foreach (string text2 in directories)
			{
				if (File.Exists(Path.Combine(text2, "KirisameMedTiming.Server.dll")))
				{
					_cachedModFolder = text2;
					return text2;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static string JsonOrEmpty(string s)
	{
		if (!string.IsNullOrWhiteSpace(s))
		{
			return s.Trim();
		}
		return "{}";
	}

	internal static void WriteClientOverrides()
	{
		try
		{
			string text = ServerModFolder();
			CultureInfo ci;
			if (text != null)
			{
				ci = CultureInfo.InvariantCulture;
				string text2 = ((ServerSurgicalKitMultiplier.Value > 0f) ? F(ServerSurgicalKitMultiplier.Value) : "null");
				string contents = "{\n  \"medUseTime\": { \"multiplier\": " + F(ServerUseTimeMultiplier.Value) + ", \"surgicalKitsOnly\": " + B(ServerSurgicalKitsOnly.Value) + ", \"surgicalKitMultiplier\": " + text2 + " },\n  \"surgery\": { \"enabled\": " + B(ServerKeepMaxHealth.Value) + ", \"keepMaxHealthPercent\": " + F(ServerKeepMaxHealthPercent.Value) + " },\n  \"drugBuffs\": { \"enabled\": true, \"multiplier\": " + F(ServerDrugBuffMultiplier.Value) + " },\n  \"categoryOverrides\": " + JsonOrEmpty(CategoryOverridesJson.Value) + ",\n  \"itemOverrides\": " + JsonOrEmpty(ItemOverridesJson.Value) + ",\n  \"injectorBuffs\": " + JsonOrEmpty(InjectorBuffsJson.Value) + "\n}\n";
				File.WriteAllText(Path.Combine(text, "client_overrides.json"), contents);
				if (DebugLog.Value)
				{
					Log.LogInfo((object)"[KirisameMedTiming] Wrote client_overrides.json (read by the server)");
				}
			}
			string F(float f)
			{
				return f.ToString(ci);
			}
		}
		catch (Exception ex)
		{
			if (DebugLog.Value)
			{
				Log.LogWarning((object)("[KirisameMedTiming] Failed to write client_overrides.json: " + ex.Message));
			}
		}
		static string B(bool b)
		{
			if (!b)
			{
				return "false";
			}
			return "true";
		}
	}

	private static object? FindSkillManager()
	{
		string[] array = new string[2] { "EFT.EftGamePlayerOwner", "EFT.GamePlayerOwner" };
		for (int i = 0; i < array.Length; i++)
		{
			Type type = FindType(array[i]);
			if (type == null)
			{
				continue;
			}
			MethodInfo[] methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.GetParameters().Length != 0 || methodInfo.ReturnType != type)
				{
					continue;
				}
				try
				{
					object obj = methodInfo.Invoke(null, null);
					object obj2 = obj?.GetType().GetProperty("Owner")?.GetValue(obj);
					object obj3 = obj2?.GetType().GetProperty("SkillManager")?.GetValue(obj2);
					if (obj3 != null)
					{
						return obj3;
					}
				}
				catch
				{
				}
			}
		}
		return null;
	}

	internal static Type? FindType(string name)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			try
			{
				Type type = assembly.GetType(name, throwOnError: false);
				if (type != null)
				{
					return type;
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private void TryEnable(string name, Action enable)
	{
		try
		{
			enable();
			Log.LogInfo((object)("[KirisameMedTiming] Patch enabled: " + name));
		}
		catch (Exception ex)
		{
			Log.LogError((object)("[KirisameMedTiming] Patch FAILED to enable: " + name + " — " + ex.Message));
		}
	}
}
