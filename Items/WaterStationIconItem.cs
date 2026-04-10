using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items
{
	public class WaterStationIconItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/3DS水制作站图标";

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = 1;
			Item.rare = ItemRarityID.White;
			Item.value = 0;
		}
	}
}
