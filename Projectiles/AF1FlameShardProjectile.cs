using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EndfieldIndustry.TileEntities;

namespace EndfieldIndustry.Projectiles
{
	/// <summary>
	/// 与喷射视觉对应的实体碰撞体；不穿砖但可穿过实心图格（tileCollide=false），仅在与 NPC 碰撞时由引擎结算伤害。
	/// </summary>
	public class AF1FlameShardProjectile : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_0";

		public override void SetDefaults()
		{
			Projectile.width = 18;
			Projectile.height = 18;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 90;
			// 固定炮台伤害：不吃玩家各职业伤害加成（Generic 会把 7 缩成 1～2）
			Projectile.DamageType = DamageClass.Default;
			Projectile.ArmorPenetration = 99999;
			Projectile.alpha = 255;
			Projectile.netImportant = true;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.DisableCrit();
			// 防御参与部分按 0 倍率结算，等价于破甲真伤（仍可能受个别 NPC 的 TargetDamageMultiplier 等影响）
			modifiers.DefenseEffectiveness *= 0f;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			float sx = Projectile.ai[0];
			float sy = Projectile.ai[1];
			if (sx != 0f || sy != 0f)
			{
				if (Vector2.DistanceSquared(Projectile.Center, new Vector2(sx, sy)) > AF1MelterTE.TargetDetectionRadiusPixels * AF1MelterTE.TargetDetectionRadiusPixels * 1.1f)
					Projectile.Kill();
			}
		}

		public override bool PreDraw(ref Color lightColor) => false;

		public override bool? CanHitNPC(NPC target)
		{
			if (target == null || !target.active || target.friendly || target.dontTakeDamage)
				return false;
			if (NPCID.Sets.CountsAsCritter[target.type])
				return false;
			if (target.type == NPCID.TargetDummy)
				return false;
			return true;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(BuffID.OnFire, AF1MelterTE.BurnBuffTime);
		}
	}
}
