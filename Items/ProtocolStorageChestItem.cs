using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items
{
	public class ProtocolStorageChestItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/协议储存箱";

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.maxStack = 99;
			Item.value = Item.buyPrice(silver: 50);
			Item.rare = ItemRarityID.Blue;

			Item.useStyle = ItemUseStyleID.Swing;
			Item.useTime = 10;
			Item.useAnimation = 15;
			Item.useTurn = true;
			Item.autoReuse = true;
			Item.consumable = true;

			Item.createTile = ModContent.TileType<Tiles.ProtocolStorageChestTile>();
		}
	}
}
