using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.UI;

namespace EndfieldIndustry.UI
{
	internal class VanillaItemSlotWrapper : UIElement
	{
		private readonly int _context;
		private readonly float _scale;
		internal Func<Item, bool> ValidItemFunc;
		internal Func<bool> CanInteractFunc = null;
		internal Func<int> IconItemTypeFunc = null;
		internal Func<Item> GetItem;
		internal Action<Item> SetItem;
		internal Action OnItemChanged = null;

		public VanillaItemSlotWrapper(Func<Item> getItem, Action<Item> setItem, int context = ItemSlot.Context.BankItem, float scale = 1f)
		{
			GetItem = getItem;
			SetItem = setItem;
			_context = context;
			_scale = scale;

			Width.Set(TextureAssets.InventoryBack9.Value.Width * scale, 0f);
			Height.Set(TextureAssets.InventoryBack9.Value.Height * scale, 0f);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			if (GetItem == null || SetItem == null)
				return;

			float oldScale = Main.inventoryScale;
			Main.inventoryScale = _scale;

			Rectangle rectangle = GetDimensions().ToRectangle();
			Item item = GetItem();
			Item old = item.Clone();

			bool canInteract = CanInteractFunc == null || CanInteractFunc();
			if (canInteract && ContainsPoint(Main.MouseScreen) && !PlayerInput.IgnoreMouseInterface)
			{
				Main.LocalPlayer.mouseInterface = true;
				if (ValidItemFunc == null || ValidItemFunc(Main.mouseItem))
				{
					ItemSlot.Handle(ref item, _context);
				}
			}

			ItemSlot.Draw(spriteBatch, ref item, _context, rectangle.TopLeft());

			if ((item == null || item.IsAir) && IconItemTypeFunc != null)
			{
				int iconType = IconItemTypeFunc();
				if (iconType > 0)
				{
					Main.instance.LoadItem(iconType);
					Texture2D tex = TextureAssets.Item[iconType]?.Value;
					if (tex != null)
					{
						float fit = rectangle.Width - 8f;
						float scale = fit / System.Math.Max(tex.Width, tex.Height);
						Vector2 center = rectangle.TopLeft() + new Vector2(rectangle.Width * 0.5f, rectangle.Height * 0.5f);
						spriteBatch.Draw(tex, center, null, Color.White * 0.95f, 0f, new Vector2(tex.Width * 0.5f, tex.Height * 0.5f), scale, SpriteEffects.None, 0f);
					}
				}
			}

			Main.inventoryScale = oldScale;

			if (item.type != old.type || item.stack != old.stack || item.prefix != old.prefix)
			{
				SetItem(item);
				OnItemChanged?.Invoke();
			}
		}
	}
}
