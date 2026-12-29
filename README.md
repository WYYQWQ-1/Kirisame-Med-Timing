# Kirisame Med Timing

> 本 mod 最初 fork 自 RZ-99 的 Direct Reload & Painless Meds，现独立维护，GUID 已改为 com.kirisame.medtiming。

SPT 5.0 用的医疗 / 手术时间与动画同步 mod（客户端 IL2CPP / BepInEx 6 / .NET 10，服务端 SPT 5.0；基于 v1.1.8 移植）。
作者：Kirisame dish ｜ 许可：MIT ｜ modGUID：`com.kirisame.medtiming`（客户端与服务端同 GUID）

## 功能

- **手术动画同步**：医疗 / 手术动画速度跟随实际治疗时间；手术技能缩短治疗时动画同步补偿，避免「治疗已完成、动画还在合包」。
- **批量手术**：一次使用手术包依次治疗所有黑肢（每个肢体消耗 1 点耐久）；取消未治好任何肢体的手术时可退还原版扣掉的耐久（默认关）。
- **服务端时间/配置**：医疗使用时间倍率、仅手术包、手术后保留血量、药物时长倍率；逐物品 / 分类 / 注射器 buff 的 JSON 覆盖（游戏内医疗物品编辑器可可视化编辑）。
- **移动限制**：用药 / 手术 / 夹板时的移动与冲刺开关。
- **治疗自动取消**：部位满血即结束治疗。

## 安装

把压缩包内容按目录覆盖到游戏根目录：

```
BepInEx\plugins\KirisameMedTiming\KirisameMedTiming.dll
SPT_Runtime\user\mods\KirisameMedTiming\KirisameMedTiming.Server.dll
SPT_Runtime\user\mods\KirisameMedTiming\package.json
SPT_Runtime\user\mods\KirisameMedTiming\config.json
SPT_Runtime\user\mods\KirisameMedTiming\config.sync-only-example.json
```

装完**重启服务端 + 游戏**。客户端配置在 `BepInEx\config\com.kirisame.medtiming.cfg`。

> 从旧版（RZMedTiming / `com.rz99.medtiming`）升级：把旧 cfg
> `BepInEx\config\com.rz99.medtiming.cfg` 复制为 `com.kirisame.medtiming.cfg` 以保留设置；
> 确认新目录可用后再删除旧的 `BepInEx\plugins\RZMedTiming\` 与 `SPT_Runtime\user\mods\RZMedTiming\`。

## 源码构建

```
dotnet build RZMedTiming.Client\RZMedTiming.csproj -c Release     # 产物 KirisameMedTiming.dll
dotnet build RZMedTiming.Server\RZMedTiming.Server.csproj -c Release  # 产物 KirisameMedTiming.Server.dll
```

## 许可与致谢

- 本 mod：MIT，见 [LICENSE](LICENSE)。
- 第三方项目与完整 MIT 许可声明：见 [ACKNOWLEDGEMENTS.md](ACKNOWLEDGEMENTS.md)
  （含 Direct Reload & Painless Meds (RZ-99) 与 BlackHawk's QuickMeds）。
