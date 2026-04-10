using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items.Equipment
{
	public class StardustWaistguard : EquipmentGroupItemBase
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/Equipment/星尘护腰";

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 28;
			Item.accessory = true;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.buyPrice(silver: 50);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<SolidifiedStardustShard>(), 2)
				.AddTile(TileID.LunarCraftingStation)
				.Register();
		}
	}
}
