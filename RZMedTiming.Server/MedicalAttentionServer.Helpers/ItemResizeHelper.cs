using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Config;

namespace MedicalAttentionServer.Helpers;

public static class ItemResizeHelper
{
	public static void ResizeItem(TemplateItem item, ItemConfig itemConfig, string size)
	{
		if (item != null && item.Properties != null)
		{
			string[] array = size.Split('x');
			if (array.Length == 2 && int.TryParse(array[0], out var result) && int.TryParse(array[1], out var result2))
			{
				item.Properties.Width = result;
				item.Properties.Height = result2;
			}
		}
	}
}
