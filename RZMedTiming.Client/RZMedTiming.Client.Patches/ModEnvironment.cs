using Object = UnityEngine.Object;
using Effect = EFT.HealthSystem.ActiveHealthController.Effect;
using System;
using System.Linq;
using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.HealthSystem;
using UnityEngine;

namespace KirisameMedTiming.Client.Patches;

internal static class ModEnvironment
{
	private static bool? _isHeadless;

	private static string? _mmgaGuid;

	private static bool _mmgaChecked;

	public static bool IsHeadlessClient
	{
		get
		{
			if (_isHeadless.HasValue)
			{
				return _isHeadless.Value;
			}
			_isHeadless = IL2CPPChainloader.Instance.Plugins.Keys.Any((string guid) => guid.IndexOf("headless", StringComparison.OrdinalIgnoreCase) >= 0);
			return _isHeadless.Value;
		}
	}

	public static string? MmgaGuid
	{
		get
		{
			if (_mmgaChecked)
			{
				return _mmgaGuid;
			}
			_mmgaChecked = true;
			_mmgaGuid = IL2CPPChainloader.Instance.Plugins.Keys.FirstOrDefault((string guid) => guid.Replace(".", string.Empty).IndexOf("makemedsgreatagain", StringComparison.OrdinalIgnoreCase) >= 0);
			return _mmgaGuid;
		}
	}

	public static bool IsMmgaInstalled => MmgaGuid != null;

	public static bool IsLocalLivingPlayer(Player player)
	{
		if ((Object)(object)player == (Object)null)
		{
			return false;
		}
		if (!player.IsYourPlayer)
		{
			return false;
		}
		return ((BaseHealthController<Effect>)(object)player.ActiveHealthController)?.IsAlive ?? false;
	}
}
