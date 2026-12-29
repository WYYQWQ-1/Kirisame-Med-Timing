using System.Text.Json.Serialization;

namespace KirisameMedTiming.Server;

/// <summary>
/// 医疗包耐久同步（服务端）：
/// 用户用物品编辑器改过 hpResource 后，商人购买 / 战利品 / 空投 / 任务奖励 / BOT / 跳蚤 / Fence
/// 等来源新生成的医疗包需要补上/拉满 upd.MedKit.HpResource，否则客户端会显示旧的耐久。
/// </summary>
public class MedKitDurabilitySettings
{
	/// <summary>总开关，默认开启。</summary>
	[JsonPropertyName("enabled")]
	public bool Enabled { get; set; } = true;

	/// <summary>对 itemOverrides 里改过耐久的物品，把 BOT / 跳蚤 / Fence 生成的随机耐久拉满（默认开启）。</summary>
	[JsonPropertyName("forceFullForOverridden")]
	public bool ForceFullForOverridden { get; set; } = true;

	/// <summary>启动时把存档里已有的、改过耐久但缺 MedKit 段的医疗包补满（默认开启）。</summary>
	[JsonPropertyName("fixExistingProfileItems")]
	public bool FixExistingProfileItems { get; set; } = true;
}