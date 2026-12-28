using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace KirisameMedTiming.Client.Patches;

internal class MedAnimSpeedPatch : ModulePatch
{
	private static ManualLogSource? _log;

	protected override MethodBase GetTargetMethod()
	{
		return AccessTools.Method(typeof(FirearmsAnimator), "SetUseTimeMultiplier", new Type[1] { typeof(float) }, (Type[])null) ?? throw new MissingMethodException("FirearmsAnimator.SetUseTimeMultiplier(float) not found");
	}

	[PatchPrefix]
	private static void Prefix(ref float speed)
	{
		if (!Plugin.DebugLog.Value)
		{
			return;
		}
		try
		{
			Log().LogInfo((object)$"[KirisameMedTiming] SetUseTimeMultiplier (pass-through) arg={speed:F3}");
		}
		catch
		{
		}
	}

	private static ManualLogSource Log()
	{
		return _log ?? (_log = Plugin.Log);
	}
}
