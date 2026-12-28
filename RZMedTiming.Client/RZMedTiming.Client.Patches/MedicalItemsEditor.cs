using Object = UnityEngine.Object;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using EFT;
using UnityEngine;

namespace KirisameMedTiming.Client.Patches;

internal static class MedicalItemsEditor
{
	private sealed class BuffRow
	{
		public string Type = "";

		public string Dur = "";

		public string Val = "0";

		public string Delay = "0";

		public string Skill = "";

		public bool Enabled = true;

		public bool Pos;

		public string OrigDur = "";

		public string OrigVal = "0";

		public string OrigDelay = "0";

		public string OrigSkill = "";

		public bool OrigEnabled = true;
	}

	private sealed class Row
	{
		public string Id = "";

		public string Category = "";

		public string UseTime = "";

		public string HpResource = "";

		public string Rate = "";

		public string Duration = "";

		public string BuffPos = "1";

		public string BuffNeg = "1";

		public bool StopLight;

		public bool StopHeavy;

		public bool FixFracture;

		public bool FixBlacked;

		public bool PainKiller;

		public bool RadFix;

		public List<BuffRow> Buffs = new List<BuffRow>();

		public string NewType = "";

		public string NewDur = "60";

		public string NewVal = "0";

		public string NewDelay = "0";

		public string NewSkill = "";

		public string OrigUseTime = "";

		public string OrigHpResource = "";

		public string OrigRate = "";

		public string OrigDuration = "";

		public string OrigBuffPos = "1";

		public string OrigBuffNeg = "1";

		public bool OrigStopLight;

		public bool OrigStopHeavy;

		public bool OrigFixFracture;

		public bool OrigFixBlacked;

		public bool OrigPainKiller;

		public bool OrigRadFix;

		private string? _name;

		public void CaptureOrig()
		{
			OrigUseTime = UseTime;
			OrigHpResource = HpResource;
			OrigRate = Rate;
			OrigDuration = Duration;
			OrigBuffPos = BuffPos;
			OrigBuffNeg = BuffNeg;
			OrigStopLight = StopLight;
			OrigStopHeavy = StopHeavy;
			OrigFixFracture = FixFracture;
			OrigFixBlacked = FixBlacked;
			OrigPainKiller = PainKiller;
			OrigRadFix = RadFix;
		}

		public string Name()
		{
			if (_name != null)
			{
				return _name;
			}
			try
			{
				_name = LocalizationExtensions.Localized(Id + " Name", (string)null);
			}
			catch
			{
			}
			if (string.IsNullOrWhiteSpace(_name))
			{
				_name = Id;
			}
			return _name;
		}
	}

	internal static bool Visible;

	private static readonly List<Row> Rows = new List<Row>();

	private static string _status = "";

	private static string _filter = "";

	private static int _tab;

	private static Vector2 _scroll;

	private static Rect _rect = new Rect(40f, 50f, 1420f, 700f);

	private static string? _tsvPath;

	private static readonly List<string> KnownTypes = new List<string>();

	private static string _hoverTip = "";

	private static string _typeDropRow = "";

	private static string _skillDropKey = "";

	private static Vector2 _dlScroll;

	private static readonly List<string> Skills = new List<string>
	{
		"Strength", "Endurance", "Vitality", "Health", "StressResistance", "Metabolism", "Immunity", "Perception", "Intellect", "Attention",
		"Charisma", "Memory", "MagDrills", "AimDrills", "Assault", "DMR", "Sniper", "Pistol", "SMG", "Shotgun",
		"LMG", "HMG", "Launcher", "Melee", "Throwing", "Troubleshooting", "FirstAid", "FieldMedicine", "Surgery", "CovertMovement",
		"Search", "Sniping", "ProneMovement", "LightVests", "HeavyVests", "WeaponModding", "AdvancedModding", "NightOps", "SilentOps", "Lockpicking",
		"Barter", "Crafting", "HideoutManagement"
	};

