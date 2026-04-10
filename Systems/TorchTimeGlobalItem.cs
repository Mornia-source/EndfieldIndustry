using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Systems
{
	public class TorchTimeGlobalItem : GlobalItem
	{
		public override bool AppliesToEntity(Item entity, bool lateInstantiation)
		{
			return entity.type == ItemID.Torch;
		}

		public override void SetDefaults(Item entity)
		{
			entity.useStyle = ItemUseStyleID.HoldUp;
			entity.useTime = 20;
			entity.useAnimation = 20;
			entity.useTurn = false;
			entity.autoReuse = false;
			entity.consumable = true;
			entity.maxStack = 9999;
			entity.createTile = -1;
		}

		public override bool? UseItem(Item item, Player player)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket packet = Mod.GetPacket();
				packet.Write((byte)EndfieldIndustry.PacketType.TorchSetTime8am);
				packet.Send();
				return true;
			}

			EndfieldIndustry.SetTimeTo8am();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			return true;
		}
	}
}
