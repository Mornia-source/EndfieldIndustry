using System.Collections.Generic;
using Terraria.ModLoader;
using Terraria.Localization;

namespace EndfieldIndustry.Items.Equipment
{
	public abstract class EquipmentGroupItemBase : ModItem, IEquipmentGroupItem
	{
		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			tooltips.Add(new TooltipLine(Mod, "EquipmentGroup", Language.GetTextValue("Mods.EndfieldIndustry.Common.EquipmentGroupLabel")));
		}
	}
}
