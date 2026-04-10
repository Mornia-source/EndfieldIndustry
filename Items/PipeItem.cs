using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.Items
{
	public class PipeItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/水管_Item";

		public override void SetDefaults()
		{
			Item.width = 16;
			Item.height = 16;
			Item.maxStack = 99;
			Item.value = Item.buyPrice(silver: 10);
			Item.rare = ItemRarityID.Blue;

			Item.useStyle = ItemUseStyleID.Swing;
			Item.useTime = 10;
			Item.useAnimation = 15;
			Item.useTurn = true;
			Item.autoReuse = true;
			Item.consumable = false;
			Item.createTile = -1;
		}

		public override bool? UseItem(Player player)
		{
			if (!EndfieldPowerSystem.IndustrialMode)
				return false;

			int i = Player.tileTargetX;
			int j = Player.tileTargetY;
			if (!WorldGen.InWorld(i, j, 2))
				return false;
			if (PipeLayerSystem.Has(i, j))
				return false;
			if (!PipeLayerSystem.CanPlaceAt(i, j))
				return false;

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				PipeLayerSystem.SendPlacePacketToServer(Mod, i, j);
				return true;
			}

			int defaultDir = PipeLayerSystem.InferPlacementDir(i, j, player.direction);
			bool placed = PipeLayerSystem.PlaceAt(i, j, defaultDir);
			if (!placed)
				return false;

			Item.stack = Item.stack > 0 ? Item.stack - 1 : 0;
			if (Item.stack <= 0)
				Item.TurnToAir();
			return true;
		}
	}
}
