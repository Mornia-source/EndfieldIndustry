using System.IO;
using Terraria.ModLoader;
using Terraria;
using Terraria.ID;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry
{
	// Please read https://github.com/tModLoader/tModLoader/wiki/Basic-tModLoader-Modding-Guide#mod-skeleton-contents for more information about the various files in a mod.
	public class EndfieldIndustry : Mod
	{
		public override void PostSetupContent()
		{
			TileEntities.SeedHarvesterTE.InitRecipes();
			TileEntities.PlanterTE.InitRecipes();
			TileEntities.RefineryTE.InitRecipes();
			TileEntities.ShaperTE.InitRecipes();
			TileEntities.BottlerTE.InitRecipes();
		}

		internal enum PacketType : byte
		{
			TorchSetTime8am = 1,
			MachineSetSlot = 2,
			MachineSetHydroMode = 14,
			ConveyorWrenchUse = 3,
			ConveyorLayerPlace = 4,
			ConveyorWrenchRemove = 5,
			ConveyorLayerBroadcast = 6,
			ConveyorJunctionPlace = 7,
			ConveyorJunctionRotate = 8,
			ConveyorJunctionBroadcast = 9,
			CoreStorageSetSlot = 10,
			PipeLayerPlace = 11,
			PipeLayerBroadcast = 12,
			PipeWrenchRemove = 13,
		}

		internal static void SetTimeTo8am()
		{
			Main.dayTime = true;
			Main.time = 12600.0;
		}

		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			PacketType type = (PacketType)reader.ReadByte();
			switch (type)
			{
				case PacketType.TorchSetTime8am:
					if (Main.netMode == NetmodeID.Server)
					{
						SetTimeTo8am();
						NetMessage.SendData(MessageID.WorldData);
					}
					break;
				case PacketType.MachineSetSlot:
					if (Main.netMode == NetmodeID.Server)
						MachineUISystem.HandleMachineSetSlot(reader, whoAmI);
					break;
				case PacketType.MachineSetHydroMode:
					if (Main.netMode == NetmodeID.Server)
						MachineUISystem.HandleMachineSetHydroMode(reader, whoAmI);
					break;
				case PacketType.ConveyorWrenchUse:
					if (Main.netMode == NetmodeID.Server)
					{
						int i = reader.ReadInt32();
						int j = reader.ReadInt32();
						ConveyorItemTransferSystem.ReverseConnectedConveyors(i, j);
					}
					break;
				case PacketType.ConveyorLayerPlace:
					if (Main.netMode == NetmodeID.Server)
						ConveyorLayerSystem.HandlePlacePacketServer(this, reader, whoAmI);
					break;
				case PacketType.ConveyorWrenchRemove:
					if (Main.netMode == NetmodeID.Server)
						ConveyorLayerSystem.HandleWrenchRemovePacketServer(this, reader, whoAmI);
					break;
				case PacketType.ConveyorLayerBroadcast:
					if (Main.netMode == NetmodeID.MultiplayerClient)
						ConveyorLayerSystem.HandleBroadcastClient(reader);
					break;
				case PacketType.ConveyorJunctionPlace:
					if (Main.netMode == NetmodeID.Server)
						ConveyorJunctionLayerSystem.HandlePlacePacketServer(this, reader, whoAmI);
					break;
				case PacketType.ConveyorJunctionRotate:
					if (Main.netMode == NetmodeID.Server)
						ConveyorJunctionLayerSystem.HandleRotatePacketServer(this, reader, whoAmI);
					break;
				case PacketType.ConveyorJunctionBroadcast:
					if (Main.netMode == NetmodeID.MultiplayerClient)
						ConveyorJunctionLayerSystem.HandleBroadcastClient(reader);
					break;
				case PacketType.CoreStorageSetSlot:
					if (Main.netMode == NetmodeID.Server)
						CoreStorageUISystem.HandleCoreStorageSetSlot(reader, whoAmI);
					break;
				case PacketType.PipeLayerPlace:
					if (Main.netMode == NetmodeID.Server)
						PipeLayerSystem.HandlePlacePacketServer(this, reader, whoAmI);
					break;
				case PacketType.PipeLayerBroadcast:
					if (Main.netMode == NetmodeID.MultiplayerClient)
						PipeLayerSystem.HandleBroadcastClient(reader);
					break;
				case PacketType.PipeWrenchRemove:
					if (Main.netMode == NetmodeID.Server)
						PipeLayerSystem.HandleWrenchRemovePacketServer(this, reader, whoAmI);
					break;
			}
		}
	}
}
