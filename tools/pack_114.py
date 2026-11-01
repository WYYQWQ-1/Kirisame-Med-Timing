# -*- coding: utf-8 -*-
"""KirisameMedTiming 1.1.4 打包 + 部署。

产物：
  dist/KirisameMedTiming-v1.1.4.zip          完整包（客户端 + 服务端 + docs）
  dist/KirisameMedTiming-v1.1.4-source.zip   源码包（去 bin/obj）

部署（游戏目录，需先关闭服务端/游戏）：
  BepInEx\\plugins\\KirisameMedTiming\\KirisameMedTiming.dll
  SPT_Runtime\\user\\mods\\KirisameMedTiming\\KirisameMedTiming.Server.dll
  SPT_Runtime\\user\\mods\\KirisameMedTiming\\package.json
  SPT_Runtime\\user\\mods\\KirisameMedTiming\\config.sync-only-example.json
  SPT_Runtime\\user\\mods\\KirisameMedTiming\\config.json（沿用现有配置，不覆盖用户设置）

★ 第 27 项：包名/目录/modGUID 已改为 KirisameMedTiming / com.kirisame.medtiming。
  源码目录名仍沿用旧名（RZMedTiming.Client / RZMedTiming.Server），只有程序集输出名变了。
"""
import io, json, os, shutil, sys, zipfile, hashlib

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

ROOT = r"C:\Users\32674\OneDrive\Documents\deepseek-harness\default-workspace"
SRC = os.path.join(ROOT, "fix", "RZMedTiming-1.1.4")
DIST = os.path.join(ROOT, "dist")
GAME = r"D:\PureEFTv4.1\EFTv4.1"
PRODUCT = "KirisameMedTiming"          # 发布包 / 部署目录名
CLI_DLL_NAME = "KirisameMedTiming.dll"
SRV_DLL_NAME = "KirisameMedTiming.Server.dll"
PKG_JSON_SRC = os.path.join(SRC, "RZMedTiming.Server", "package.json")
# 版本号单一来源 = package.json（不再写死，避免和源码版本漂移）
VER = json.load(io.open(PKG_JSON_SRC, encoding="utf-8-sig"))["version"]

cli_dll = os.path.join(SRC, "RZMedTiming.Client", "bin", "Release", "netstandard2.1", CLI_DLL_NAME)
srv_dll = os.path.join(SRC, "RZMedTiming.Server", "bin", "Release", "net10.0", SRV_DLL_NAME)
pkg_json = os.path.join(SRC, "RZMedTiming.Server", "package.json")
docs = {
    "README.md": os.path.join(SRC, "README.md"),
    "LICENSE": os.path.join(SRC, "LICENSE"),
    "ACKNOWLEDGEMENTS.md": os.path.join(SRC, "ACKNOWLEDGEMENTS.md"),
}

# 配置沿用用户现有的：优先新部署目录，其次旧部署目录，最后任一旧打包目录里的那份
cfg_candidates = [
    os.path.join(GAME, "SPT_Runtime", "user", "mods", PRODUCT, "config.json"),
    os.path.join(GAME, "SPT_Runtime", "user", "mods", "RZMedTiming", "config.json"),
]
_pkgroot = os.path.join(ROOT, "pkg-rz")
if os.path.isdir(_pkgroot):
    for _d in sorted(os.listdir(_pkgroot)):
        if _d.startswith("RZMedTiming-v") or _d.startswith(PRODUCT + "-v"):
            cfg_candidates.append(os.path.join(_pkgroot, _d, "SPT_Runtime", "user", "mods", "RZMedTiming", "config.json"))
            cfg_candidates.append(os.path.join(_pkgroot, _d, "SPT_Runtime", "user", "mods", PRODUCT, "config.json"))
cfg_src = next((p for p in cfg_candidates if os.path.exists(p)), None)

required = [cli_dll, srv_dll, pkg_json] + list(docs.values())
for p in required:
    if not os.path.exists(p):
        raise SystemExit("缺文件: " + p)
if cfg_src is None:
    raise SystemExit("缺 config.json（先部署一次旧包，或手动指定）：" + " / ".join(cfg_candidates))

STAGE = os.path.join(ROOT, "pkg-rz", f"{PRODUCT}-v{VER}")
if os.path.isdir(STAGE):
    # 目录有时被资源管理器/杀软占住 ⇒ 删不掉就原地复用（复制会覆盖同名文件）
    shutil.rmtree(STAGE, ignore_errors=True)
os.makedirs(STAGE, exist_ok=True)

files = {
    rf"BepInEx\plugins\{PRODUCT}\{CLI_DLL_NAME}": cli_dll,
    rf"SPT_Runtime\user\mods\{PRODUCT}\{SRV_DLL_NAME}": srv_dll,
    rf"SPT_Runtime\user\mods\{PRODUCT}\package.json": pkg_json,
    rf"SPT_Runtime\user\mods\{PRODUCT}\config.json": cfg_src,
    rf"SPT_Runtime\user\mods\{PRODUCT}\config.sync-only-example.json": os.path.join(SRC, "config.sync-only-example.json"),
}
# docs 放包根
for name, path in docs.items():
    files[name] = path

for rel, src in files.items():
    dst = os.path.join(STAGE, rel)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    shutil.copy2(src, dst)
    print(f"  staged {rel}  {os.path.getsize(dst):,} B")

# 完整包
os.makedirs(DIST, exist_ok=True)
full = os.path.join(DIST, f"{PRODUCT}-v{VER}.zip")
with zipfile.ZipFile(full, "w", zipfile.ZIP_DEFLATED) as z:
    for rel in files:
        z.write(os.path.join(STAGE, rel), rel.replace("\\", "/"))
print(f"  完整包 {full}  {os.path.getsize(full)//1024} KB  sha256={hashlib.sha256(open(full,'rb').read()).hexdigest()}")

# 源码包（去 bin/obj/dll/pdb）
srcz = os.path.join(DIST, f"{PRODUCT}-v{VER}-source.zip")
with zipfile.ZipFile(srcz, "w", zipfile.ZIP_DEFLATED) as z:
    for dirpath, dirs, fs in os.walk(SRC):
        dirs[:] = [d for d in dirs if d.lower() not in ("bin", "obj")]
        for f in fs:
            p = os.path.join(dirpath, f)
            rel = os.path.relpath(p, SRC)
            if rel.lower().endswith((".dll", ".pdb")):
                continue
            z.write(p, (f"{PRODUCT}/" + rel).replace("\\", "/"))
print(f"  源码包 {srcz}  {os.path.getsize(srcz)//1024} KB")

# 部署
tgt = {
    cli_dll: os.path.join(GAME, "BepInEx", "plugins", PRODUCT, CLI_DLL_NAME),
    srv_dll: os.path.join(GAME, "SPT_Runtime", "user", "mods", PRODUCT, SRV_DLL_NAME),
    pkg_json: os.path.join(GAME, "SPT_Runtime", "user", "mods", PRODUCT, "package.json"),
    os.path.join(SRC, "config.sync-only-example.json"): os.path.join(GAME, "SPT_Runtime", "user", "mods", PRODUCT, "config.sync-only-example.json"),
}
for src, dst in tgt.items():
    try:
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copy2(src, dst)
        print(f"  部署 {dst}  {os.path.getsize(dst):,} B")
    except PermissionError:
        print(f"  X {dst} 被占用（游戏/服务端开着？）")
