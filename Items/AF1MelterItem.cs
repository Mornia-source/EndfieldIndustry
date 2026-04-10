using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items
{
	public class AF1MelterItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/AF1融甲者";

		public override void SetDefaults()
		{
			Item.width = 38;
			Item.height = 38;
			Item.maxStack = 99;
			Item.value = Item.buyPrice(gold: 2);
			Item.rare = ItemRarityID.LightRed;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.useTime = 10;
			Item.useAnimation = 15;
			Item.useTurn = true;
			Item.autoReuse = true;
			Item.consumable = true;
			Item.createTile = ModContent.TileType<Tiles.AF1MelterTile>();
		}
	}
}
