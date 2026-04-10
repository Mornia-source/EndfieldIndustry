using EndfieldIndustry.Items;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Systems
{
	public class MechanicShopGlobalNPC : GlobalNPC
	{
		public override void ModifyShop(NPCShop shop)
		{
			if (shop.NpcType != NPCID.Mechanic)
				return;

			shop.Add(new Item(ModContent.ItemType<ConveyorItem>())
			{
				shopCustomPrice = Item.buyPrice(silver: 6)
			});
			shop.Add(new Item(ModContent.ItemType<ConveyorTeeItem>())
			{
				shopCustomPrice = Item.buyPrice(silver: 12)
			});
			shop.Add(new Item(ModContent.ItemType<ConveyorCrossItem>())
			{
				shopCustomPrice = Item.buyPrice(silver: 12)
			});
		}
	}
}
