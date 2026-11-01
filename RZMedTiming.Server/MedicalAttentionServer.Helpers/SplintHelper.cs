using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace MedicalAttentionServer.Helpers;

public static class SplintHelper
{
	public static void ApplyBaseSplintSettings(TemplateItem item, dynamic configSection)
	{
		item.Properties.MaxHpResource = configSection.hpResource;
		item.Properties.MedUseTime = 1.0;
	}
}
