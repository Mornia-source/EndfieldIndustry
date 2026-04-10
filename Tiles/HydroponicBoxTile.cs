using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.ObjectData;
using EndfieldIndustry.TileEntities;

namespace EndfieldIndustry.Tiles
{
	public class HydroponicBoxTile : ModTile
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/水培箱_P_gap1";

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = true;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.Width = 5;
			TileObjectData.newTile.Height = 3;
			TileObjectData.newTile.Origin = new Point16(2, 2);
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinatePadding = 1;
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<HydroponicBoxTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);

			RegisterItemDrop(ModContent.ItemType<Items.HydroponicBoxItem>());
			AddMapEntry(new Color(100, 180, 100), CreateMapEntryName());
			DustType = DustID.Stone;
			HitSound = SoundID.Tink;
		}

		public override bool RightClick(int i, int j)
		{
			Tile tile = Framing.GetTileSafely(i, j);
			const int step = 17;
			int topLeftX = i - (tile.TileFrameX / step);
			int topLeftY = j - (tile.TileFrameY / step);
			Systems.MachineUISystem.OpenHydroponicBox(new Point16(topLeftX, topLeftY));
			return true;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient) return;
			Point16 pos = new Point16(i, j);
			if (TileEntity.ByPosition.TryGetValue(pos, out var te) && te is HydroponicBoxTE m)
			{
				var src = new EntitySource_TileBreak(i, j);
				if (m.FishEggInput != null && !m.FishEggInput.IsAir)
					Item.NewItem(src, i * 16, j * 16, 5 * 16, 3 * 16, m.FishEggInput.type, m.FishEggInput.stack);
				if (m.Output != null && !m.Output.IsAir)
					Item.NewItem(src, i * 16, j * 16, 5 * 16, 3 * 16, m.Output.type, m.Output.stack);
				m.Kill(pos.X, pos.Y);
			}
		}

		public override void NearbyEffects(int i, int j, bool closer)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient) return;
			Tile tile = Framing.GetTileSafely(i, j);
			const int step = 17;
			int topLeftX = i - (tile.TileFrameX / step);
			int topLeftY = j - (tile.TileFrameY / step);
			if (i != topLeftX || j != topLeftY) return;
			Point16 pos = new Point16(topLeftX, topLeftY);
			if (!TileEntity.ByPosition.ContainsKey(pos))
				ModContent.GetInstance<HydroponicBoxTE>().Place(pos.X, pos.Y);
		}

		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
		{
			const int step = 17;
			Tile tile = Framing.GetTileSafely(i, j);
			Texture2D tex = TextureAssets.Tile[Type].Value;
			if (tex == null) return true;
			(int offX, int offY) = InferGapSheetOffsets(tex.Width, tex.Height, 5, 3);
			int localX = tile.TileFrameX / step;
			int localY = tile.TileFrameY / step;
			int srcX = offX + localX * step;
			int srcY = offY + localY * step;
			if (srcX < 0 || srcY < 0 || srcX + 16 > tex.Width || srcY + 16 > tex.Height) return false;
			var data = TileObjectData.GetTileData(Type, 0);
			int drawYOffset = data?.DrawYOffset ?? 0;
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			Vector2 pos = new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y + drawYOffset) + zero;
			spriteBatch.Draw(tex, pos, new Rectangle(srcX, srcY, 16, 16), Lighting.GetColor(i, j));
			return false;
		}

		public override bool PreDrawPlacementPreview(int i, int j, SpriteBatch spriteBatch, ref Rectangle frame, ref Vector2 position, ref Color color, bool validPlacement, ref SpriteEffects spriteEffects)
		{
			Texture2D tex = TextureAssets.Tile[Type].Value;
			if (tex == null) return true;
			var data = TileObjectData.GetTileData(Type, 0);
			int wTiles = data?.Width ?? 1;
			int hTiles = data?.Height ?? 1;
			const int step = 17;
			int localX = frame.X / step;
			int localY = frame.Y / step;
			if (localX < 0 || localY < 0 || localX >= wTiles || localY >= hTiles) return false;
			if (localX != 0 || localY != 0) return false;
			int impliedTopLeftX = i - localX;
			int impliedTopLeftY = j - localY;
			(int offX, int offY) = InferGapSheetOffsets(tex.Width, tex.Height, 5, 3);
			int drawYOffset = data?.DrawYOffset ?? 0;
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			for (int dx = 0; dx < wTiles; dx++)
				for (int dy = 0; dy < hTiles; dy++)
				{
					int srcX = offX + dx * step;
					int srcY = offY + dy * step;
					if (srcX < 0 || srcY < 0 || srcX + 16 > tex.Width || srcY + 16 > tex.Height) continue;
					Vector2 drawPos = new Vector2((impliedTopLeftX + dx) * 16 - (int)Main.screenPosition.X, (impliedTopLeftY + dy) * 16 - (int)Main.screenPosition.Y + drawYOffset) + zero;
					spriteBatch.Draw(tex, drawPos, new Rectangle(srcX, srcY, 16, 16), color, 0f, Vector2.Zero, 1f, spriteEffects, 0f);
				}
			return false;
		}

		private static (int offX, int offY) InferGapSheetOffsets(int rawW, int rawH, int tilesX, int tilesY)
		{
			int contentW = tilesX * 16 + (tilesX - 1);
			int contentH = tilesY * 16 + (tilesY - 1);
			int extraX = rawW - contentW;
			int extraY = rawH - contentH;
			int offX = extraX >= 2 ? (1 + (extraX - 2) / 2) : (extraX > 0 ? extraX / 2 : 0);
			int offY = extraY >= 2 ? (extraY - 1) : (extraY > 0 ? extraY : 0);
			if (offX < 0) offX = 0;
			if (offY < 0) offY = 0;
			return (offX, offY);
		}
	}
}
