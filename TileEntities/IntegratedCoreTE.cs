using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace EndfieldIndustry.TileEntities
{
	public class IntegratedCoreTE : ModTileEntity
	{
		public const int Slots = 40;

		public Item[] Items = new Item[Slots];

		public override void OnNetPlace()
		{
			EnsureItems();
		}

		private void EnsureItems()
		{
			Items ??= new Item[Slots];
			for (int i = 0; i < Slots; i++)
			{
				Items[i] ??= new Item();
				if (Items[i].IsAir)
					Items[i].SetDefaults(ItemID.None);
			}
		}

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile tile = Framing.GetTileSafely(x, y);
			return tile.HasTile && tile.TileType == ModContent.TileType<Tiles.IntegratedCoreTile>();
		}

		public override void SaveData(TagCompound tag)
		{
			EnsureItems();
			var list = new System.Collections.Generic.List<TagCompound>(Slots);
			for (int i = 0; i < Slots; i++)
				list.Add(ItemIO.Save(Items[i]));
			tag[nameof(Items)] = list;
		}

		public override void LoadData(TagCompound tag)
		{
			Items = new Item[Slots];
			if (tag.ContainsKey(nameof(Items)))
			{
				var list = tag.GetList<TagCompound>(nameof(Items));
				for (int i = 0; i < Slots && i < list.Count; i++)
					Items[i] = ItemIO.Load(list[i]);
			}
			EnsureItems();
		}

		public override void NetSend(BinaryWriter writer)
		{
			EnsureItems();
			writer.Write((byte)Slots);
			for (int i = 0; i < Slots; i++)
				ItemIO.Send(Items[i], writer, writeStack: true, writeFavorite: false);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Items = new Item[Slots];
			int count = reader.ReadByte();
			for (int i = 0; i < Slots; i++)
			{
				if (i < count)
					Items[i] = ItemIO.Receive(reader, readStack: true, readFavorite: false);
				else
					Items[i] = new Item();
			}
			EnsureItems();
		}
	}
}
