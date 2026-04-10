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

	public class HydroponicBoxUIState : UIState

	{

		private UIPanel _panel;

		private UIText _title;

		// Left column: top slot (empty/reserved), bottom slot = fish egg input

		private VanillaItemSlotWrapper _slotTopLeft;  // reserved, empty

		private VanillaItemSlotWrapper _slotFishEgg;  // fish egg input

		// Center: fish selector button

		private FishSelectButton _fishBtn;

		// Right: output slot

		private VanillaItemSlotWrapper _slotOutput;

		private ProgressBarElement _progressBar;

		private UIText _progressText;

		private HydroponicBoxTE _te;



		public void SetTarget(HydroponicBoxTE te)

		{

			_te = te;

			if (_fishBtn != null) _fishBtn.SetTE(te);

		}



		public override void OnInitialize()

		{

			_panel = new UIPanel();

			_panel.SetPadding(12);

			_panel.Width.Set(340, 0f);

			_panel.Height.Set(200, 0f);

			_panel.HAlign = 0.5f;

			_panel.VAlign = 0.5f;

			Append(_panel);



			_title = new UIText("水培箱");

			_title.Top.Set(0f, 0f);

			_title.Left.Set(0f, 0f);

			_title.Width.Set(-44, 1f);

			_panel.Append(_title);



			float baseTop = 36f;

			float leftCol = 16f;

			float midCol = 100f;

			float rightCol = 200f;



			// Top-left slot (reserved/empty - greyed out, cannot place items)

			_slotTopLeft = new VanillaItemSlotWrapper(() => new Item(),

				item => { }, // ignore

				context: ItemSlot.Context.BankItem, scale: 0.85f);

			_slotTopLeft.Left.Set(leftCol, 0f);

			_slotTopLeft.Top.Set(baseTop, 0f);

			_slotTopLeft.ValidItemFunc = _ => false; // nothing can be placed

			_slotTopLeft.IconItemTypeFunc = () => (_te != null && PipeLayerSystem.IsHydroConnected(_te)) ? ModContent.ItemType<Items.WaterStationIconItem>() : 0;

			_panel.Append(_slotTopLeft);



			// Bottom-left slot: fish egg input

			int fishEggType = ModContent.ItemType<Items.FishEggItem>();

			_slotFishEgg = new VanillaItemSlotWrapper(

				() => _te?.FishEggInput ?? new Item(),

				item => { if (_te != null) _te.FishEggInput = item.Clone(); },

				context: ItemSlot.Context.BankItem, scale: 0.85f);

			_slotFishEgg.Left.Set(leftCol, 0f);

			_slotFishEgg.Top.Set(baseTop + 52f, 0f);

			_slotFishEgg.ValidItemFunc = item => item.IsAir || item.type == fishEggType;

			_panel.Append(_slotFishEgg);



			// Center: fish selector button

			_fishBtn = new FishSelectButton();

			_fishBtn.Width.Set(48f, 0f);

			_fishBtn.Height.Set(48f, 0f);

			_fishBtn.Left.Set(midCol, 0f);

			_fishBtn.Top.Set(baseTop + 14f, 0f);

			_fishBtn.SetTE(_te);

			_fishBtn.OnLeftClick += (_, _) => MachineUISystem.OpenFishSelector(_te);

			_panel.Append(_fishBtn);



			// Right: output slot

			_slotOutput = new VanillaItemSlotWrapper(

				() => _te?.Output ?? new Item(),

				item => { if (_te != null) _te.Output = item.Clone(); },

				context: ItemSlot.Context.BankItem, scale: 0.85f);

			_slotOutput.Left.Set(rightCol, 0f);

			_slotOutput.Top.Set(baseTop + 14f, 0f);

			_slotOutput.ValidItemFunc = item => item.IsAir;

			_panel.Append(_slotOutput);



			_progressBar = new ProgressBarElement();

			_progressBar.Width.Set(-24f, 1f);

			_progressBar.Height.Set(16f, 0f);

			_progressBar.Left.Set(12f, 0f);

			_progressBar.Top.Set(-36f, 1f);

			_panel.Append(_progressBar);



			_progressText = new UIText(string.Empty);

			_progressText.Left.Set(12f, 0f);

			_progressText.Top.Set(-18f, 1f);

			_panel.Append(_progressText);



			var closeBtn = new CloseButton(() => MachineUISystem.CloseHydroponicBox());

			closeBtn.Width.Set(22, 0f); closeBtn.Height.Set(22, 0f);

			closeBtn.Left.Set(-24, 1f); closeBtn.Top.Set(0, 0f);

			_panel.Append(closeBtn);

		}



		public override void Update(GameTime gameTime)

		{

			base.Update(gameTime);

			if (_panel != null && _panel.ContainsPoint(new Vector2(Main.mouseX, Main.mouseY)))

				Main.LocalPlayer.mouseInterface = true;

			UpdateProgress();

		}



		private void UpdateProgress()

		{

			if (_te == null) return;

			int prog = System.Math.Clamp(_te.Progress, 0, HydroponicBoxTE.TicksPerCycle);
			float pct = HydroponicBoxTE.TicksPerCycle <= 0 ? 0f : prog / (float)HydroponicBoxTE.TicksPerCycle;
			bool powered = EndfieldPowerSystem.IsMachinePoweredHorizontal(_te.Position.X, _te.Position.X + 4);

			string text;

			if (!powered) { pct = 0f; text = "未通电"; }

			else if (_te.FishEggInput == null || _te.FishEggInput.IsAir) { pct = 0f; text = "缺少鱼卵"; }

			else if (_te.TargetFishType <= 0) { pct = 0f; text = "未选择目标鱼获"; }

			else if (!PipeLayerSystem.IsHydroConnected(_te)) { pct = 0f; text = "未接入水管"; }

			else

			{

				int rem = (int)System.Math.Ceiling((HydroponicBoxTE.TicksPerCycle - prog) / 60f);

				text = rem <= 0 ? "即将完成" : $"剩余 {rem} 秒";

			}

			_progressBar?.SetProgress(pct);

			_progressText?.SetText(text);

		}



		// --- Fish select button (center slot) ---

		private class FishSelectButton : UIElement

		{

			private HydroponicBoxTE _te;

			public void SetTE(HydroponicBoxTE te) => _te = te;



			protected override void DrawSelf(SpriteBatch spriteBatch)

			{

				CalculatedStyle dim = GetDimensions();

				bool hov = ContainsPoint(new Vector2(Main.mouseX, Main.mouseY));

				if (hov) Main.LocalPlayer.mouseInterface = true;



				// Draw slot background

				var bg = Terraria.GameContent.TextureAssets.MagicPixel.Value;

				spriteBatch.Draw(bg, new Rectangle((int)dim.X, (int)dim.Y, (int)dim.Width, (int)dim.Height),

					hov ? new Color(60, 100, 180, 200) : new Color(40, 40, 60, 160));



				int fishType = _te?.TargetFishType ?? 0;

				if (fishType > 0)

				{

					Main.instance.LoadItem(fishType);

					var tex = Terraria.GameContent.TextureAssets.Item[fishType]?.Value;

					if (tex != null)

					{

						float scale = 36f / System.Math.Max(tex.Width, tex.Height);

						spriteBatch.Draw(tex, new Vector2(dim.X + dim.Width * 0.5f, dim.Y + dim.Height * 0.5f),

							null, Color.White, 0f, new Vector2(tex.Width * 0.5f, tex.Height * 0.5f), scale, SpriteEffects.None, 0f);

					}

					if (hov) Main.instance.MouseText(Terraria.Lang.GetItemNameValue(fishType));

				}

				else

				{

					Utils.DrawBorderString(spriteBatch, "?", new Vector2(dim.X + dim.Width * 0.5f - 5f, dim.Y + dim.Height * 0.5f - 8f), hov ? Color.Yellow : Color.Gray, 1.2f);

					if (hov) Main.instance.MouseText("点击选择目标鱼获");

				}

			}

		}

	}

}

