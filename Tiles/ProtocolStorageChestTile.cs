using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace EndfieldIndustry.Tiles
{
	public class ProtocolStorageChestTile : ModTile
	{
		private const int SheetCellsX = 7;
		private const int SheetCellsY = 7;

		private static bool _sheetOffsetComputed;
		private static int _sheetOffX;
		private static int _sheetOffY;

		public override string Texture => "EndfieldIndustry/Content/Images/Item/协议储存箱_gap1";

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			TileID.Sets.DisableSmartCursor[Type] = true;
			AddMapEntry(new Color(200, 200, 200), CreateMapEntryName());
			RegisterItemDrop(ModContent.ItemType<Items.ProtocolStorageChestItem>());

			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.Width = SheetCellsX;
			TileObjectData.newTile.Height = SheetCellsY;
			TileObjectData.newTile.Origin = new Point16(3, 6);
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinatePadding = 1;
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16, 16, 16, 16, 16 };
			TileObjectData.newTile.StyleWrapLimit = 1;
			TileObjectData.newTile.StyleMultiplier = 1;
			TileObjectData.newTile.StyleLineSkip = 1;
			TileObjectData.newTile.RandomStyleRange = 0;
			TileObjectData.newTile.StyleHorizontal = true;
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.addTile(Type);
		}

		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
		{
			const int step = 16 + 1;
			Tile tile = Framing.GetTileSafely(i, j);
			Texture2D tex = TextureAssets.Tile[Type].Value;
			if (tex == null)
				return true;

			EnsureSheetOffset(tex);
			int localX = (tile.TileFrameX / step) % SheetCellsX;
			int localY = (tile.TileFrameY / step) % SheetCellsY;
			int srcX = _sheetOffX + localX * step;
			int srcY = _sheetOffY + localY * step;
			if (srcX < 0 || srcY < 0 || srcX + 16 > tex.Width || srcY + 16 > tex.Height)
				return false;

			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			Vector2 pos = new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y) + zero;
			Color color = Lighting.GetColor(i, j);
			spriteBatch.Draw(tex, pos, new Rectangle(srcX, srcY, 16, 16), color);
			return false;
		}

		public override bool PreDrawPlacementPreview(int i, int j, SpriteBatch spriteBatch, ref Rectangle frame, ref Vector2 position, ref Color color, bool validPlacement, ref SpriteEffects spriteEffects)
		{
			Texture2D tex = TextureAssets.Tile[Type].Value;
			if (tex == null)
				return true;

			var data = TileObjectData.GetTileData(Type, 0);
			int wTiles = data?.Width ?? 1;
			int hTiles = data?.Height ?? 1;
			const int step = 16 + 1;
			int localX = frame.X / step;
			int localY = frame.Y / step;
			if (localX < 0 || localY < 0 || localX >= wTiles || localY >= hTiles)
				return false;
			if (localX != 0 || localY != 0)
				return false;

			int impliedTopLeftX = i - localX;
			int impliedTopLeftY = j - localY;
			EnsureSheetOffset(tex);
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			for (int dx = 0; dx < wTiles; dx++)
			{
				for (int dy = 0; dy < hTiles; dy++)
				{
					int srcX = _sheetOffX + dx * step;
					int srcY = _sheetOffY + dy * step;
					if (srcX < 0 || srcY < 0 || srcX + 16 > tex.Width || srcY + 16 > tex.Height)
						continue;
					Vector2 drawPos = new Vector2((impliedTopLeftX + dx) * 16 - (int)Main.screenPosition.X, (impliedTopLeftY + dy) * 16 - (int)Main.screenPosition.Y) + zero;
					spriteBatch.Draw(tex, drawPos, new Rectangle(srcX, srcY, 16, 16), color, 0f, Vector2.Zero, 1f, spriteEffects, 0f);
				}
			}
			return false;
		}

		private static void EnsureSheetOffset(Texture2D tex)
		{
			if (_sheetOffsetComputed)
				return;
			_sheetOffsetComputed = true;
			(_sheetOffX, _sheetOffY) = InferGapSheetOffsets(tex.Width, tex.Height, tilesX: SheetCellsX, tilesY: SheetCellsY);
		}

		private static (int offX, int offY) InferGapSheetOffsets(int rawW, int rawH, int tilesX, int tilesY)
		{
			int contentW = tilesX * 16 + (tilesX - 1) * 1;
			int contentH = tilesY * 16 + (tilesY - 1) * 1;
			int extraX = rawW - contentW;
			int extraY = rawH - contentH;
			int offX = extraX >= 2 ? (1 + ((extraX - 2) / 2)) : (extraX > 0 ? (extraX / 2) : 0);
			int offY = extraY >= 2 ? (extraY - 1) : (extraY > 0 ? extraY : 0);
			if (offX < 0) offX = 0;
			if (offY < 0) offY = 0;
			return (offX, offY);
		}
	}
}
