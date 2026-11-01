using System.Reflection;
using EFT;
using SPT.Reflection.Patching;

namespace KirisameMedTiming.Client.Patches;

internal class MedsOpRemovePatch : ModulePatch
{
	protected override MethodBase GetTargetMethod()
	{
		return HealAutoCancelPatches.Op("Remove");
	}

	/// <summary>Prefix：在 EFT 清空 _controller 之前捕获操作所属玩家。</summary>
	[PatchPrefix]
	private static void Prefix(object __instance, out Player? __state)
	{
		__state = MedsOpTeardown.CaptureLocalPlayer(__instance);
	}

	[PatchPostfix]
	private static void Postfix(Player? __state)
	{
		if (__state == null)
		{
			return;
		}
		MedsOpTeardown.Cleanup("remove");
	}
}
