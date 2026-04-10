using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Localization;
using Terraria.UI;
using EndfieldIndustry.Players;
using EndfieldIndustry.Items.Equipment;

namespace EndfieldIndustry.Systems
{
	public class EquipmentGroupSlotSystem : ModSystem
	{
		private static FieldInfo _mainMHField;
		private const float EquipmentGroupSlotScaleMultiplier = 1.4f;
		private const float ExtraLeftOffsetPx = 56f;

		private static int GetMainMH()
		{
			try
			{
				_mainMHField ??= typeof(Main).GetField("mH", BindingFlags.NonPublic | BindingFlags.Static);
				if (_mainMHField != null)
					return (int)_mainMHField.GetValue(null);
			}
			catch
			{
			}
			return 0;
		}

		public override void ModifyInterfaceLayers(System.Collections.Generic.List<GameInterfaceLayer> layers)
		{
			int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Inventory", StringComparison.Ordinal));
			if (inventoryIndex == -1)
				return;

			layers.Insert(inventoryIndex, new LegacyGameInterfaceLayer(
				"EndfieldIndustry: Equipment Group Slots",
				DrawEquipmentGroupSlotsLayer,
				InterfaceScaleType.UI));
		}

		private bool DrawEquipmentGroupSlotsLayer()
		{
			if (Main.gameMenu)
				return true;
			if (!Main.playerInventory)
				return true;
			if (Main.EquipPage != 0)
				return true;

			Player player = Main.LocalPlayer;
			if (player == null || !player.active)
				return true;

			EquipmentGroupPlayer eg = player.GetModPlayer<EquipmentGroupPlayer>();
			if (eg == null || eg.EquipmentGroupSlots == null || eg.EquipmentGroupSlots.Length != 4)
				return true;

			float scale = Main.inventoryScale * EquipmentGroupSlotScaleMultiplier;
			int baseX = Main.screenWidth - 64 - 28;
			int baseY = 174 + GetMainMH();
			int slotSize = (int)(TextureAssets.InventoryBack.Value.Width * scale);
			int spacing = (int)(56 * scale);

			int dyeColumnX = baseX - spacing;
			int colX = dyeColumnX - spacing - (int)(ExtraLeftOffsetPx * scale);

			Rectangle coverRect = new Rectangle(colX, baseY, slotSize, spacing * 4);
			if (coverRect.Contains(Main.mouseX, Main.mouseY) && !PlayerInput.IgnoreMouseInterface)
			{
				player.mouseInterface = true;
				Main.blockMouse = true;
			}

			for (int i = 0; i < 4; i++)
			{
				Rectangle rect = new Rectangle(colX, baseY + i * spacing, slotSize, slotSize);
				DrawCustomItemSlot(ref eg.EquipmentGroupSlots[i], rect, ItemSlot.Context.EquipAccessory, ItemSlot.Context.InventoryItem);
			}

			return true;
		}

		private static void DrawCustomItemSlot(ref Item item, Rectangle rect, int drawContext, int handleContext)
		{
			if (item == null)
			{
				item = new Item();
				item.SetDefaults(0);
			}

			float prevScale = Main.inventoryScale;
			Main.inventoryScale = prevScale * EquipmentGroupSlotScaleMultiplier;
			try
			{

				if (rect.Contains(Main.mouseX, Main.mouseY) && !PlayerInput.IgnoreMouseInterface)
				{
					Main.LocalPlayer.mouseInterface = true;
					Main.blockMouse = true;
					Main.instance.MouseText(Language.GetTextValue("Mods.EndfieldIndustry.Common.EquipmentGroupLabel"));

					if (IsValidEquipmentGroupItem(Main.mouseItem) || Main.mouseItem.IsAir)
						ItemSlot.Handle(ref item, handleContext);
				}

				ItemSlot.Draw(Main.spriteBatch, ref item, drawContext, rect.TopLeft());
			}
			finally
			{
				Main.inventoryScale = prevScale;
			}
		}

		private static bool IsValidEquipmentGroupItem(Item item)
		{
			if (item == null || item.IsAir)
				return true;
			return item.ModItem is IEquipmentGroupItem;
		}
	}
}
