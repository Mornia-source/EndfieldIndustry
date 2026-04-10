using System.Collections.Generic;

using Microsoft.Xna.Framework;

using Microsoft.Xna.Framework.Graphics;

using ReLogic.Content;

using Terraria;

using Terraria.GameContent;

using Terraria.GameContent.UI.Elements;

using Terraria.ModLoader;

using Terraria.UI;

using EndfieldIndustry.TileEntities;

using EndfieldIndustry.Systems;



namespace EndfieldIndustry.UI

{

	public class RecipeListUIState : UIState

	{

		private UIPanel _panel;

		private UIScrollbar _scrollbar;

		private UIList _list;

		private MachineKind _kind;

		private CloseButton _closeBtn;



		// Drag state

		private bool _dragging;

		private Vector2 _dragOffset;

		private float _panelLeft;

		private float _panelTop;



		public void SetKind(MachineKind kind)

		{

			_kind = kind;

			RebuildList();

		}



		public override void OnInitialize()

		{

			_panel = new UIPanel();

			_panel.SetPadding(10);

			_panel.Width.Set(280, 0f);

			_panel.Height.Set(300, 0f);

			// Default position: center-ish, slightly left so it doesn't overlap machine UI

			_panelLeft = -200f;

			_panelTop = -80f;

			_panel.HAlign = 0.5f;

			_panel.VAlign = 0.5f;

			_panel.Top.Set(_panelTop, 0f);

			_panel.Left.Set(_panelLeft, 0f);

			Append(_panel);



			var title = new UIText("配方一览");

			title.Top.Set(0f, 0f);

			title.Left.Set(0f, 0f);

			title.Width.Set(-80, 1f);

			_panel.Append(title);



			_list = new UIList();

			_list.Width.Set(-18f, 1f);

			_list.Height.Set(-30f, 1f);

			_list.Top.Set(28f, 0f);

			_list.ListPadding = 4f;

			_panel.Append(_list);



			_scrollbar = new UIScrollbar();

			_scrollbar.SetView(100f, 1000f);

			_scrollbar.Height.Set(-30f, 1f);

			_scrollbar.Top.Set(28f, 0f);

			_scrollbar.HAlign = 1f;

			_panel.Append(_scrollbar);

			_list.SetScrollbar(_scrollbar);



			_closeBtn = new CloseButton(() => MachineUISystem.CloseRecipeList());

			_closeBtn.Width.Set(22, 0f); _closeBtn.Height.Set(22, 0f);

			_closeBtn.Left.Set(-24, 1f); _closeBtn.Top.Set(0, 0f);

			_panel.Append(_closeBtn);

		}



		private void RebuildList()

		{

			if (_list == null) return;

			_list.Clear();

			MachineRecipe[] recipes = _kind switch

			{

				MachineKind.SeedHarvester => SeedHarvesterTE.Recipes,

				MachineKind.Planter => PlanterTE.Recipes,

				MachineKind.Refinery => RefineryTE.Recipes,

				MachineKind.Shaper => ShaperTE.Recipes,

				MachineKind.Bottler => BottlerTE.Recipes,

				_ => null,

			};

			if (recipes == null) return;

			foreach (var recipe in recipes)

			{

				var row = new RecipeRowElement(recipe);

				row.Width.Set(0f, 1f);

				row.Height.Set(32f, 0f);

				_list.Add(row);

			}

		}



		public override void Update(GameTime gameTime)

		{

			base.Update(gameTime);



			if (_panel == null) return;

			Vector2 mouse = new Vector2(Main.mouseX, Main.mouseY);



			if (_panel.ContainsPoint(mouse))

				Main.LocalPlayer.mouseInterface = true;



			// Drag logic：仅标题文字区域可拖拽；右上角关闭按钮所在区域不可拖拽，否则会拦截点击导致无法关闭

			CalculatedStyle pd = _panel.GetDimensions();

			Rectangle titleBar = new Rectangle((int)pd.X, (int)pd.Y, (int)pd.Width, 28);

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

				if (!Main.mouseLeft)

				{

					_dragging = false;

				}

				else

				{

					Vector2 newTopLeft = mouse - _dragOffset;

					// HAlign/VAlign=0.5 时：面板左上角 = 父级中心 + Left - 宽/2，故 Left = 目标左上角 - 父级中心 + 宽/2（不能用 screenWidth/2 代替父级中心）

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



		// --- Inner row element ---

		private class RecipeRowElement : UIElement

		{

			private readonly MachineRecipe _recipe;



			public RecipeRowElement(MachineRecipe recipe)

			{

				_recipe = recipe;

			}



			protected override void DrawSelf(SpriteBatch spriteBatch)

			{

				CalculatedStyle dim = GetDimensions();

				float x = dim.X + 2f;

				float y = dim.Y + 2f;

				const float iconSize = 20f; // slightly smaller

				const float colInput = 0f;

				const float colArrow = 26f;

				const float colOutput = 42f;                const float colName = 90f;



				// Input item icon

				DrawItemIcon(spriteBatch, _recipe.InputType, x + colInput, y, iconSize);

				// Input count

				Utils.DrawBorderString(spriteBatch, "x" + _recipe.InputCount, new Vector2(x + colInput, y + iconSize - 2f), Color.LightGray, 0.6f);



				// Arrow

				Utils.DrawBorderString(spriteBatch, "=>", new Vector2(x + colArrow, y + 6f), Color.White, 0.75f);



				// Output item icon

				DrawItemIcon(spriteBatch, _recipe.OutputType, x + colOutput, y, iconSize);

				// Output count

				string countStr = "x" + _recipe.OutputCount;

				Color countCol = _recipe.OutputCount > 1 ? Color.Yellow : Color.LightGray;

				Utils.DrawBorderString(spriteBatch, countStr, new Vector2(x + colOutput, y + iconSize - 2f), countCol, 0.6f);



				// Names

				string inputName = GetItemName(_recipe.InputType);

				string outputName = GetItemName(_recipe.OutputType);

				Utils.DrawBorderString(spriteBatch, $"{inputName} → {outputName}", new Vector2(x + colName, y + 6f), Color.White, 0.72f);

			}



			private static void DrawItemIcon(SpriteBatch sb, int itemType, float x, float y, float size)

			{

				if (itemType <= 0) return;

				Main.instance.LoadItem(itemType);

				Texture2D tex = TextureAssets.Item[itemType]?.Value;

				if (tex == null) return;

				float scale = size / System.Math.Max(tex.Width, tex.Height);

				sb.Draw(tex, new Vector2(x, y), null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

			}



			private static string GetItemName(int itemType)

			{

				if (itemType <= 0) return "?";

				try { return Terraria.Lang.GetItemNameValue(itemType); }

				catch { return itemType.ToString(); }

			}

		}

	}

}

