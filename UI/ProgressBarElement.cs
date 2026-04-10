using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;

namespace EndfieldIndustry.UI
{
	internal class ProgressBarElement : UIElement
	{
		private float _progress;
		private Color _backgroundColor = new Color(63, 65, 151) * 0.7f;
		private Color _progressColor = Color.White;

		public ProgressBarElement()
		{
			_progress = 0f;
		}

		public void SetProgress(float progress)
		{
			_progress = Utils.Clamp(progress, 0f, 1f);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Rectangle dimensions = GetDimensions().ToRectangle();
			
			// 绘制背景
			spriteBatch.Draw(TextureAssets.MagicPixel.Value, dimensions, _backgroundColor);

			// 绘制进度条
			if (_progress > 0f)
			{
				Rectangle progressRect = new Rectangle(
					dimensions.X,
					dimensions.Y,
					(int)(dimensions.Width * _progress),
					dimensions.Height
				);
				spriteBatch.Draw(TextureAssets.MagicPixel.Value, progressRect, _progressColor);
			}

			// 绘制边框
			DrawBorder(spriteBatch, dimensions);
		}

		private void DrawBorder(SpriteBatch spriteBatch, Rectangle rect)
		{
			Color borderColor = Color.Black;
			int borderWidth = 2;

			// 上边框
			spriteBatch.Draw(TextureAssets.MagicPixel.Value, 
				new Rectangle(rect.X, rect.Y, rect.Width, borderWidth), borderColor);
			// 下边框
			spriteBatch.Draw(TextureAssets.MagicPixel.Value, 
				new Rectangle(rect.X, rect.Bottom - borderWidth, rect.Width, borderWidth), borderColor);
			// 左边框
			spriteBatch.Draw(TextureAssets.MagicPixel.Value, 
				new Rectangle(rect.X, rect.Y, borderWidth, rect.Height), borderColor);
			// 右边框
			spriteBatch.Draw(TextureAssets.MagicPixel.Value, 
				new Rectangle(rect.Right - borderWidth, rect.Y, borderWidth, rect.Height), borderColor);
		}
	}
}
