using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using EndfieldIndustry.Projectiles;

namespace EndfieldIndustry.Systems
{
	public class ConveyorLayerDrawProjectileSystem : ModSystem
	{
		private static int _projIndex = -1;

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.netMode == Terraria.ID.NetmodeID.Server)
				return;
			if (Main.gameMenu)
				return;

			int projType = ModContent.ProjectileType<ConveyorLayerDrawProjectile>();

			if (_projIndex >= 0 && _projIndex < Main.maxProjectiles)
			{
				Projectile p = Main.projectile[_projIndex];
				if (p.active && p.type == projType)
				{
					p.timeLeft = 60;
					p.Center = Main.screenPosition + new Vector2(Main.screenWidth * 0.5f, Main.screenHeight * 0.5f);
					return;
				}
			}

			for (int k = 0; k < Main.maxProjectiles; k++)
			{
				Projectile p = Main.projectile[k];
				if (!p.active || p.type != projType)
					continue;
				_projIndex = k;
				p.timeLeft = 60;
				p.Center = Main.screenPosition + new Vector2(Main.screenWidth * 0.5f, Main.screenHeight * 0.5f);
				return;
			}

			Vector2 spawnPos = Main.screenPosition + new Vector2(Main.screenWidth * 0.5f, Main.screenHeight * 0.5f);
			int idx = Projectile.NewProjectile(new EntitySource_Misc("ConveyorLayerDrawProjectile"), spawnPos, Vector2.Zero, projType, 0, 0f, Main.myPlayer);
			if (idx >= 0 && idx < Main.maxProjectiles)
			{
				_projIndex = idx;
				Projectile p = Main.projectile[idx];
				p.timeLeft = 60;
				p.netImportant = true;
				p.hide = false;
				p.Center = spawnPos;
			}
		}
	}
}
