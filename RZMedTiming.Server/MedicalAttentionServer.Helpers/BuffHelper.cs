using Path = System.IO.Path;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables.Globals;

namespace MedicalAttentionServer.Helpers;

public static class BuffHelper
{
	public static void ApplyBuff(TemplateItem item, string buffId, TemplateTable templateTable, GlobalTable globalTable)
	{
		PushBuff(buffId, templateTable, globalTable);
		item.Properties.StimulatorBuffs = buffId;
	}

	private static void PushBuff(string buffName, TemplateTable templateTable, GlobalTable globalTable)
	{
		JsonNode jsonNode = JsonNode.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "BuffGlobals.json")))?["buffs"]?[buffName] ?? throw new InvalidOperationException("Buff '" + buffName + "' not found in BuffGlobals.json");
		object obj;
		if (globalTable == null)
		{
			obj = null;
		}
		else
		{
			GlobalConfig configuration = globalTable.Configuration;
			if (configuration == null)
			{
				obj = null;
			}
			else
			{
				HealthGlobals health = configuration.Health;
				if (health == null)
				{
					obj = null;
				}
				else
				{
					HealthEffects effects = health.Effects;
					obj = ((effects != null) ? effects.Stimulator : null);
				}
			}
		}
		Dictionary<string, List<StimulatorBuff>> dictionary = ((obj != null) ? ((StimulatorSettings)obj).Buffs : null);
		if (dictionary != null && !dictionary.ContainsKey(buffName))
		{
			List<StimulatorBuff> value = JsonSerializer.Deserialize<List<StimulatorBuff>>(jsonNode.ToJsonString());
			dictionary.Add(buffName, value);
		}
	}
}
