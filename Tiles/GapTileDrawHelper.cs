using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace EndfieldIndustry.Tiles
{
	internal static class GapTileDrawHelper
	{
		public static bool Draw(int type, int i, int j, SpriteBatch spriteBatch, int tilesX, int tilesY)
		{
			const int step = MachinePlacementHelper.FrameStep;
			Tile tile = Framing.GetTileSafely(i, j);
			Texture2D tex = TextureAssets.Tile[type].Value;
			if (tex == null)
				return true;

			int styleSpan = MachinePlacementHelper.GetStyleSpan(tilesX);
			int styleBaseX = styleSpan > 0 ? (tile.TileFrameX / styleSpan) * styleSpan : 0;
			int localX = MachinePlacementHelper.GetLocalFrameX(tile, tilesX) / step;
			int localY = tile.TileFrameY / step;
			(int offX, int offY) = InferGapSheetOffsets(tex.Width, tex.Height, tilesX, tilesY);
			int srcLocalX = localX;
			int srcX = offX + styleBaseX + srcLocalX * step;
			int srcY = offY + localY * step;
			if (srcX < 0 || srcY < 0 || srcX + 16 > tex.Width || srcY + 16 > tex.Height)
			{
				srcX = offX + srcLocalX * step;
				if (srcX < 0 || srcY < 0 || srcX + 16 > tex.Width || srcY + 16 > tex.Height)
					return false;
			}

			var data = TileObjectData.GetTileData(type, 0);
			int drawYOffset = data?.DrawYOffset ?? 0;
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			Vector2 pos = new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y + drawYOffset) + zero;
			Color color = Lighting.GetColor(i, j);
			spriteBatch.Draw(tex, pos, new Rectangle(srcX, srcY, 16, 16), color);
			return false;
		}

		/// <param name="textureOverride">非 null 时使用该图集（须与默认切片同格数、同 gap 布局）；用于放置预览与地图瓦片使用不同 PNG 时。</param>
		/// <param name="extraDrawYOffset">叠加在 TileObjectData.DrawYOffset 上，仅影响本预览绘制（像素，正数向下）。</param>
		public static bool DrawPreview(int type, int i, int j, SpriteBatch spriteBatch, Rectangle frame, Color color, SpriteEffects spriteEffects, int tilesX, int tilesY, Texture2D textureOverride = null, int extraDrawYOffset = 0)
		{
			Texture2D tex = textureOverride ?? TextureAssets.Tile[type].Value;
			if (tex == null)
				return true;

			var data = TileObjectData.GetTileData(type, 0);
			int wTiles = data?.Width ?? 1;
			int hTiles = data?.Height ?? 1;
			const int step = MachinePlacementHelper.FrameStep;
			
			// 预览使用样式起始列，避免左右朝向时错误镜像导致贴图错乱
			int styleSpan = MachinePlacementHelper.GetStyleSpan(tilesX);
			int localX = (frame.X % styleSpan) / step;
			int localY = frame.Y / step;
			
			// Only the top-left tile of the multi-tile structure should initiate the preview draw for the whole machine
			if (localX != 0 || localY != 0)
				return false;

			int impliedTopLeftX = i - localX;
			int impliedTopLeftY = j - localY;
			(int offX, int offY) = InferGapSheetOffsets(tex.Width, tex.Height, tilesX, tilesY);
			int drawYOffset = (data?.DrawYOffset ?? 0) + extraDrawYOffset;
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			int styleBaseX = (frame.X / styleSpan) * styleSpan;
			
			for (int dx = 0; dx < wTiles; dx++)
			{
				for (int dy = 0; dy < hTiles; dy++)
				{
					int srcLocalX = dx;
					int srcX = offX + styleBaseX + srcLocalX * step;
					int srcY = offY + dy * step;
					if (srcX < 0 || srcY < 0 || srcX + 16 > tex.Width || srcY + 16 > tex.Height)
					{
						srcX = offX + srcLocalX * step;
						if (srcX < 0 || srcY < 0 || srcX + 16 > tex.Width || srcY + 16 > tex.Height)
							continue;
					}
					Vector2 drawPos = new Vector2((impliedTopLeftX + dx) * 16 - (int)Main.screenPosition.X, (impliedTopLeftY + dy) * 16 - (int)Main.screenPosition.Y + drawYOffset) + zero;
					// 已在图集中按列镜像 srcLocalX，若再叠加原版预览传入的 FlipHorizontally 会双重翻转导致贴图错乱
					spriteBatch.Draw(tex, drawPos, new Rectangle(srcX, srcY, 16, 16), color, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
				}
			}
			return false;
		}

		private static (int offX, int offY) InferGapSheetOffsets(int rawW, int rawH, int tilesX, int tilesY)
		{
			int contentW = tilesX * 16 + (tilesX - 1);
			int contentH = tilesY * 16 + (tilesY - 1);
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
