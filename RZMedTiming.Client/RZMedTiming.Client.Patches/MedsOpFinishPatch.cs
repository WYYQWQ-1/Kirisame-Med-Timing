using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace KirisameMedTiming.Client.Patches;

internal class MedsOpFinishPatch : ModulePatch
{
	protected override MethodBase GetTargetMethod()
	{
		return AccessTools.DeclaredMethod(typeof(Player.MedsController.MedsInHandsOperation), "Finish")
			?? throw new MissingMethodException("[KirisameMedTiming] MedsInHandsOperation.Finish not found");
	}

	/// <summary>Prefix：在 EFT 清空 _controller 之前捕获操作所属玩家。</summary>
	[PatchPrefix]
	private static void Prefix(Player.MedsController.MedsInHandsOperation __instance, out Player __state)
	{
		__state = MedsOpTeardown.CaptureLocalPlayer(__instance);
	}

	[PatchPostfix]
	private static void Postfix(Player __state)
	{
		if (__state == null)
		{
			return;
		}
		MedsOpTeardown.Cleanup("finish");
	}
}
