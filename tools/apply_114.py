# -*- coding: utf-8 -*-
"""【历史·已应用】KirisameMedTiming（原 RZMedTiming）1.1.4：把日志消息英文化 + 版本号 1.1.3 -> 1.1.4。
只做精确子串替换，改完打印每处命中数，便于核对。
★ 第 27 项后：日志前缀已统一为 [KirisameMedTiming]；下面路径里的 RZMedTiming.Client/Server 是**源码目录名**（未改名）。"""
import io, os, sys

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(BASE)

# (文件, 原文片段, 英文片段)
REPL = [
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] 检测到 headless 客户端，移动补丁不启用。"',
  '"[KirisameMedTiming] Headless client detected - movement patches disabled."'),
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] 检测到 Make Meds Great Again (" + ModEnvironment.MmgaGuid + ")，移动功能交给它。"',
  '"[KirisameMedTiming] Detected Make Meds Great Again (" + ModEnvironment.MmgaGuid + "); leaving movement handling to it."'),
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] 手术动画模式 = "',
  '"[KirisameMedTiming] Surgery animation mode = "'),
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] SkillManager not found — 用兜底技能加成。"',
  '"[KirisameMedTiming] SkillManager not found - using the fallback skill bonus."'),
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] Surgery skill not found — 用兜底加成。"',
  '"[KirisameMedTiming] Surgery skill not found - using the fallback bonus."'),
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] 自动读取手术速度加成 = {num2:P1}"',
  '"[KirisameMedTiming] Surgery speed bonus read = {num2:P1}"'),
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] 读取手术技能失败: "',
  '"[KirisameMedTiming] Failed to read the Surgery skill: "'),
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] 已写出 client_overrides.json（供服务端读取）"',
  '"[KirisameMedTiming] Wrote client_overrides.json (read by the server)"'),
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"[KirisameMedTiming] 写 client_overrides.json 失败: "',
  '"[KirisameMedTiming] Failed to write client_overrides.json: "'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/BatchSurgeryPatch.cs",
  '"[KirisameMedTiming] 取消退耐久失败: "',
  '"[KirisameMedTiming] Refund-on-cancel failed: "'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/HealAutoCancel.cs",
  '"[KirisameMedTiming] 自动取消：已监听治疗 (物品="',
  '"[KirisameMedTiming] Auto-cancel: watching heal (item="'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/HealAutoCancel.cs",
  '"[KirisameMedTiming] 自动取消：{bodyPart} 已满，结束治疗"',
  '"[KirisameMedTiming] Auto-cancel: {bodyPart} is full - stopping the heal"'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/HealAutoCancel.cs",
  '"[KirisameMedTiming] 自动取消检查失败: "',
  '"[KirisameMedTiming] Auto-cancel check failed: "'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/MedAnimSpeedPatch.cs",
  '"[KirisameMedTiming] SetUseTimeMultiplier(参数，透传) 入参={speed:F3}"',
  '"[KirisameMedTiming] SetUseTimeMultiplier (pass-through) arg={speed:F3}"'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/MedAnimatorSpeed.cs",
  '"[KirisameMedTiming] SetAnimationSpeed(手术包) = {final:F3} (黑肢={isBlackedLimb}, 技能={Plugin.SurgerySkillSpeedBonus():P0}, 混血={hybridApplied})"',
  '"[KirisameMedTiming] SetAnimationSpeed (surgical kit) = {final:F3} (blackedLimb={isBlackedLimb}, skill={Plugin.SurgerySkillSpeedBonus():P0}, hybrid={hybridApplied})"'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/MedAnimatorSpeed.cs",
  '"[KirisameMedTiming] SetAnimationSpeed 异常: "',
  '"[KirisameMedTiming] SetAnimationSpeed failed: "'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/MedAnimatorSpeed.cs",
  '"[KirisameMedTiming] 手术动画实时重算 = {final:F3} (基准={_lastBase:F3} × 倍率)"',
  '"[KirisameMedTiming] Surgery animation recomputed = {final:F3} (base={_lastBase:F3} x scale)"'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/MedsGoNextBodyPartPatch.cs",
  '"[KirisameMedTiming] GoNextBodyPart 异常: "',
  '"[KirisameMedTiming] GoNextBodyPart failed: "'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/MedsUseProbePatch.cs",
  '"[KirisameMedTiming] 自动读取手术速度加成 = {Plugin.CapturedSurgeryBonus:P1} (来源 SkillManager.SurgerySpeed.Value)"',
  '"[KirisameMedTiming] Surgery speed bonus read = {Plugin.CapturedSurgeryBonus:P1} (source: SkillManager.SurgerySpeed.Value)"'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/MedsUseProbePatch.cs",
  '"[KirisameMedTiming] 手术速度读取失败 → 用兜底 {Plugin.SurgerySpeedBonusFallback.Value:P1}"',
  '"[KirisameMedTiming] Failed to read the Surgery speed bonus - using fallback {Plugin.SurgerySpeedBonusFallback.Value:P1}"'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/MedsUseProbePatch.cs",
  '"[KirisameMedTiming] 医疗物品开始使用: id="',
  '"[KirisameMedTiming] Medical item use started: id="'),
 ("RZMedTiming.Client/RZMedTiming.Client.Patches/SurgeryCompat.cs",
  '"[KirisameMedTiming] 手术包分类 tpl={item?.TemplateId} name={item?.Template?._name} 大包={large} 额外倍率={scale:F3}"',
  '"[KirisameMedTiming] Surgical kit classified tpl={item?.TemplateId} name={item?.Template?._name} large={large} extraScale={scale:F3}"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 已导出医疗物品清单 {list.Count - 1} 条 → medical_items.tsv"',
  '"[KirisameMedTiming] Exported medical item list: {list.Count - 1} entries -> medical_items.tsv"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 导出医疗物品清单失败："',
  '"[KirisameMedTiming] Failed to export the medical item list: "'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 分类覆盖已应用到 {num} 个医疗物品"',
  '"[KirisameMedTiming] Category overrides applied to {num} medical items"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 逐物品覆盖已应用到 {num} 个物品"',
  '"[KirisameMedTiming] Per-item overrides applied to {num} items"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 注射器增益/减益时长覆盖：{num} 条"',
  '"[KirisameMedTiming] Injector buff duration overrides: {num} entries"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 注射器逐条 buff 覆盖：{num} 条"',
  '"[KirisameMedTiming] Per-buff injector overrides: {num} entries"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 已导出注射器清单 {num} 根 → injector_buffs.json（buff 类型 {sortedSet.Count} 种）"',
  '"[KirisameMedTiming] Exported injector list: {num} injectors -> injector_buffs.json ({sortedSet.Count} buff types)"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 导出注射器清单失败："',
  '"[KirisameMedTiming] Failed to export the injector list: "'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] 已读取客户端 client_overrides.json（逐物品 {dictionary.Count} 条）"',
  '"[KirisameMedTiming] Read client_overrides.json from the client ({dictionary.Count} per-item entries)"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingServer.cs",
  '"[KirisameMedTiming] client_overrides.json 解析失败，改用 config.json："',
  '"[KirisameMedTiming] Failed to parse client_overrides.json - falling back to config.json: "'),
]

