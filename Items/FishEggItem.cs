using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items
{
	public class FishEggItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/鱼卵";

		public override void SetDefaults()
		{
			Item.width = 16;
			Item.height = 16;
			Item.maxStack = 999;
			Item.value = Item.buyPrice(silver: 2);
			Item.rare = ItemRarityID.Blue;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			tooltips.Add(new TooltipLine(Mod, "Material", "材料"));
			tooltips.Add(new TooltipLine(Mod, "Flavor", "\"你问为什么同样的鱼卵可以孵化出不同种类的鱼？我也不知道。\""));
		}
	}
}
