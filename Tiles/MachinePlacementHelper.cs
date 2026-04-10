using Terraria;

namespace EndfieldIndustry.Tiles
{
	internal static class MachinePlacementHelper
	{
		public const int FrameStep = 17;

		public static int GetStyleSpan(int widthTiles) => widthTiles * FrameStep;

		public static int GetLocalFrameX(Tile tile, int widthTiles)
		{
			int span = GetStyleSpan(widthTiles);
			int frameX = tile.TileFrameX % span;
			if (frameX < 0)
				frameX += span;
			return frameX;
		}

		public static bool IsFacingLeft(Tile tile, int widthTiles)
		{
			int span = GetStyleSpan(widthTiles);
			return span > 0 && tile.TileFrameX / span % 2 != 0;
		}

		public static bool IsFacingLeft(int tileType, int topLeftX, int topLeftY, int widthTiles)
		{
			if (!WorldGen.InWorld(topLeftX, topLeftY, 2))
				return false;
			Tile tile = Framing.GetTileSafely(topLeftX, topLeftY);
			return tile.HasTile && tile.TileType == tileType && IsFacingLeft(tile, widthTiles);
		}

		public static void GetTopLeftFromTileFrame(int i, int j, Tile tile, int widthTiles, out int topLeftX, out int topLeftY, out bool facingLeft)
		{
			facingLeft = IsFacingLeft(tile, widthTiles);
			topLeftX = i - (GetLocalFrameX(tile, widthTiles) / FrameStep);
			topLeftY = j - (tile.TileFrameY / FrameStep);
		}
	}
}
