using Microsoft.Xna.Framework;

using Terraria;

using Terraria.GameContent.UI.Elements;

using Terraria.UI;

using EndfieldIndustry.TileEntities;

using EndfieldIndustry.Systems;



namespace EndfieldIndustry.UI

{

	internal class CoreStorageUIState : UIState

	{

		private UIPanel _panel;

		private UIText _title;

		private VanillaItemSlotWrapper[] _slots;

		private IntegratedCoreTE _core;



		public void SetTarget(IntegratedCoreTE core)

		{

			_core = core;

			UpdateLayout();

		}



		public override void OnInitialize()

		{

			_panel = new UIPanel();

			_panel.SetPadding(12);

			_panel.Width.Set(560, 0f);

			_panel.Height.Set(300, 0f);

			_panel.HAlign = 0.5f;

			_panel.VAlign = 0.5f;

			Append(_panel);



			_title = new UIText("仓储");

			_title.Top.Set(0, 0f);

			_title.Left.Set(0, 0f);

			_title.Width.Set(-44, 1f);

			_panel.Append(_title);



			_slots = new VanillaItemSlotWrapper[IntegratedCoreTE.Slots];

			for (int i = 0; i < _slots.Length; i++)

			{

				int idx = i;

				var slot = new VanillaItemSlotWrapper(

					getItem: () => GetItem(idx),

					setItem: item => SetItem(idx, item),

					context: Terraria.UI.ItemSlot.Context.BankItem,

					scale: 0.85f);

				slot.OnItemChanged = () => CoreStorageUISystem.NotifySlotChanged(idx, GetItem(idx));

				_panel.Append(slot);

				_slots[i] = slot;

			}



			var closeBtn = new CloseButton(() => CoreStorageUISystem.Close());

			closeBtn.Width.Set(24, 0f); closeBtn.Height.Set(24, 0f);

			closeBtn.Left.Set(-28, 1f); closeBtn.Top.Set(0, 0f);

			_panel.Append(closeBtn);



			UpdateLayout();

		}



		private Item GetItem(int index)

		{

			if (_core == null || _core.Items == null || index < 0 || index >= _core.Items.Length)

				return new Item();

			return _core.Items[index] ?? new Item();

		}



		private void SetItem(int index, Item item)

		{

			if (_core == null || _core.Items == null || index < 0 || index >= _core.Items.Length)

				return;

			_core.Items[index] = item.Clone();

		}



		private void UpdateLayout()

		{

			if (_slots == null)

				return;



			float startX = 24f;

			float startY = 46f;

			float stepX = 48f;

			float stepY = 48f;



			for (int row = 0; row < 4; row++)

			{

				for (int col = 0; col < 10; col++)

				{

					int idx = row * 10 + col;

					if (idx < 0 || idx >= _slots.Length)

						continue;

					_slots[idx].Left.Set(startX + col * stepX, 0f);

					_slots[idx].Top.Set(startY + row * stepY, 0f);

				}

			}



			Recalculate();

		}

	}

}

