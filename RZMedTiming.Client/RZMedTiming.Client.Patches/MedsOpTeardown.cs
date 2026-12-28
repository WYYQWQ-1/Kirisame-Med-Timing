using System;
using EFT;

namespace KirisameMedTiming.Client.Patches;

internal static class MedsOpTeardown
{
	// 当前正在进行的本地玩家 MedsInHandsOperation 实例（由 MedsGoNextBodyPartPatch 每次进入时记录）。
	public static Player.MedsController.MedsInHandsOperation CurrentOperation;

	/// <summary>必须在 EFT 清理 _controller 之前（Prefix）调用，捕获操作所属玩家。</summary>
	public static Player CaptureLocalPlayer(Player.MedsController.MedsInHandsOperation operation)
	{
		try
		{
			if (operation == null)
			{
				return null;
			}
			Player.MedsController controller = operation._controller;
			if (controller == null)
			{
				return null;
			}
			Player player = MedsUseProbePatch.GetPlayer(controller);
			return (player != null && player.IsYourPlayer) ? player : null;
		}
		catch
		{
			return null;
		}
	}

	public static bool IsLocalOperation(Player.MedsController.MedsInHandsOperation operation)
	{
		try
		{
			if (operation == null)
			{
				return false;
			}
			Player.MedsController controller = operation._controller;
			if (controller == null)
			{
				return false;
			}
			Player player = MedsUseProbePatch.GetPlayer(controller);
			return player != null && player.IsYourPlayer;
		}
		catch
		{
			return false;
		}
	}

	public static void Cleanup(string reason = "unknown")
	{
		KirisameMedTiming.Client.Diag.MedTrace.Log("OP.CLEANUP",
			$"reason={reason} inSurgery={MedAnimatorSpeed.DiagInSurgery} op={(CurrentOperation == null ? "null" : "set")} " +
			$"q={KirisameMedTiming.Client.Diag.MedTrace.QueueCount(KirisameMedTiming.Client.Diag.MedTrace.LocalOperation)}");
		try { BatchSurgeryPatch.LogTeardown(reason); } catch { }
		HealAutoCancel.Unwatch();
		MedAnimatorSpeed.Reset();
		CurrentOperation = null;
		KirisameMedTiming.Client.Diag.MedTrace.ClearLocal();
	}

	/// <summary>
	/// 自动取消/收手前把等待治疗的 body-part 队列清空，让 EFT 的 OnEffectRemoved 走 Finish() 而不是
	/// GoNextBodyPart()，从而优雅收尾（避免动画被切、只剩空手）。
	/// </summary>
	public static bool ClearBodyPartQueue()
	{
		try
		{
			var op = CurrentOperation;
			if (op == null)
			{
				return false;
			}
			var queue = op._bodyPartQueue;
			if (queue == null)
			{
				return false;
			}
			queue.Clear();
			return true;
		}
		catch
		{
			return false;
		}
	}
}
