using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.TileEntities
{
	public class HydroponicBoxTE : ModTileEntity
	{
		public const int TicksPerCycle = 60 * 60;
		private const int SyncInterval = 60;

		// Fish egg input slot
		public Item FishEggInput = new Item();
		// Selected target fish item type (0 = none selected)
		public int TargetFishType = 0;
		// Output slot
		public Item Output = new Item();
		public int Progress;

		/// <summary>All selectable fish types.</summary>
		public static readonly int[] FishOptions = new int[]
		{
			ItemID.ArmoredCavefish,    // 装甲洞穴鱼
			ItemID.AtlanticCod,        // 大西洋鳕鱼
			ItemID.Bass,               // 鲈鱼
			ItemID.Obsidifish,     // 黑曜鱼(血腥食人鱼替代)
			ItemID.SpecularFish,        // 混沌鱼
			ItemID.CrimsonTigerfish,   // 猩红虎鱼
			ItemID.DoubleCod,          // 双鳍鳕鱼
			ItemID.Ebonkoi,            // 黑檀锦鲤
			ItemID.FrostMinnow,        // 寒霜鲦鱼
			ItemID.Flounder,           // 偏口鱼
			ItemID.Goldfish,           // 金鲤鱼
			ItemID.Prismite,      // 镜面鱼
			ItemID.NeonTetra,               // 霓虹脂鲤
			ItemID.ChaosFish,          // 雀鲷
			ItemID.PrincessFish,       // 公主鱼
			ItemID.RedSnapper,         // 红鲷鱼
			ItemID.RockLobster,        // 岩石龙虾
			ItemID.Salmon,             // 三文鱼
			ItemID.Shrimp,             // 虾
			ItemID.Damselfish,      // 斑驳油鱼
			ItemID.Swordfish,          // 剑鱼
			ItemID.Stinkfish,          // 臭味鱼
			ItemID.Trout,              // 鳟鱼
			ItemID.Tuna,               // 金枪鱼
			ItemID.VariegatedLardfish, // 七彩矿鱼
		};

		public override void OnNetPlace()
		{
			FishEggInput ??= new Item();
			Output ??= new Item();
			if (FishEggInput.IsAir) FishEggInput.SetDefaults(ItemID.None);
			if (Output.IsAir) Output.SetDefaults(ItemID.None);
		}

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile tile = Framing.GetTileSafely(x, y);
			return tile.HasTile && tile.TileType == ModContent.TileType<Tiles.HydroponicBoxTile>();
		}

		public override void Update()
		{
			if (!IsPowered() || !PipeLayerSystem.IsHydroConnected(this))
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}

			FishEggInput ??= new Item();
			Output ??= new Item();

			int fishEggType = ModContent.ItemType<Items.FishEggItem>();

			if (FishEggInput.IsAir || FishEggInput.stack <= 0 || FishEggInput.type != fishEggType)
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}

			if (TargetFishType <= 0)
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}

			Progress++;
			if (Progress % 60 == 0 && !PipeLayerSystem.TryConsumeWaterAtMachineBoundary(Position.X, Position.Y, 5, 3, 1))
			{
				Progress = 0;
				SyncIfServer();
				return;
			}
			if (Progress % SyncInterval == 0) SyncIfServer(light: true);
			if (Progress < TicksPerCycle) return;

			if (!CanAccept(Output, TargetFishType, 1))
			{
				Progress = TicksPerCycle;
				return;
			}

			FishEggInput.stack--;
			if (FishEggInput.stack <= 0) FishEggInput.TurnToAir();

			if (Output.IsAir) { Output.SetDefaults(TargetFishType); Output.stack = 0; }
			Output.stack += 1;

			Progress = 0;
			SyncIfServer();
		}

		private bool IsPowered()
		{
			const int widthTiles = 5;
			return EndfieldPowerSystem.IsMachinePoweredHorizontal(Position.X, Position.X + widthTiles - 1);
		}

		private static bool CanAccept(Item slot, int itemType, int amount)
		{
			if (slot == null || slot.IsAir) return true;
			if (slot.type != itemType) return false;
			return slot.stack + amount <= slot.maxStack;
		}

		private void SyncIfServer(bool light = false)
		{
			if (Main.netMode != NetmodeID.Server) return;
			NetMessage.SendData(MessageID.TileEntitySharing, number: ID);
		}

		public override void SaveData(TagCompound tag)
		{
			tag[nameof(FishEggInput)] = ItemIO.Save(FishEggInput);
			tag[nameof(Output)] = ItemIO.Save(Output);
			tag[nameof(Progress)] = Progress;
			tag[nameof(TargetFishType)] = TargetFishType;
		}

		public override void LoadData(TagCompound tag)
		{
			FishEggInput = ItemIO.Load(tag.GetCompound(nameof(FishEggInput)));
			Output = ItemIO.Load(tag.GetCompound(nameof(Output)));
			Progress = tag.GetInt(nameof(Progress));
			TargetFishType = tag.GetInt(nameof(TargetFishType));
		}

		public override void NetSend(BinaryWriter writer)
		{
			ItemIO.Send(FishEggInput, writer, writeStack: true, writeFavorite: false);
			ItemIO.Send(Output, writer, writeStack: true, writeFavorite: false);
			writer.Write(Progress);
			writer.Write(TargetFishType);
		}

		public override void NetReceive(BinaryReader reader)
		{
			FishEggInput = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			Output = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			Progress = reader.ReadInt32();
			TargetFishType = reader.ReadInt32();
		}
	}
}
