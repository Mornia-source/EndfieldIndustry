using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items
{
	public class LifeFruitSeedItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/生命果种子";

		public override void SetDefaults()
		{
			Item.width = 16;
			Item.height = 16;
			Item.maxStack = 999;
			Item.value = Item.buyPrice(silver: 5);
			Item.rare = ItemRarityID.Green;
		}

		public override void ModifyTooltips(System.Collections.Generic.List<Terraria.ModLoader.TooltipLine> tooltips)
		{
			tooltips.Add(new Terraria.ModLoader.TooltipLine(Mod, "Material", "材料"));
		}
	}
}
