using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items.Equipment
{
	public class SolidifiedStardustShard : ModItem
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/Equipment/固化星尘碎片";

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 24;
			Item.maxStack = 9999;
			Item.value = Item.buyPrice(silver: 1);
			Item.rare = ContentSamples.ItemsByType[ItemID.FragmentStardust].rare;
		}
	}
}
