using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items
{
	public class ArtificialLensItem : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/人造晶状体";

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = 999;
			Item.material = true;
			Item.value = Item.buyPrice(silver: 20);
			Item.rare = ItemRarityID.Blue;
		}
	}
}
