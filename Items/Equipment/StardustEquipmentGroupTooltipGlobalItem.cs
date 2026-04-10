using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using EndfieldIndustry.Players;

namespace EndfieldIndustry.Items.Equipment
{
	public class StardustEquipmentGroupTooltipGlobalItem : GlobalItem
	{
		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			if (item == null || item.IsAir)
				return;

			if (!IsStardustEquipmentGroupType(item.type))
				return;

			Player player = Main.LocalPlayer;
			if (player == null || !player.active)
				return;

			EquipmentGroupPlayer eg = player.GetModPlayer<EquipmentGroupPlayer>();
			int stardustCount = 0;
			if (eg?.EquipmentGroupSlots != null)
			{
				for (int i = 0; i < eg.EquipmentGroupSlots.Length; i++)
				{
					Item slotItem = eg.EquipmentGroupSlots[i];
					if (slotItem == null || slotItem.IsAir)
						continue;
					if (IsStardustEquipmentGroupType(slotItem.type))
						stardustCount++;
				}
			}

			var onePiece = new TooltipLine(Mod, "EquipmentGroupStardust1Piece", Language.GetTextValue("Mods.EndfieldIndustry.Common.EquipmentGroupSets.Stardust.1Piece"));
			if (stardustCount >= 1)
				onePiece.OverrideColor = Color.Yellow;
			tooltips.Add(onePiece);

			var threePiece = new TooltipLine(Mod, "EquipmentGroupStardust3Piece", Language.GetTextValue("Mods.EndfieldIndustry.Common.EquipmentGroupSets.Stardust.3Piece"));
			if (stardustCount >= 3)
				threePiece.OverrideColor = Color.Yellow;
			tooltips.Add(threePiece);
		}

		private static bool IsStardustEquipmentGroupType(int type)
		{
			return type == ModContent.ItemType<StardustWaistguard>()
				|| type == ModContent.ItemType<StardustLightArmor>()
				|| type == ModContent.ItemType<StardustGauntlet>();
		}
	}
}
