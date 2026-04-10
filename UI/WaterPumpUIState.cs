using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace EndfieldIndustry.UI
{
	internal class WaterPumpUIState : UIState
	{
		private UIPanel _panel;
		private UIText _title;
		private UIText _storageText;
		private Terraria.DataStructures.Point16 _topLeft;

		public void SetTarget(Terraria.DataStructures.Point16 topLeft)
		{
			_topLeft = topLeft;
			RefreshText();
		}

		public override void OnInitialize()
		{
			_panel = new UIPanel();
			_panel.SetPadding(12);
			_panel.Width.Set(320, 0f);
			_panel.Height.Set(140, 0f);
			_panel.HAlign = 0.5f;
			_panel.VAlign = 0.5f;
			Append(_panel);

			_title = new UIText("水泵");
			_title.Left.Set(0, 0f);
			_title.Top.Set(0, 0f);
			_panel.Append(_title);

			_storageText = new UIText("储水量：∞");
			_storageText.Left.Set(0, 0f);
			_storageText.Top.Set(40, 0f);
			_panel.Append(_storageText);

			var closeBtn = new CloseButton(() => Systems.WaterPumpUISystem.Close());
			closeBtn.Width.Set(22, 0f);
			closeBtn.Height.Set(22, 0f);
			closeBtn.Left.Set(-26, 1f);
			closeBtn.Top.Set(0, 0f);
			_panel.Append(closeBtn);
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (_panel != null && _panel.ContainsPoint(new Vector2(Main.mouseX, Main.mouseY)))
				Main.LocalPlayer.mouseInterface = true;
			RefreshText();
		}

		private void RefreshText()
		{
			if (_storageText == null)
				return;
			_storageText.SetText("储水量：∞");
		}
	}
}
