using System.Collections.Generic;

using Microsoft.Xna.Framework;

using Microsoft.Xna.Framework.Graphics;

using Terraria;

using Terraria.GameContent;

using Terraria.GameContent.UI.Elements;

using Terraria.ModLoader;

using Terraria.UI;

using EndfieldIndustry.TileEntities;



namespace EndfieldIndustry.UI

{

	public class FishSelectorUIState : UIState

	{

		private UIPanel _panel;

		private UIList _list;

		private UIScrollbar _scrollbar;

		private HydroponicBoxTE _te;

		private CloseButton _closeBtn;



		// Drag state

		private bool _dragging;

		private Vector2 _dragOffset;

		private float _panelLeft;

		private float _panelTop;



		public void SetTarget(HydroponicBoxTE te)

		{

			_te = te;

			RebuildList();

		}



		public override void OnInitialize()

		{

			_panelLeft = 180f;

			_panelTop = -60f;

			_panel = new UIPanel();

			_panel.SetPadding(10);

			_panel.Width.Set(240, 0f);

			_panel.Height.Set(300, 0f);

			_panel.HAlign = 0.5f;

			_panel.VAlign = 0.5f;

			_panel.Left.Set(_panelLeft, 0f);

			_panel.Top.Set(_panelTop, 0f);

			Append(_panel);



			var title = new UIText("选择鱼获");

			title.Top.Set(0f, 0f);

			title.Left.Set(0f, 0f);

			title.Width.Set(-80, 1f);

			_panel.Append(title);



			_list = new UIList();

			_list.Width.Set(-18f, 1f);

			_list.Height.Set(-30f, 1f);

			_list.Top.Set(26f, 0f);

			_list.ListPadding = 3f;

			_panel.Append(_list);



			_scrollbar = new UIScrollbar();

			_scrollbar.SetView(100f, 1000f);

			_scrollbar.Height.Set(-30f, 1f);

			_scrollbar.Top.Set(26f, 0f);

			_scrollbar.HAlign = 1f;

			_panel.Append(_scrollbar);

			_list.SetScrollbar(_scrollbar);



			_closeBtn = new CloseButton(() => Systems.MachineUISystem.CloseFishSelector());

			_closeBtn.Width.Set(22, 0f); _closeBtn.Height.Set(22, 0f);

			_closeBtn.Left.Set(-24, 1f); _closeBtn.Top.Set(0, 0f);

			_panel.Append(_closeBtn);

		}



		private void RebuildList()

		{

			if (_list == null) return;

			_list.Clear();

			foreach (int fishType in HydroponicBoxTE.FishOptions)

			{

				var row = new FishOptionRow(fishType, OnFishSelected);

				row.Width.Set(0f, 1f);

				row.Height.Set(28f, 0f);

				_list.Add(row);

			}

		}



		private void OnFishSelected(int fishType)

		{

			if (_te != null)

				_te.TargetFishType = fishType;

			Systems.MachineUISystem.CloseFishSelector();

		}



		public override void Update(GameTime gameTime)

		{

			base.Update(gameTime);

			if (_panel == null) return;

			Vector2 mouse = new Vector2(Main.mouseX, Main.mouseY);

			if (_panel.ContainsPoint(mouse)) Main.LocalPlayer.mouseInterface = true;



			CalculatedStyle pd = _panel.GetDimensions();

			Rectangle titleBar = new Rectangle((int)pd.X, (int)pd.Y, (int)pd.Width, 26);

			bool overClose = false;

			if (_closeBtn != null)

			{

				CalculatedStyle cd = _closeBtn.GetDimensions();

				overClose = new Rectangle((int)cd.X, (int)cd.Y, (int)cd.Width, (int)cd.Height).Contains((int)mouse.X, (int)mouse.Y);

			}

			if (!_dragging && Main.mouseLeft && titleBar.Contains((int)mouse.X, (int)mouse.Y) && !overClose)

			{

				_dragging = true;

				_dragOffset = mouse - new Vector2(pd.X, pd.Y);

				Main.LocalPlayer.mouseInterface = true;

			}

			if (_dragging)

			{

				Main.LocalPlayer.mouseInterface = true;

				if (!Main.mouseLeft) { _dragging = false; }

				else

				{

					Vector2 newTopLeft = mouse - _dragOffset;

					CalculatedStyle rootDim = GetDimensions();

					float cx = rootDim.X + rootDim.Width * 0.5f;

					float cy = rootDim.Y + rootDim.Height * 0.5f;

					CalculatedStyle pdNow = _panel.GetDimensions();

					_panelLeft = newTopLeft.X - cx + pdNow.Width * 0.5f;

					_panelTop = newTopLeft.Y - cy + pdNow.Height * 0.5f;

					_panel.Left.Set(_panelLeft, 0f);

					_panel.Top.Set(_panelTop, 0f);

					_panel.Recalculate();

				}

			}

		}



		private class FishOptionRow : UIElement

		{

			private readonly int _fishType;

			private readonly System.Action<int> _onSelect;



			public FishOptionRow(int fishType, System.Action<int> onSelect)

			{

				_fishType = fishType;

				_onSelect = onSelect;

			}



			public override void OnInitialize()

			{

				OnLeftClick += (_, _) => _onSelect(_fishType);

			}



			protected override void DrawSelf(SpriteBatch spriteBatch)

			{

				CalculatedStyle dim = GetDimensions();

				bool hov = ContainsPoint(new Vector2(Main.mouseX, Main.mouseY));

				if (hov)

				{

					Main.LocalPlayer.mouseInterface = true;

					spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value,

						new Rectangle((int)dim.X, (int)dim.Y, (int)dim.Width, (int)dim.Height),

						new Color(80, 120, 200, 80));

				}



				Main.instance.LoadItem(_fishType);

				Texture2D tex = TextureAssets.Item[_fishType]?.Value;

				if (tex != null)

				{

					float scale = 20f / System.Math.Max(tex.Width, tex.Height);

					spriteBatch.Draw(tex, new Vector2(dim.X + 2f, dim.Y + 4f), null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

				}



				string name = Terraria.Lang.GetItemNameValue(_fishType);

				Utils.DrawBorderString(spriteBatch, name, new Vector2(dim.X + 26f, dim.Y + 5f), hov ? Color.Yellow : Color.White, 0.8f);

			}

		}

	}

}

