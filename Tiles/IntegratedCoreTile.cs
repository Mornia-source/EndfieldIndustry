using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
using EndfieldIndustry.TileEntities;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.Tiles
{
	public class IntegratedCoreTile : ModTile
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/集成核心_P_gap1";

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = true;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.Width = 12;
			TileObjectData.newTile.Height = 19;
			TileObjectData.newTile.Origin = new Point16(5, 18);
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinatePadding = 1;
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<IntegratedCoreTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			RegisterItemDrop(ModContent.ItemType<Items.IntegratedCoreItem>());

			AddMapEntry(new Color(200, 200, 200), CreateMapEntryName());
			DustType = DustID.Stone;
			HitSound = SoundID.Tink;
		}

		public override void NumDust(int i, int j, bool fail, ref int num)
		{
			num = fail ? 1 : 3;
		}

		public override bool RightClick(int i, int j)
		{
			Point16 topLeft = GetTopLeft(i, j);
			CoreStorageUISystem.Open(topLeft);
			return true;
		}

		public override void NearbyEffects(int i, int j, bool closer)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			Point16 topLeft = GetTopLeft(i, j);
			if (i != topLeft.X || j != topLeft.Y)
				return;

			if (!TileEntity.ByPosition.ContainsKey(topLeft))
				ModContent.GetInstance<IntegratedCoreTE>().Place(topLeft.X, topLeft.Y);
		}

		private static Point16 GetTopLeft(int i, int j)
		{
			Tile tile = Framing.GetTileSafely(i, j);
			const int step = 16 + 1;
			int localX = tile.TileFrameX / step;
			int localY = tile.TileFrameY / step;
			return new Point16(i - localX, j - localY);
		}
	}
}
