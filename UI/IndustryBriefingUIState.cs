using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;
using Terraria.GameContent.UI.Elements;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.UI
{
	internal class IndustryBriefingUIState : UIState
	{
		private UIPanel _panel;
		private UIList _list;
		private UIScrollbar _scroll;

		public override void OnInitialize()
		{
			_panel = new UIPanel();
			_panel.SetPadding(10f);
			_panel.Width.Set(620f, 0f);
			_panel.Height.Set(430f, 0f);
			_panel.HAlign = 0.5f;
			_panel.VAlign = 0.5f;
			Append(_panel);

			var title = new UIText("工业简报", 0.9f);
			title.Left.Set(0f, 0f);
			title.Top.Set(0f, 0f);
			title.Width.Set(-44f, 1f);
			_panel.Append(title);

			var close = new CloseButton(() => IndustryBriefingSystem.Close());
			close.Width.Set(22f, 0f);
			close.Height.Set(22f, 0f);
			close.Left.Set(-24f, 1f);
			close.Top.Set(0f, 0f);
			_panel.Append(close);

			_list = new UIList();
			_list.Top.Set(32f, 0f);
			_list.Width.Set(-20f, 1f);
			_list.Height.Set(-36f, 1f);
			_list.ListPadding = 6f;
			_panel.Append(_list);

			_scroll = new UIScrollbar();
			_scroll.Top.Set(32f, 0f);
			_scroll.Height.Set(-36f, 1f);
			_scroll.HAlign = 1f;
			_panel.Append(_scroll);
			_list.SetScrollbar(_scroll);
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (_panel != null && _panel.ContainsPoint(new Vector2(Main.mouseX, Main.mouseY)))
				Main.LocalPlayer.mouseInterface = true;
			Rebuild();
		}

		private void Rebuild()
		{
			if (_list == null)
				return;

			_list.Clear();
			var rows = IndustryBriefingSystem.CollectRows();
			if (rows.Count == 0)
			{
				_list.Add(new UIText("当前没有正在生产的机器", 0.82f));
				return;
			}

			string currentCategory = null;
			foreach (var row in rows)
			{
				if (currentCategory != row.Category)
				{
					currentCategory = row.Category;
					var header = new UIText("【" + currentCategory + "】", 0.74f, false);
					header.Width.Set(0f, 1f);
					_list.Add(header);
					_list.Add(new BriefingHeaderRow());
				}

				var line = new BriefingDataRow(row);
				line.Width.Set(0f, 1f);
				line.Height.Set(28f, 0f);
				_list.Add(line);
			}
		}

		private class BriefingHeaderRow : UIElement
		{
			protected override void DrawSelf(SpriteBatch spriteBatch)
			{
				CalculatedStyle dim = GetDimensions();
				Vector2 pos = new Vector2(dim.X + 6f, dim.Y + 4f);
				Color color = new Color(210, 210, 210);
				Utils.DrawBorderString(spriteBatch, "机器", pos, color, 0.72f);
				Utils.DrawBorderString(spriteBatch, "|", new Vector2(dim.X + 120f, dim.Y + 4f), color, 0.72f);
				Utils.DrawBorderString(spriteBatch, "产物", new Vector2(dim.X + 136f, dim.Y + 4f), color, 0.72f);
				Utils.DrawBorderString(spriteBatch, "|", new Vector2(dim.X + 340f, dim.Y + 4f), color, 0.72f);
				Utils.DrawBorderString(spriteBatch, "产能", new Vector2(dim.X + 356f, dim.Y + 4f), color, 0.72f);
				Utils.DrawBorderString(spriteBatch, "|", new Vector2(dim.X + 458f, dim.Y + 4f), color, 0.72f);
				Utils.DrawBorderString(spriteBatch, "进度", new Vector2(dim.X + 474f, dim.Y + 4f), color, 0.72f);
			}
		}

		private class BriefingDataRow : UIElement
		{
			private readonly IndustryBriefingSystem.BriefRow _row;

			public BriefingDataRow(IndustryBriefingSystem.BriefRow row)
			{
				_row = row;
			}

			protected override void DrawSelf(SpriteBatch spriteBatch)
			{
				CalculatedStyle dim = GetDimensions();
				Color color = Color.White;
				float y = dim.Y + 5f;
				Utils.DrawBorderString(spriteBatch, _row.Machine, new Vector2(dim.X + 6f, y), color, 0.7f);
				Utils.DrawBorderString(spriteBatch, "|", new Vector2(dim.X + 120f, y), color, 0.7f);

				DrawItemSlotIcon(spriteBatch, new Vector2(dim.X + 136f, dim.Y + 4f), _row.ProductType);
				Utils.DrawBorderString(spriteBatch, _row.Product, new Vector2(dim.X + 160f, y), color, 0.7f);

				Utils.DrawBorderString(spriteBatch, "|", new Vector2(dim.X + 340f, y), color, 0.7f);
				Utils.DrawBorderString(spriteBatch, _row.PerMinute.ToString("0.0") + "/分钟", new Vector2(dim.X + 356f, y), color, 0.7f);
				Utils.DrawBorderString(spriteBatch, "|", new Vector2(dim.X + 458f, y), color, 0.7f);

				Rectangle bg = new Rectangle((int)dim.X + 474, (int)dim.Y + 7, 96, 14);
				spriteBatch.Draw(TextureAssets.MagicPixel.Value, bg, new Color(40, 50, 58, 220));
				Rectangle fill = new Rectangle(bg.X + 1, bg.Y + 1, (int)((bg.Width - 2) * MathHelper.Clamp(_row.Progress / 100f, 0f, 1f)), bg.Height - 2);
				spriteBatch.Draw(TextureAssets.MagicPixel.Value, fill, new Color(120, 210, 160));
				Utils.DrawBorderString(spriteBatch, _row.Progress.ToString("0.0") + "%", new Vector2(bg.X + 28f, dim.Y + 3f), Color.White, 0.58f);
			}

			private static void DrawItemSlotIcon(SpriteBatch spriteBatch, Vector2 pos, int itemType)
			{
				if (itemType <= 0)
					return;

				Item item = new Item();
				item.SetDefaults(itemType);
				if (item.IsAir)
					return;

				Texture2D tex = TextureAssets.Item[itemType].Value;
				if (tex == null)
					return;

				Rectangle frame = Main.itemAnimations[itemType]?.GetFrame(tex) ?? tex.Frame();
				float scale = 18f / System.Math.Max(frame.Width, frame.Height);
				Vector2 origin = frame.Size() * 0.5f;
				Vector2 drawPos = pos + new Vector2(9f, 9f);
				spriteBatch.Draw(tex, drawPos, frame, Color.White, 0f, origin, scale, SpriteEffects.None, 0f);
			}
		}
	}
}
