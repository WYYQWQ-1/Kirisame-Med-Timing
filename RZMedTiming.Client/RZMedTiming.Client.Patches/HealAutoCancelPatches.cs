using System;
using System.Reflection;
using HarmonyLib;

namespace KirisameMedTiming.Client.Patches;

internal static class HealAutoCancelPatches
{
	internal static MethodBase Op(string name)
	{
		return AccessTools.DeclaredMethod(AccessTools.TypeByName("EFT.Player+MedsController+MedsInHandsOperation") ?? throw new MissingMemberException("[KirisameMedTiming] MedsInHandsOperation not found"), name, (Type[])null, (Type[])null) ?? throw new MissingMethodException("[KirisameMedTiming] MedsInHandsOperation." + name + " not found");
	}
}
