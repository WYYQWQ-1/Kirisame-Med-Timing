using System;
using System.Reflection;
using EFT;
using HarmonyLib;

namespace KirisameMedTiming.Client.Patches;

internal static class MedsOpTeardown
{
	// 当前正在进行的 MedsInHandsOperation 实例（由 MedsGoNextBodyPartPatch 每次进入时记录）。
	// Current MedsInHandsOperation instance, captured by MedsGoNextBodyPartPatch.
	public static object? CurrentOperation;

	private static FieldInfo? _bodyPartQueueField;

	private static FieldInfo? _controllerField;

	/// <summary>
	/// ★修复(P2)：必须在 EFT 清理 _controller 之前（Prefix）调用，捕获操作所属玩家。
	/// 非本地玩家返回 null ⇒ 该操作的 Finish/Reset/Remove 不会清理本地动画状态。
	/// </summary>
	public static Player? CaptureLocalPlayer(object? operation)
	{
		try
		{
			if (operation == null)
			{
				return null;
			}
			if (_controllerField == null)
			{
				_controllerField = AccessTools.Field(operation.GetType(), "_controller");
			}
			object? controller = _controllerField?.GetValue(operation);
			if (controller == null)
			{
				return null;
			}
			Player? player = MedsUseProbePatch.GetPlayer(controller);
			return (player != null && player.IsYourPlayer) ? player : null;
		}
		catch
		{
			return null;
		}
	}

	/// <summary>
	/// ★修复(P2)：只有「本地玩家」的 MedsInHandsOperation 才允许清理本地动画状态。
	/// 以前 bot / Fika 远端用药结束时也会触发 Cleanup → Reset，把本机正在播的手术 animator 写回 1.0。
	/// </summary>
	public static bool IsLocalOperation(object? operation)
	{
		try
		{
			if (operation == null)
			{
				return false;
			}
			if (_controllerField == null)
			{
				_controllerField = AccessTools.Field(operation.GetType(), "_controller");
			}
			object? controller = _controllerField?.GetValue(operation);
			if (controller == null)
			{
				return false;
			}
			Player? player = MedsUseProbePatch.GetPlayer(controller);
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
	/// Empty the pending body-part queue so EFT takes the Finish() path (graceful) instead of
	/// starting another limb (which cuts the animation and can leave the player empty-handed).
	/// </summary>
	public static bool ClearBodyPartQueue()
	{
		try
		{
			object? op = CurrentOperation;
			if (op == null)
			{
				return false;
			}
			if (_bodyPartQueueField == null)
			{
				_bodyPartQueueField = AccessTools.Field(op.GetType(), "_bodyPartQueue");
			}
			object? queue = _bodyPartQueueField?.GetValue(op);
			if (queue == null)
			{
				return false;
			}
			// Queue<T>.Clear()
			queue.GetType().GetMethod("Clear", Type.EmptyTypes)?.Invoke(queue, null);
			return true;
		}
		catch
		{
			return false;
		}
	}
}
