using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.Items
{
	public class ConveyorWrenchItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/传送带扳手";

		public override void SetStaticDefaults()
		{
		}

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 28;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.useTime = 15;
			Item.useAnimation = 15;
			Item.UseSound = SoundID.Item1;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.buyPrice(silver: 50);
			Item.noMelee = true;
			Item.autoReuse = true;
		}

		public override bool AltFunctionUse(Player player) => true;

		public override bool CanUseItem(Player player)
		{
			if (player.altFunctionUse == 2)
			{
				Item.useTime = 15;
				Item.useAnimation = 15;
			}
			else
			{
				Item.useTime = 8;
				Item.useAnimation = 8;
			}
			return base.CanUseItem(player);
		}

		public override bool? UseItem(Player player)
		{
			int i = Player.tileTargetX;
			int j = Player.tileTargetY;
			if (!WorldGen.InWorld(i, j, 2))
				return false;
			if (!ConveyorLayerSystem.Has(i, j) && !ConveyorJunctionLayerSystem.Has(i, j) && !PipeLayerSystem.Has(i, j))
				return false;

			if (player.altFunctionUse == 2)
			{
				if (Main.netMode == NetmodeID.MultiplayerClient)
				{
					ModPacket p = Mod.GetPacket();
					p.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.ConveyorWrenchUse);
					p.Write(i);
					p.Write(j);
					p.Send();
					return true;
				}

				ConveyorItemTransferSystem.ReverseConnectedConveyors(i, j);
				return true;
			}

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket p = Mod.GetPacket();
				p.Write((byte)(PipeLayerSystem.Has(i, j) ? global::EndfieldIndustry.EndfieldIndustry.PacketType.PipeWrenchRemove : global::EndfieldIndustry.EndfieldIndustry.PacketType.ConveyorWrenchRemove));
				p.Write(i);
				p.Write(j);
				p.Send();
				return true;
			}

			if (ConveyorJunctionLayerSystem.RemoveAt(i, j, out bool wasTee, out bool wasCross))
			{
				int itemType = wasTee
					? ModContent.ItemType<global::EndfieldIndustry.Items.ConveyorTeeItem>()
					: ModContent.ItemType<global::EndfieldIndustry.Items.ConveyorCrossItem>();
				player.QuickSpawnItem(player.GetSource_Misc("ConveyorWrenchRemoveJunction"), itemType, 1);
				return true;
			}

			if (ConveyorLayerSystem.RemoveAt(i, j))
			{
				int conveyorItemType = ModContent.ItemType<global::EndfieldIndustry.Items.ConveyorItem>();
				player.QuickSpawnItem(player.GetSource_Misc("ConveyorWrenchRemove"), conveyorItemType, 1);
				return true;
			}

			if (PipeLayerSystem.Has(i, j))
			{
				PipeLayerSystem.LeakOnRemove(i, j);
				if (PipeLayerSystem.RemoveAt(i, j))
				{
					int pipeItemType = ModContent.ItemType<global::EndfieldIndustry.Items.PipeItem>();
					player.QuickSpawnItem(player.GetSource_Misc("PipeWrenchRemove"), pipeItemType, 1);
					return true;
				}
			}

			return false;
		}
	}
}