# 版本号：1.1.3 -> 1.1.4
VER = [
 ("RZMedTiming.Client/RZMedTiming.Client/Plugin.cs",
  '"RZ Med Timing (Surgery)", "1.1.3"',
  '"RZ Med Timing (Surgery)", "1.1.4"'),
 ("RZMedTiming.Server/package.json",
  '"version": "1.1.3"',
  '"version": "1.1.4"'),
 ("RZMedTiming.Server/RZMedTiming.Server/MedTimingMetadata.cs",
  'new Version("1.1.3", false)',
  'new Version("1.1.4", false)'),
]

def apply(items, label):
    cache, ok, bad = {}, 0, 0
    for rel, old, new in items:
        if rel not in cache:
            cache[rel] = io.open(rel, encoding="utf-8-sig").read()
            bom = io.open(rel, "rb").read(3) == b"\xef\xbb\xbf"
            cache[rel] = (cache[rel], bom)
        text, bom = cache[rel]
        n = text.count(old)
        if n == 0:
            if new in text:
                print(f"  = already applied: {rel} ({old[:40]}...)")
                ok += 1
            else:
                print(f"  x NOT FOUND [{label}] {rel}: {old[:50]}...")
                bad += 1
            continue
        text = text.replace(old, new)
        cache[rel] = (text, bom)
        ok += 1
    for rel, (text, bom) in cache.items():
        with io.open(rel, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f:
            f.write(text)
    print(f"  [{label}] applied {ok}, failed {bad}, files {len(cache)}")
    return bad

bad = apply(REPL, "日志英文化") + apply(VER, "版本号")
sys.exit(1 if bad else 0)
