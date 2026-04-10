using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EndfieldIndustry.Players;

namespace EndfieldIndustry.Projectiles
{
	public class StardustGuardianBoostGlobalProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => false;

		public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (projectile.type != ProjectileID.StardustGuardian)
				return;
			if (projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
				return;

			Player p = Main.player[projectile.owner];
			if (p == null || !p.active)
				return;

			EquipmentGroupPlayer eg = p.GetModPlayer<EquipmentGroupPlayer>();
			if (eg != null && eg.StardustGuardianDamageBoost)
				modifiers.FinalDamage *= 1.5f;
		}
	}
}
