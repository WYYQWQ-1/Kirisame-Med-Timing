using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace KirisameMedTiming.Client.Patches;

internal class MedsOpRemovePatch : ModulePatch
{
	/// <summary>
	/// SPT 5.0 / IL2CPP：MedsInHandsOperation.Remove 被 AOT 内联进 &lt;RemoveWithDelay&gt;d__27.MoveNext()。
	/// 因此补丁 MoveNext 的完成时刻（__1__state == -2，Remove 已执行完）。
	/// </summary>
	protected override MethodBase GetTargetMethod()
	{
		return AccessTools.DeclaredMethod(typeof(Player.MedsController._RemoveWithDelay_d__27), "MoveNext")
			?? throw new MissingMethodException("[KirisameMedTiming] _RemoveWithDelay_d__27.MoveNext not found");
	}

	[PatchPostfix]
	private static void Postfix(Player.MedsController._RemoveWithDelay_d__27 __instance)
	{
		try
		{
			if (__instance == null || __instance.__1__state != -2)
			{
				return;
			}
			Player.MedsController controller = __instance.__4__this;
			if (controller == null)
			{
				return;
			}
			Player player = MedsUseProbePatch.GetPlayer(controller);
			if (player == null || !player.IsYourPlayer)
			{
				return;
			}
			MedsOpTeardown.Cleanup("remove");
		}
		catch
		{
		}
	}
}
