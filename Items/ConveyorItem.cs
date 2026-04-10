using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.Items
{
	public class ConveyorItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/传送带_Item";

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
			if (ConveyorLayerSystem.Has(i, j))
				return false;
			if (!ConveyorLayerSystem.CanPlaceAt(i, j))
				return false;

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ConveyorLayerSystem.SendPlacePacketToServer(Mod, i, j);
				return true;
			}

			int defaultDir = ConveyorLayerSystem.InferPlacementDir(i, j, player.direction);
			bool placed = ConveyorLayerSystem.PlaceAt(i, j, defaultDir);
			if (!placed)
				return false;

			Item.stack = Item.stack > 0 ? Item.stack - 1 : 0;
			if (Item.stack <= 0)
				Item.TurnToAir();
			return true;
		}
	}
}
