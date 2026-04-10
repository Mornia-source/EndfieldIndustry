using Microsoft.Xna.Framework;
using EndfieldIndustry.Systems;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EndfieldIndustry.Systems
{
	public class IndustrialModeConveyorPickupGlobalItem : GlobalItem
	{
		public override bool CanPickup(Item item, Player player)
		{
			if (EndfieldPowerSystem.IndustrialMode)
				return true;

			if (item == null || item.IsAir || !item.active)
				return true;

			Point p = item.Center.ToTileCoordinates();
			if (!WorldGen.InWorld(p.X, p.Y, 2))
				return true;
			if (ConveyorLayerSystem.Has(p.X, p.Y))
				return false;

			return true;
		}
	}
}