	private static readonly Dictionary<string, string> BuffZh = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["HealthRate"] = "生命回复",
		["SkillRate"] = "技能增幅",
		["MaxStamina"] = "体力上限",
		["StaminaRate"] = "体力恢复",
		["StaminaDrainRate"] = "体力消耗",
		["WeightLimit"] = "负重上限",
		["EnergyRate"] = "能量恢复",
		["HydrationRate"] = "水分恢复",
		["HandsTremor"] = "手部颤抖(减)",
		["QuantumTunnelling"] = "量子隧穿(减)",
		["Antidote"] = "解毒",
		["BodyTemperature"] = "体温",
		["Poison"] = "中毒(减)",
		["DamageModifier"] = "受伤倍率(减)",
		["AttackSpeed"] = "攻击速度",
		["LootSpeed"] = "搜刮速度",
		["PainKiller"] = "止痛",
		["MaxHealth"] = "生命上限",
		["BloodLoss"] = "失血",
		["Fracture"] = "骨折",
		["LightBleeding"] = "轻度流血",
		["HeavyBleeding"] = "重度流血",
		["Berserk"] = "狂暴",
		["UnknownToxin"] = "未知毒素(减)",
		["ImmunityBooster"] = "免疫提升",
		["Regeneration"] = "再生",
		["Surgery"] = "手术",
		["Perception"] = "感知",
		["BotSound"] = "隐匿(减噪)"
	};

	private static readonly Dictionary<string, string> BuffDesc = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["HealthRate"] = "生命值回复速度（每秒回血）。值越大回得越快。",
		["SkillRate"] = "技能升级速度提升。",
		["MaxStamina"] = "体力（冲刺）上限提升。",
		["StaminaRate"] = "体力恢复速度提升。",
		["StaminaDrainRate"] = "体力消耗速率（负值=消耗更快）。",
		["WeightLimit"] = "负重上限提升。",
		["EnergyRate"] = "能量（饥饿）值恢复/下降速率。",
		["HydrationRate"] = "水分恢复/下降速率。",
		["HandsTremor"] = "副作用：手部颤抖，影响瞄准稳定性。",
		["QuantumTunnelling"] = "副作用：量子隧穿，视野模糊/画面扭曲。",
		["Antidote"] = "解毒：抵抗毒素伤害。",
		["BodyTemperature"] = "体温变化。",
		["Poison"] = "中毒（持续掉血），减益。",
		["DamageModifier"] = "受到的伤害倍率（负值=减伤）。",
		["AttackSpeed"] = "近战/攻击速度。",
		["LootSpeed"] = "搜刮（翻箱）速度。",
		["PainKiller"] = "止痛：一段时间内不受疼痛影响。",
		["MaxHealth"] = "生命上限变化。",
		["BloodLoss"] = "失血（持续掉血），减益。",
		["Fracture"] = "骨折。",
		["LightBleeding"] = "轻度流血。",
		["HeavyBleeding"] = "重度流血。",
		["Berserk"] = "狂暴：部分属性大幅提升（Obdolbos）。",
		["UnknownToxin"] = "未知毒素，减益。",
		["ImmunityBooster"] = "免疫提升：降低中毒概率。",
		["Regeneration"] = "缓慢再生。",
		["Perception"] = "感知提升。",
		["BotSound"] = "降低被 AI 察觉/噪音。"
	};

	private static readonly HashSet<string> PositiveTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "HealthRate", "SkillRate", "MaxStamina", "StaminaRate", "WeightLimit" };

	private static bool NeedsSkill(string type)
	{
		return type.IndexOf("Skill", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static string Zh(string type)
	{
		if (!BuffZh.TryGetValue(type, out string value))
		{
			return type;
		}
		return value;
	}

	private static string ZhEn(string type)
	{
		if (!BuffZh.ContainsKey(type))
		{
			return type;
		}
		return BuffZh[type] + " (" + type + ")";
	}

	private static string Tip(string type)
	{
		if (!BuffDesc.TryGetValue(type, out string value))
		{
			return "booru buff 类型：" + type;
		}
		return value;
	}

	internal static void Toggle()
	{
		Visible = !Visible;
		if (Visible)
		{
			Reload();
		}
	}

	internal static void Reload()
	{
		Rows.Clear();
		_status = "";
		_tsvPath = null;
		try
		{
			string text = FindTsv();
			if (text == null)
			{
				_status = "找不到 medical_items.tsv —— 请先启动一次 SPT 服务端生成清单。/ Start the SPT server once first.";
				return;
			}
			string[] array = File.ReadAllLines(text);
			for (int i = 1; i < array.Length; i++)
			{
				string[] array2 = array[i].Split('\t');
				if (array2.Length >= 4 && !string.IsNullOrWhiteSpace(array2[0]))
				{
					Row row = new Row
					{
						Id = array2[0].Trim(),
						Category = array2[1],
						UseTime = ((array2.Length > 2) ? array2[2] : ""),
						HpResource = ((array2.Length > 3) ? array2[3] : ""),
						Rate = ((array2.Length > 4) ? array2[4] : ""),
						Duration = ((array2.Length > 5) ? array2[5] : ""),
						StopLight = Flag(array2, 6),
						StopHeavy = Flag(array2, 7),
						FixFracture = Flag(array2, 8),
						FixBlacked = Flag(array2, 9),
						PainKiller = Flag(array2, 10),
						RadFix = Flag(array2, 11),
						BuffPos = ((array2.Length > 12 && !string.IsNullOrWhiteSpace(array2[12])) ? array2[12].Trim() : "1"),
						BuffNeg = ((array2.Length > 13 && !string.IsNullOrWhiteSpace(array2[13])) ? array2[13].Trim() : "1")
					};
					row.CaptureOrig();
					Rows.Add(row);
				}
			}
			LoadInjectorBuffs();
			_status = $"已扫描到 {Rows.Count} 个医疗物品（框里是当前数值，直接改即可）/ Scanned {Rows.Count} items.";
		}
		catch (Exception ex)
		{
			_status = "读取失败 / Failed: " + ex.Message;
		}
	}

	private static bool Flag(string[] c, int i)
	{
		if (c.Length > i)
		{
			return c[i].Trim() == "1";
		}
		return false;
	}

	private static void LoadInjectorBuffs()
	{
		try
		{
			string text = FindTsv();
			if (text == null)
			{
				return;
			}
			string? directoryName = Path.GetDirectoryName(text);
			string path = Path.Combine(directoryName, "injector_buffs.json");
			KnownTypes.Clear();
			string path2 = Path.Combine(directoryName, "buff_types.tsv");
			if (File.Exists(path2))
			{
				string[] array = File.ReadAllLines(path2);
				foreach (string text2 in array)
				{
					if (!string.IsNullOrWhiteSpace(text2))
					{
						KnownTypes.Add(text2.Trim());
					}
				}
			}
			Dictionary<string, List<BuffRow>> dictionary = new Dictionary<string, List<BuffRow>>();
			if (File.Exists(path))
			{
				dictionary = ParseInjectorBuffs(File.ReadAllText(path));
			}
			Dictionary<string, List<BuffRow>> dictionary2 = ParseInjectorBuffs(Plugin.InjectorBuffsJson.Value);
			foreach (Row row in Rows)
			{
				if (dictionary.TryGetValue(row.Id, out var value))
				{
					row.Buffs = new List<BuffRow>();
					foreach (BuffRow item in value)
					{
						row.Buffs.Add(new BuffRow
						{
							Type = item.Type,
							Dur = item.Dur,
							Val = item.Val,
							Delay = item.Delay,
							Skill = item.Skill,
							Enabled = item.Enabled,
							Pos = item.Pos
						});
					}
				}
				if (dictionary2.TryGetValue(row.Id, out var value2))
				{
					for (int j = 0; j < value2.Count; j++)
					{
						if (j < row.Buffs.Count)
						{
							if (!string.IsNullOrEmpty(value2[j].Type))
							{
								row.Buffs[j].Type = value2[j].Type;
							}
							row.Buffs[j].Dur = value2[j].Dur;
							row.Buffs[j].Val = value2[j].Val;
							row.Buffs[j].Delay = value2[j].Delay;
							row.Buffs[j].Skill = value2[j].Skill;
							row.Buffs[j].Enabled = value2[j].Enabled;
						}
						else
						{
							row.Buffs.Add(new BuffRow
							{
								Type = value2[j].Type,
								Dur = value2[j].Dur,
								Val = value2[j].Val,
								Delay = value2[j].Delay,
								Skill = value2[j].Skill,
								Enabled = value2[j].Enabled,
								Pos = PositiveTypes.Contains(value2[j].Type)
							});
						}
					}
				}
				foreach (BuffRow buff in row.Buffs)
				{
					buff.OrigDur = buff.Dur;
					buff.OrigVal = buff.Val;
					buff.OrigDelay = buff.Delay;
					buff.OrigSkill = buff.Skill;
					buff.OrigEnabled = buff.Enabled;
				}
				if (row.Category == "injector" && string.IsNullOrEmpty(row.NewType) && KnownTypes.Count > 0)
				{
					row.NewType = KnownTypes[0];
				}
			}
		}
		catch
		{
		}
	}

	private static Dictionary<string, List<BuffRow>> ParseInjectorBuffs(string? json)
	{
		Dictionary<string, List<BuffRow>> dictionary = new Dictionary<string, List<BuffRow>>();
		if (string.IsNullOrWhiteSpace(json))
		{
			return dictionary;
		}
		int i = 0;
		try
		{
			SkipWs(json, ref i);
			if (i >= json.Length || json[i] != '{')
			{
				return dictionary;
			}
			for (i++; i < json.Length; i++)
			{
				SkipWs(json, ref i);
				if ((i < json.Length && json[i] == '}') || json[i] != '"')
				{
					break;
				}
				string key = ReadString(json, ref i);
				SkipWs(json, ref i);
				if (i < json.Length && json[i] == ':')
				{
					i++;
				}
				SkipWs(json, ref i);
				List<BuffRow> list = new List<BuffRow>();
				if (i < json.Length && json[i] == '[')
				{
					for (i++; i < json.Length; i++)
					{
						SkipWs(json, ref i);
						if (i < json.Length && json[i] == ']')
						{
							i++;
							break;
						}
						if (i < json.Length && json[i] == '{')
						{
							i++;
							BuffRow buffRow = new BuffRow();
							for (; i < json.Length; i++)
							{
								SkipWs(json, ref i);
								if (i < json.Length && json[i] == '}')
								{
									i++;
									break;
								}
								if (json[i] != '"')
								{
									break;
								}
								string key2 = ReadString(json, ref i);
								SkipWs(json, ref i);
								if (i < json.Length && json[i] == ':')
								{
									i++;
								}
								string raw = ReadPrimitive(json, ref i);
								ApplyBuffField(buffRow, key2, raw);
								SkipWs(json, ref i);
								if (i >= json.Length || json[i] != ',')
								{
									if (i < json.Length && json[i] == '}')
									{
										i++;
									}
									break;
								}
							}
							list.Add(buffRow);
						}
						SkipWs(json, ref i);
						if (i >= json.Length || json[i] != ',')
						{
							if (i < json.Length && json[i] == ']')
							{
								i++;
							}
							break;
						}
					}
				}
				dictionary[key] = list;
				SkipWs(json, ref i);
				if (i >= json.Length || json[i] != ',')
				{
					if (i < json.Length && json[i] != '}')
					{
					}
					break;
				}
			}
		}
		catch
		{
		}
		return dictionary;
	}

	private static void ApplyBuffField(BuffRow b, string key, string raw)
	{
		string text = raw.Trim().Trim('"');
		switch (key)
		{
		case "t":
			b.Type = text;
			break;
		case "d":
			b.Dur = text;
			break;
		case "v":
			b.Val = text;
			break;
		case "dl":
			b.Delay = text;
			break;
		case "s":
			b.Skill = text;
			break;
		case "p":
			// 只有 p 才代表「启用/on」开关。
			// 【修复】原来 case "p": case "pos": 共用同一段，导致原版条目里的 "pos":0
			// （本意是「负面效果」，不是「禁用」）被误读成 Enabled=false，
			// 于是编辑器每行都显示未勾选，保存时就写出 "p":0 → 游戏里显示「概率 0」
			// 且服务端 ApplyInjectorBuffOverrides 会跳过该条 buff。
			b.Enabled = text != "0" && !string.Equals(text, "false", StringComparison.OrdinalIgnoreCase);
			break;
		case "pos":
			b.Pos = text == "1" || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
			break;
		}
	}

	private static string SerializeInjectorBuffs(Dictionary<string, List<BuffRow>> data)
	{
		StringBuilder stringBuilder = new StringBuilder("{");
		bool flag = true;
		foreach (KeyValuePair<string, List<BuffRow>> datum in data)
		{
			if (datum.Value.Count == 0)
			{
				continue;
			}
			if (!flag)
			{
				stringBuilder.Append(',');
			}
			flag = false;
			stringBuilder.Append('"').Append(datum.Key).Append("\":[");
			for (int i = 0; i < datum.Value.Count; i++)
			{
				if (i > 0)
				{
					stringBuilder.Append(',');
				}
				BuffRow buffRow = datum.Value[i];
				stringBuilder.Append("{\"t\":\"").Append(buffRow.Type).Append("\",\"d\":")
					.Append(Num(buffRow.Dur))
					.Append(",\"v\":")
					.Append(Num(buffRow.Val))
					.Append(",\"dl\":")
					.Append(Num(buffRow.Delay))
					.Append(",\"s\":\"")
					.Append(buffRow.Skill ?? "")
					.Append("\",\"pos\":")
					.Append(buffRow.Pos ? "1" : "0");
				// 【修复】原版 26 根针 / 161 条 stim buff 里「0 条」带 "p" 字段。
				// 游戏本体把 "p":0 渲染成「概率 0」，服务端也会因 Enabled=false 跳过该 buff。
				// 因此只在「主动禁用」时才写出 "p":0；默认启用时不写（= 原版写法）。
				if (!buffRow.Enabled)
				{
					stringBuilder.Append(",\"p\":0");
				}
				stringBuilder.Append('}');
			}
			stringBuilder.Append(']');
		}
		stringBuilder.Append('}');
		return stringBuilder.ToString();
	}

	private static string Num(string? s)
	{
		return ParseNum(s).GetValueOrDefault().ToString(CultureInfo.InvariantCulture);
	}

	private static string? FindTsv()
	{
		if (_tsvPath != null && File.Exists(_tsvPath))
		{
			return _tsvPath;
		}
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
			for (int i = 0; i < directories.Length; i++)
			{
				string text2 = Path.Combine(directories[i], "medical_items.tsv");
				if (File.Exists(text2))
				{
					_tsvPath = text2;
					return text2;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	internal static void Draw()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected Obj, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Expected Obj, but got Unknown
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		if (Visible)
		{
			KeyboardShortcut value = Plugin.EditorHotkey.Value;
			string text = ((object)value.MainKey/*cast due to constrained. prefix*/).ToString();
			_hoverTip = "";
			_rect = GUILayout.Window(9912345, _rect, (GUI.WindowFunction)DrawWindow, "医疗物品编辑器 / Medical Item Editor   (" + text + " 开关 / toggle)", Array.Empty<GUILayoutOption>());
			if (!string.IsNullOrEmpty(_hoverTip) && Event.current != null)
			{
				Vector2 mousePosition = Event.current.mousePosition;
				Vector2 val = GUI.skin.box.CalcSize(new GUIContent(_hoverTip));
				GUI.Box(new Rect(mousePosition.x + 16f, mousePosition.y + 16f, val.x + 18f, val.y + 12f), _hoverTip);
			}
		}
	}

	private static void HoverAfter(string tip)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		if (Event.current != null)
		{
			Rect lastRect = GUILayoutUtility.GetLastRect();
			Vector2 mousePosition = Event.current.mousePosition;
			if (lastRect.Contains(mousePosition) || lastRect.Contains(new Vector2(mousePosition.x - _rect.x, mousePosition.y - _rect.y)))
			{
				_hoverTip = tip;
			}
		}
	}

	private static void DrawBuffList(Row r)
	{
		//IL_0808: Unknown result type (might be due to invalid IL or missing references)
		//IL_082d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0832: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0746: Unknown result type (might be due to invalid IL or missing references)
		//IL_076b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0770: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < r.Buffs.Count; i++)
		{
			BuffRow buffRow = r.Buffs[i];
			string text = r.Id + "#" + i;
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Space(24f);
			string text2 = (buffRow.Pos ? "增益/buff" : "减益/debuff");
			string text3 = (string.IsNullOrEmpty(buffRow.Skill) ? "" : ("  [技能:" + buffRow.Skill + "]"));
			GUILayout.Label("• [" + text2 + "] " + ZhEn(buffRow.Type) + text3 + " — " + Tip(buffRow.Type), new GUILayoutOption[1] { GUILayout.Width(500f) });
			HoverAfter(Tip(buffRow.Type));
			GUILayout.Label("时长(秒)", new GUILayoutOption[1] { GUILayout.Width(56f) });
			buffRow.Dur = GUILayout.TextField(buffRow.Dur ?? "", new GUILayoutOption[1] { GUILayout.Width(64f) });
			GUILayout.Label("数值", new GUILayoutOption[1] { GUILayout.Width(34f) });
			buffRow.Val = GUILayout.TextField(buffRow.Val ?? "0", new GUILayoutOption[1] { GUILayout.Width(64f) });
			GUILayout.Label("延迟", new GUILayoutOption[1] { GUILayout.Width(34f) });
			buffRow.Delay = GUILayout.TextField(buffRow.Delay ?? "0", new GUILayoutOption[1] { GUILayout.Width(56f) });
			buffRow.Enabled = GUILayout.Toggle(buffRow.Enabled, " 启用/on", new GUILayoutOption[1] { GUILayout.Width(96f) });
			if (GUILayout.Button("删除/Del", new GUILayoutOption[1] { GUILayout.Width(80f) }))
			{
				r.Buffs.RemoveAt(i);
				i--;
				GUILayout.EndHorizontal();
				continue;
			}
			GUILayout.EndHorizontal();
			if (!NeedsSkill(buffRow.Type) && string.IsNullOrEmpty(buffRow.Skill))
			{
				continue;
			}
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Space(48f);
			GUILayout.Label("技能/Skill:", new GUILayoutOption[1] { GUILayout.Width(90f) });
			if (GUILayout.Button(string.IsNullOrEmpty(buffRow.Skill) ? "(选择技能/select)" : buffRow.Skill, new GUILayoutOption[1] { GUILayout.Width(220f) }))
			{
				_skillDropKey = ((_skillDropKey == text) ? "" : text);
			}
			if (_skillDropKey == text)
			{
				_dlScroll = GUILayout.BeginScrollView(_dlScroll, new GUILayoutOption[2]
				{
					GUILayout.Height(150f),
					GUILayout.Width(360f)
				});
				foreach (string skill in Skills)
				{
					if (GUILayout.Button(skill, Array.Empty<GUILayoutOption>()))
					{
						buffRow.Skill = skill;
						_skillDropKey = "";
					}
				}
				GUILayout.EndScrollView();
			}
			GUILayout.EndHorizontal();
		}
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Space(24f);
		GUILayout.Label("＋新增/Add:", new GUILayoutOption[1] { GUILayout.Width(90f) });
		if (GUILayout.Button(string.IsNullOrEmpty(r.NewType) ? "(选择类型/select)" : ZhEn(r.NewType), new GUILayoutOption[1] { GUILayout.Width(260f) }))
		{
			_typeDropRow = ((_typeDropRow == r.Id) ? "" : r.Id);
		}
		HoverAfter(string.IsNullOrEmpty(r.NewType) ? "点我展开类型列表" : Tip(r.NewType));
		GUILayout.Label("时长", new GUILayoutOption[1] { GUILayout.Width(36f) });
		r.NewDur = GUILayout.TextField(r.NewDur ?? "60", new GUILayoutOption[1] { GUILayout.Width(70f) });
		GUILayout.Label("数值", new GUILayoutOption[1] { GUILayout.Width(36f) });
		r.NewVal = GUILayout.TextField(r.NewVal ?? "0", new GUILayoutOption[1] { GUILayout.Width(70f) });
		GUILayout.Label("延迟", new GUILayoutOption[1] { GUILayout.Width(36f) });
		r.NewDelay = GUILayout.TextField(r.NewDelay ?? "0", new GUILayoutOption[1] { GUILayout.Width(60f) });
		if (GUILayout.Button("添加/Add", new GUILayoutOption[1] { GUILayout.Width(100f) }) && !string.IsNullOrEmpty(r.NewType))
		{
			bool flag = PositiveTypes.Contains(r.NewType);
			string text4 = r.NewDelay;
			if (!flag && (string.IsNullOrEmpty(text4) || text4 == "0"))
			{
				float num = 0f;
				foreach (BuffRow buff in r.Buffs)
				{
					if (buff.Pos && float.TryParse(buff.Dur, out var result) && result > num)
					{
						num = result;
					}
				}
				if (num > 0f)
				{
					text4 = num.ToString(CultureInfo.InvariantCulture);
				}
			}
			r.Buffs.Add(new BuffRow
			{
				Type = r.NewType,
				Dur = r.NewDur,
				Val = r.NewVal,
				Delay = text4,
				Skill = r.NewSkill,
				Enabled = true,
				Pos = flag,
				OrigDur = "",
				OrigVal = "",
				OrigDelay = "",
				OrigSkill = "",
				OrigEnabled = true
			});
		}
		GUILayout.EndHorizontal();
		if (NeedsSkill(r.NewType))
		{
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Space(114f);
			GUILayout.Label("新增项技能/Skill:", new GUILayoutOption[1] { GUILayout.Width(140f) });
			if (GUILayout.Button(string.IsNullOrEmpty(r.NewSkill) ? "(选择技能/select)" : r.NewSkill, new GUILayoutOption[1] { GUILayout.Width(220f) }))
			{
				_skillDropKey = ((_skillDropKey == r.Id + "#new") ? "" : (r.Id + "#new"));
			}
			if (_skillDropKey == r.Id + "#new")
			{
				_dlScroll = GUILayout.BeginScrollView(_dlScroll, new GUILayoutOption[2]
				{
					GUILayout.Height(150f),
					GUILayout.Width(360f)
				});
				foreach (string skill2 in Skills)
				{
					if (GUILayout.Button(skill2, Array.Empty<GUILayoutOption>()))
					{
						r.NewSkill = skill2;
						_skillDropKey = "";
					}
				}
				GUILayout.EndScrollView();
			}
			GUILayout.EndHorizontal();
		}
		if (!(_typeDropRow == r.Id) || KnownTypes.Count <= 0)
		{
			return;
		}
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Space(114f);
		_dlScroll = GUILayout.BeginScrollView(_dlScroll, new GUILayoutOption[2]
		{
			GUILayout.Height(180f),
			GUILayout.Width(620f)
		});
		foreach (string knownType in KnownTypes)
		{
			if (GUILayout.Button(ZhEn(knownType) + " — " + Tip(knownType), Array.Empty<GUILayoutOption>()))
			{
				r.NewType = knownType;
				_typeDropRow = "";
				if (NeedsSkill(knownType) && string.IsNullOrEmpty(r.NewSkill) && Skills.Count > 0)
				{
					r.NewSkill = Skills[0];
				}
			}
		}
		GUILayout.EndScrollView();
		GUILayout.EndHorizontal();
	}

	private static void DrawWindow(int id)
	{
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0385: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("医疗物品编辑器 / Medical Item Editor", Array.Empty<GUILayoutOption>());
		GUILayout.FlexibleSpace();
		if (GUILayout.Button("✕ 关闭 / Close", new GUILayoutOption[2]
		{
			GUILayout.Width(130f),
			GUILayout.Height(22f)
		}))
		{
			Visible = false;
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			GUI.DragWindow();
			return;
		}
		GUILayout.EndHorizontal();
		GUILayout.Label("怎么用 / How to use", Array.Empty<GUILayoutOption>());
		GUILayout.Label("  每行一个物品。框里【已经填好现在的数值】，你想改成多少就填多少；点最下面【保存】，重启 SPT 服务端生效。", Array.Empty<GUILayoutOption>());
		GUILayout.Label("  Each row = one item, boxes are pre-filled with current values. Edit, click Save, restart the SPT server.", Array.Empty<GUILayoutOption>());
		GUILayout.Label("  【保存=合并写入】：会保留你之前改过的其它物品。/ Save merges — earlier edits are kept.", Array.Empty<GUILayoutOption>());
		GUILayout.Space(4f);
		GUILayout.Label("上排分栏切换：全部 / 医疗包 / 药片 / 注射器。注射器每根针可单独调【增益x / 减益x】(持续时长倍率)。", Array.Empty<GUILayoutOption>());
		GUILayout.Label("Tabs below. Injectors have per-syringe buff/debuff duration multipliers (1.0 = no change).", Array.Empty<GUILayoutOption>());
		GUILayout.Space(6f);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		Tab("全部 All", 0);
		Tab("医疗包 Medkit", 1);
		Tab("药片 Pill", 2);
		Tab("注射器 Injector", 3);
		GUILayout.FlexibleSpace();
		GUILayout.Label("搜索 / Search:", new GUILayoutOption[1] { GUILayout.Width(110f) });
		_filter = GUILayout.TextField(_filter ?? "", new GUILayoutOption[1] { GUILayout.Width(220f) });
		if (GUILayout.Button("重新扫描 / Rescan", new GUILayoutOption[1] { GUILayout.Width(170f) }))
		{
			Reload();
		}
		GUILayout.EndHorizontal();
		GUILayout.Space(4f);
		GUILayout.Label("状态 / Status: " + _status, Array.Empty<GUILayoutOption>());
		float capturedSurgeryBonus = Plugin.CapturedSurgeryBonus;
		GUILayout.Label("手术技能加成(最近一次用药自动读取) / Surgery bonus (last read): " + ((capturedSurgeryBonus >= 0f) ? capturedSurgeryBonus.ToString("P0") : "未读取/not read yet"), Array.Empty<GUILayoutOption>());
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("物品 / Item", new GUILayoutOption[1] { GUILayout.Width(320f) });
		GUILayout.Label("使用时间(秒)", new GUILayoutOption[1] { GUILayout.Width(86f) });
		GUILayout.Label("资源/次数", new GUILayoutOption[1] { GUILayout.Width(78f) });
		GUILayout.Label("治疗速率", new GUILayoutOption[1] { GUILayout.Width(78f) });
		GUILayout.Label("效果时长", new GUILayoutOption[1] { GUILayout.Width(78f) });
		GUILayout.Label("轻血", new GUILayoutOption[1] { GUILayout.Width(44f) });
		GUILayout.Label("重血", new GUILayoutOption[1] { GUILayout.Width(44f) });
		GUILayout.Label("接骨", new GUILayoutOption[1] { GUILayout.Width(44f) });
		GUILayout.Label("黑肢", new GUILayoutOption[1] { GUILayout.Width(44f) });
		GUILayout.Label("止痛", new GUILayoutOption[1] { GUILayout.Width(44f) });
		GUILayout.Label("抗辐", new GUILayoutOption[1] { GUILayout.Width(44f) });
		GUILayout.Label("增益x", new GUILayoutOption[1] { GUILayout.Width(60f) });
		GUILayout.Label("减益x", new GUILayoutOption[1] { GUILayout.Width(60f) });
		GUILayout.EndHorizontal();
		_scroll = GUILayout.BeginScrollView(_scroll, new GUILayoutOption[1] { GUILayout.Height(350f) });
		foreach (Row row in Rows)
		{
			if (InTab(row) && (string.IsNullOrWhiteSpace(_filter) || row.Name().IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0 || row.Id.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0))
			{
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.Label(row.Name() + "  [" + Cn(row.Category) + "]", new GUILayoutOption[1] { GUILayout.Width(320f) });
				row.UseTime = GUILayout.TextField(row.UseTime ?? "", new GUILayoutOption[1] { GUILayout.Width(86f) });
				row.HpResource = GUILayout.TextField(row.HpResource ?? "", new GUILayoutOption[1] { GUILayout.Width(78f) });
				row.Rate = GUILayout.TextField(row.Rate ?? "", new GUILayoutOption[1] { GUILayout.Width(78f) });
				row.Duration = GUILayout.TextField(row.Duration ?? "", new GUILayoutOption[1] { GUILayout.Width(78f) });
				row.StopLight = GUILayout.Toggle(row.StopLight, "", new GUILayoutOption[1] { GUILayout.Width(44f) });
				row.StopHeavy = GUILayout.Toggle(row.StopHeavy, "", new GUILayoutOption[1] { GUILayout.Width(44f) });
				row.FixFracture = GUILayout.Toggle(row.FixFracture, "", new GUILayoutOption[1] { GUILayout.Width(44f) });
				row.FixBlacked = GUILayout.Toggle(row.FixBlacked, "", new GUILayoutOption[1] { GUILayout.Width(44f) });
				row.PainKiller = GUILayout.Toggle(row.PainKiller, "", new GUILayoutOption[1] { GUILayout.Width(44f) });
				row.RadFix = GUILayout.Toggle(row.RadFix, "", new GUILayoutOption[1] { GUILayout.Width(44f) });
				row.BuffPos = GUILayout.TextField(row.BuffPos ?? "1", new GUILayoutOption[1] { GUILayout.Width(60f) });
				row.BuffNeg = GUILayout.TextField(row.BuffNeg ?? "1", new GUILayoutOption[1] { GUILayout.Width(60f) });
				GUILayout.EndHorizontal();
				if (row.Category == "injector")
				{
					DrawBuffList(row);
				}
			}
		}
		GUILayout.EndScrollView();
		GUILayout.Space(6f);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (GUILayout.Button("★ 保存 / Save", new GUILayoutOption[2]
		{
			GUILayout.Width(220f),
			GUILayout.Height(30f)
		}))
		{
			Save();
		}
		if (GUILayout.Button("全部复原(不改) / Reset all", new GUILayoutOption[2]
		{
			GUILayout.Width(220f),
			GUILayout.Height(30f)
		}))
		{
			ClearAll();
		}
		GUILayout.EndHorizontal();
		GUILayout.Label("保存后请重启 SPT 服务端。/ After saving, restart the SPT server.", Array.Empty<GUILayoutOption>());
		GUILayout.EndVertical();
		GUI.DragWindow();
	}

	private static bool Tab(string label, int index)
	{
		bool flag = _tab == index;
		bool flag2 = GUILayout.Toggle(flag, label, GUI.skin.button, new GUILayoutOption[2]
		{
			GUILayout.Width(150f),
			GUILayout.Height(24f)
		});
		if (flag2 && !flag)
		{
			_tab = index;
		}
		if (flag2)
		{
			return !flag;
		}
		return false;
	}

	private static bool InTab(Row r)
	{
		return _tab switch
		{
			1 => r.Category == "medkit", 
			2 => r.Category == "pill", 
			3 => r.Category == "injector", 
			_ => true, 
		};
	}

	private static string Cn(string cat)
	{
		if (!(cat == "injector"))
		{
			if (cat == "pill")
			{
				return "药片/Pill";
			}
			return "医疗包类/Medkit";
		}
		return "注射器/Injector";
	}

	private static void ClearAll()
	{
		Plugin.ItemOverridesJson.Value = "";
		Plugin.InjectorBuffsJson.Value = "";
		_status = "已清空全部覆盖（物品 + 注射器恢复配置默认）。/ Cleared all overrides (items + injectors).";
		Reload();
	}

	internal static void Save()
	{
		Dictionary<string, Dictionary<string, string>> dictionary = ParseOverrides(Plugin.ItemOverridesJson.Value);
		int num = 0;
		foreach (Row row in Rows)
		{
			Dictionary<string, string> f = new Dictionary<string, string>();
			N("useTime", row.UseTime, row.OrigUseTime);
			N("hpResource", row.HpResource, row.OrigHpResource);
			N("hpResourceRate", row.Rate, row.OrigRate);
			N("duration", row.Duration, row.OrigDuration);
			B("stopLight", row.StopLight, row.OrigStopLight);
			B("stopHeavy", row.StopHeavy, row.OrigStopHeavy);
			B("fixFracture", row.FixFracture, row.OrigFixFracture);
			B("fixBlacked", row.FixBlacked, row.OrigFixBlacked);
			B("painKiller", row.PainKiller, row.OrigPainKiller);
			B("radFix", row.RadFix, row.OrigRadFix);
			if (row.Category == "injector")
			{
				N("buffPositive", row.BuffPos, row.OrigBuffPos);
				N("buffNegative", row.BuffNeg, row.OrigBuffNeg);
			}
			if (f.Count == 0)
			{
				continue;
			}
			dictionary.TryGetValue(row.Id, out var value);
			if (value == null)
			{
				value = new Dictionary<string, string>();
			}
			foreach (KeyValuePair<string, string> item in f)
			{
				value[item.Key] = item.Value;
			}
			dictionary[row.Id] = value;
			num++;
			void B(string key, bool cur, bool orig)
			{
				if (cur != orig)
				{
					f[key] = (cur ? "true" : "false");
				}
			}
			void N(string key, string cur, string orig)
			{
				float? num3 = ParseNum(cur);
				if (num3.HasValue)
				{
					float? num4 = ParseNum(orig);
					if (!num4.HasValue || !(Math.Abs(num3.Value - num4.Value) < 0.0001f))
					{
						f[key] = Fmt(num3.Value);
					}
				}
			}
		}
		Plugin.ItemOverridesJson.Value = ((dictionary.Count == 0) ? "" : Serialize(dictionary));
		Dictionary<string, List<BuffRow>> dictionary2 = ParseInjectorBuffs(Plugin.InjectorBuffsJson.Value);
		int num2 = 0;
		foreach (Row row2 in Rows)
		{
			if (row2.Category != "injector")
			{
				continue;
			}
			bool flag = false;
			foreach (BuffRow buff in row2.Buffs)
			{
				if (buff.Dur != buff.OrigDur || buff.Val != buff.OrigVal || buff.Delay != buff.OrigDelay || buff.Skill != buff.OrigSkill || buff.Enabled != buff.OrigEnabled)
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				dictionary2[row2.Id] = row2.Buffs;
				num2++;
			}
		}
		Plugin.InjectorBuffsJson.Value = ((dictionary2.Count == 0) ? "" : SerializeInjectorBuffs(dictionary2));
		_status = $"已保存 {num} 个物品 + {num2} 根针的改动（合并写入，之前的改动保留）。重启 SPT 服务端生效 / " + $"Saved {num} item(s) + {num2} injector(s), merged. Restart the SPT server.";
	}

	private static float? ParseNum(string? s)
	{
		if (!float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return null;
		}
		return result;
	}

	private static string Fmt(float v)
	{
		return v.ToString(CultureInfo.InvariantCulture);
	}

	private static string Serialize(Dictionary<string, Dictionary<string, string>> data)
	{
		StringBuilder stringBuilder = new StringBuilder("{");
		bool flag = true;
		foreach (KeyValuePair<string, Dictionary<string, string>> datum in data)
		{
			if (!flag)
			{
				stringBuilder.Append(',');
			}
			flag = false;
			stringBuilder.Append('"').Append(datum.Key).Append("\":{");
			bool flag2 = true;
			foreach (KeyValuePair<string, string> item in datum.Value)
			{
				if (!flag2)
				{
					stringBuilder.Append(',');
				}
				flag2 = false;
				stringBuilder.Append('"').Append(item.Key).Append("\":")
					.Append(item.Value);
			}
			stringBuilder.Append('}');
		}
		stringBuilder.Append('}');
		return stringBuilder.ToString();
	}

	private static Dictionary<string, Dictionary<string, string>> ParseOverrides(string? json)
	{
		Dictionary<string, Dictionary<string, string>> dictionary = new Dictionary<string, Dictionary<string, string>>();
		if (string.IsNullOrWhiteSpace(json))
		{
			return dictionary;
		}
		int i = 0;
		try
		{
			SkipWs(json, ref i);
			if (i >= json.Length || json[i] != '{')
			{
				return dictionary;
			}
			for (i++; i < json.Length; i++)
			{
				SkipWs(json, ref i);
				if ((i < json.Length && json[i] == '}') || json[i] != '"')
				{
					break;
				}
				string key = ReadString(json, ref i);
				SkipWs(json, ref i);
				if (i < json.Length && json[i] == ':')
				{
					i++;
				}
				SkipWs(json, ref i);
				if (i < json.Length && json[i] == '{')
				{
					i++;
					Dictionary<string, string> dictionary2 = new Dictionary<string, string>();
					for (; i < json.Length; i++)
					{
						SkipWs(json, ref i);
						if (i < json.Length && json[i] == '}')
						{
							i++;
							break;
						}
						if (json[i] != '"')
						{
							break;
						}
						string key2 = ReadString(json, ref i);
						SkipWs(json, ref i);
						if (i < json.Length && json[i] == ':')
						{
							i++;
						}
						string value = ReadPrimitive(json, ref i);
						dictionary2[key2] = value;
						SkipWs(json, ref i);
						if (i >= json.Length || json[i] != ',')
						{
							if (i < json.Length && json[i] == '}')
							{
								i++;
							}
							break;
						}
					}
					dictionary[key] = dictionary2;
				}
				else
				{
					ReadPrimitive(json, ref i);
				}
				SkipWs(json, ref i);
				if (i >= json.Length || json[i] != ',')
				{
					if (i < json.Length && json[i] != '}')
					{
					}
					break;
				}
			}
		}
		catch
		{
		}
		return dictionary;
	}

	private static void SkipWs(string s, ref int i)
	{
		while (i < s.Length && char.IsWhiteSpace(s[i]))
		{
			i++;
		}
	}

	private static string ReadString(string s, ref int i)
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (i < s.Length && s[i] == '"')
		{
			i++;
		}
		while (i < s.Length && s[i] != '"')
		{
			if (s[i] == '\\' && i + 1 < s.Length)
			{
				i++;
				stringBuilder.Append(s[i]);
				i++;
			}
			else
			{
				stringBuilder.Append(s[i]);
				i++;
			}
		}
		if (i < s.Length && s[i] == '"')
		{
			i++;
		}
		return stringBuilder.ToString();
	}

	private static string ReadPrimitive(string s, ref int i)
	{
		SkipWs(s, ref i);
		int num = i;
		while (i < s.Length && s[i] != ',' && s[i] != '}' && s[i] != ']')
		{
			i++;
		}
		return s.Substring(num, i - num).Trim();
	}

	static MedicalItemsEditor()
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
	}
}
