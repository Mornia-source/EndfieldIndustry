using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.Tiles
{
	public class WaterPumpTile : ModTile
	{
		public const int WidthTiles = 6;
		public const int HeightTiles = 7;

		public override string Texture => "EndfieldIndustry/Content/Images/Item/水泵_P_gap1";

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = true;
			
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.Width = WidthTiles;
			TileObjectData.newTile.Height = HeightTiles;
			TileObjectData.newTile.Origin = new Point16(2, 6);
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinatePadding = 1;
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16, 16, 16, 16, 16 };
			TileObjectData.newTile.StyleHorizontal = true;
			TileObjectData.newTile.Direction = TileObjectDirection.PlaceRight;
			
			TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
			TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceLeft;
			TileObjectData.addAlternate(1);
			
			TileObjectData.addTile(Type);

			RegisterItemDrop(ModContent.ItemType<Items.WaterPumpItem>());
			AddMapEntry(new Color(140, 180, 220), CreateMapEntryName());
			DustType = DustID.Stone;
			HitSound = SoundID.Tink;
		}

		public override bool CanPlace(int i, int j)
		{
			int topLeftX = i - 2;
			int topLeftY = j - 6;
			return HasNearbyWaterAtOuterBottomCorner(topLeftX, topLeftY, facingLeft: true) || HasNearbyWaterAtOuterBottomCorner(topLeftX, topLeftY, facingLeft: false);
		}

		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch) => GapTileDrawHelper.Draw(Type, i, j, spriteBatch, WidthTiles, HeightTiles);
		public override bool PreDrawPlacementPreview(int i, int j, SpriteBatch spriteBatch, ref Rectangle frame, ref Vector2 position, ref Color color, bool validPlacement, ref SpriteEffects spriteEffects)
			=> GapTileDrawHelper.DrawPreview(Type, i, j, spriteBatch, frame, color, spriteEffects, WidthTiles, HeightTiles);

		public override bool RightClick(int i, int j)
		{
			Tile tile = Framing.GetTileSafely(i, j);
			MachinePlacementHelper.GetTopLeftFromTileFrame(i, j, tile, WidthTiles, out int topLeftX, out int topLeftY, out _);
			WaterPumpUISystem.Open(new Point16(topLeftX, topLeftY));
			return true;
		}

		private static bool HasNearbyWaterAtOuterBottomCorner(int topLeftX, int topLeftY, bool facingLeft)
		{
			int cornerX = facingLeft ? topLeftX : topLeftX + WidthTiles - 1;
			int cornerY = topLeftY + HeightTiles - 1;
			for (int dx = -1; dx <= 1; dx++)
				for (int dy = -1; dy <= 1; dy++)
				{
					int x = cornerX + dx;
					int y = cornerY + dy;
					if (!WorldGen.InWorld(x, y, 2))
						continue;
					Tile tile = Framing.GetTileSafely(x, y);
					if (tile.LiquidAmount > 0 && tile.LiquidType == LiquidID.Water)
						return true;
				}
			return false;
		}
	}
}
