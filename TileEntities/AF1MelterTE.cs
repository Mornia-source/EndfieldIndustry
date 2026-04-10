using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Projectiles;
using EndfieldIndustry.Systems;
using EndfieldIndustry.Tiles;

namespace EndfieldIndustry.TileEntities
{
	public class AF1MelterTE : ModTileEntity
	{
		public const int WidthTiles = AF1MelterTile.WidthTiles;
		public const int HeightTiles = AF1MelterTile.HeightTiles;
		public const float TargetDetectionRadiusPixels = 880f;

		/// <summary>伤害结算间隔，12 tick = 0.2 秒 @60TPS。</summary>
		public const int DamageIntervalTicks = 12;
		/// <summary>每发火焰碰撞体基础伤害（Default 伤害类型，不吃玩家伤害加成）；双炮每波共 <see cref="ShardsPerVolleyPerMuzzle"/>×2 发。相对历史 24 已提至四倍。</summary>
		public const int FlameShardDamage = 96;
		public const int ShardsPerVolleyPerMuzzle = 5;
		public const int BurnBuffTime = 120;

		public const int WarmupMinTicks = 48;
		public const int PostCooldownWarmupTicks = 12;
		public const float MaxRotateSpeed = 0.11f;
		/// <summary>喷射中转向新目标时更慢，避免换锁时炮口“瞬跳”。</summary>
		public const float MaxRotateSpeedWhileFiring = 0.035f;
		public const float AimAlignThreshold = 0.09f;

		public const int FireDurationTicks = 300;
		public const int CooldownTicks = 180;

		/// <summary>进入喷射后先只出粒子、不扣血，避免“先死再冒火”的观感（约 0.6 秒 @60TPS）。</summary>
		public const int FireDamageDelayTicks = 36;

		/// <summary>0=Idle 1=Warming 2=Firing 3=Cooldown</summary>
		public byte CombatPhase;
		public int PhaseTimer;
		public int WarmupRequiredTicks = WarmupMinTicks;
		public int TargetNpcIndex = -1;
		/// <summary>上炮记录角；双炮平行共角，每 tick 与 <see cref="GunAngleBottom"/> 写回相同值。</summary>
		public float GunAngleTop;
		public float GunAngleBottom;

		/// <summary>双炮共用瞄准方向（平行），与绘制、粒子、弹体一致。</summary>
		public float GunAimAngle => GunAngleTop;

		private int _damageTickAccumulator;
		private int _ticksSinceFireStart;

		public static float GetIdleAngle(bool facingLeft) => facingLeft ? MathHelper.Pi : 0f;

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile tile = Framing.GetTileSafely(x, y);
			return tile.HasTile && tile.TileType == ModContent.TileType<AF1MelterTile>();
		}

		public override void OnNetPlace()
		{
			WarmupRequiredTicks = WarmupMinTicks;
		}

		public override void Update()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			int tileType = ModContent.TileType<AF1MelterTile>();
			bool facingLeft = MachinePlacementHelper.IsFacingLeft(tileType, Position.X, Position.Y, WidthTiles);
			float idle = GetIdleAngle(facingLeft);
			float drawYOffset = AF1MelterTile.MachineDrawYOffset;

			if (!EndfieldPowerSystem.IsMachinePoweredHorizontal(Position.X, Position.X + WidthTiles - 1))
			{
				ResetIdle(idle);
				SyncIfServer();
				return;
			}

			Vector2 hub = new Vector2((Position.X + WidthTiles * 0.5f) * 16f, (Position.Y + HeightTiles * 0.5f) * 16f);
			Vector2 pTop = AF1MelterTile.GetTurretPivotTopWorld(Position.X, Position.Y, facingLeft, drawYOffset);
			Vector2 pBot = AF1MelterTile.GetTurretPivotBottomWorld(Position.X, Position.Y, facingLeft, drawYOffset);

			NPC primary = FindHighestHpTarget(hub);
			if (primary == null || !primary.active)
			{
				TargetNpcIndex = -1;
				if (CombatPhase != 0)
				{
					CombatPhase = 0;
					PhaseTimer = 0;
					WarmupRequiredTicks = WarmupMinTicks;
				}
				float gIdle = TurnTowards(GunAngleTop, idle, MaxRotateSpeed);
				GunAngleTop = gIdle;
				GunAngleBottom = gIdle;
				SyncIfServer();
				return;
			}

			TargetNpcIndex = primary.whoAmI;
			// 自机体中心指向目标：双炮平行，不各自指向目标中心（避免交叉汇聚）
			float want = (primary.Center - hub).ToRotation();
			float rotCap = CombatPhase == 2 ? MaxRotateSpeedWhileFiring : MaxRotateSpeed;

			switch (CombatPhase)
			{
				case 0:
					CombatPhase = 1;
					PhaseTimer = 0;
					WarmupRequiredTicks = WarmupMinTicks;
					goto case 1;

				case 1:
					PhaseTimer++;
					SteerGunsTowards(want, MaxRotateSpeed);
					if (PhaseTimer >= WarmupRequiredTicks && GunAligned(GunAngleTop, want))
						EnterFiring();
					break;

				case 2:
					SteerGunsTowards(want, rotCap);
					_ticksSinceFireStart++;
					if (PhaseTimer > 0)
						TrySpawnFlameShards(pTop, pBot, hub, primary, GunAngleTop);
					PhaseTimer--;
					if (PhaseTimer <= 0)
					{
						CombatPhase = 3;
						PhaseTimer = CooldownTicks;
						_damageTickAccumulator = 0;
						_ticksSinceFireStart = 0;
					}
					break;

				case 3:
					SteerGunsTowards(want, MaxRotateSpeed);
					PhaseTimer--;
					if (PhaseTimer > 0)
						break;

					if (GunAligned(GunAngleTop, want))
						EnterFiring();
					else
					{
						CombatPhase = 1;
						PhaseTimer = 0;
						WarmupRequiredTicks = PostCooldownWarmupTicks;
					}
					break;
			}

			SyncIfServer();
		}

		private void ResetIdle(float idle)
		{
			CombatPhase = 0;
			PhaseTimer = 0;
			TargetNpcIndex = -1;
			WarmupRequiredTicks = WarmupMinTicks;
			GunAngleTop = idle;
			GunAngleBottom = idle;
			_damageTickAccumulator = 0;
			_ticksSinceFireStart = 0;
		}

		private void EnterFiring()
		{
			CombatPhase = 2;
			PhaseTimer = FireDurationTicks;
			_damageTickAccumulator = 0;
			_ticksSinceFireStart = 0;
		}

		/// <summary>
		/// 伤害仅由 <see cref="AF1FlameShardProjectile"/> 与 NPC 碰撞结算；不检测炮口与目标间实心格（与粒子同为视线外可飞）。
		/// </summary>
		private void TrySpawnFlameShards(Vector2 pivotTop, Vector2 pivotBot, Vector2 hub, NPC primary, float aimAngle)
		{
			if (primary == null || !primary.active || !IsHostileIndustrialTarget(primary))
				return;
			float r2 = TargetDetectionRadiusPixels * TargetDetectionRadiusPixels;
			if (Vector2.DistanceSquared(primary.Center, hub) > r2)
				return;

			if (_ticksSinceFireStart <= FireDamageDelayTicks)
				return;

			_damageTickAccumulator++;
			if (_damageTickAccumulator < DamageIntervalTicks)
				return;
			_damageTickAccumulator = 0;

			Vector2 tipTop = AF1MelterTile.GetMuzzleTipWorld(pivotTop, aimAngle);
			Vector2 tipBot = AF1MelterTile.GetMuzzleTipWorld(pivotBot, aimAngle);
			Vector2 c = primary.Center;
			float reach = System.Math.Max(Vector2.Distance(tipTop, c), Vector2.Distance(tipBot, c));
			reach = MathHelper.Clamp(reach, 120f, TargetDetectionRadiusPixels);

			int projType = ModContent.ProjectileType<AF1FlameShardProjectile>();
			var src = new EntitySource_Misc("AF1MelterFlame");
			SpawnFlameShardsForMuzzle(src, projType, tipTop, aimAngle, reach);
			SpawnFlameShardsForMuzzle(src, projType, tipBot, aimAngle, reach);
		}

		private void SteerGunsTowards(float want, float maxStep)
		{
			float g = TurnTowards(GunAngleTop, want, maxStep);
			GunAngleTop = g;
			GunAngleBottom = g;
		}

		/// <summary>与 <see cref="AF1MelterTile"/> 中焰流粒子的速度/散布及沿射程分布一致。</summary>
		private void SpawnFlameShardsForMuzzle(IEntitySource src, int projType, Vector2 muzzle, float mainAngle, float reachDistance)
		{
			Vector2 dir = Vector2.UnitX.RotatedBy(mainAngle);
			float clamped = MathHelper.Clamp(reachDistance, 120f, TargetDetectionRadiusPixels);
			float speedMul = MathHelper.Clamp(clamped / 340f, 0.52f, 3.65f) * 1.08f;

			for (int i = 0; i < ShardsPerVolleyPerMuzzle; i++)
			{
				float spread = Main.rand.NextFloat(-0.65f, 0.65f);
				float speed = Main.rand.NextFloat(11f, 24f) * speedMul;
				Vector2 vel = Vector2.UnitX.RotatedBy(mainAngle + spread) * speed;
				Vector2 pos = muzzle + dir * Main.rand.NextFloat(0f, clamped * 0.98f) + Main.rand.NextVector2Circular(3f, 3f);

				int p = Projectile.NewProjectile(src, pos, vel, projType, FlameShardDamage, 0f, Main.myPlayer);
				Main.projectile[p].ai[0] = muzzle.X;
				Main.projectile[p].ai[1] = muzzle.Y;
			}
		}

		private static bool GunAligned(float gun, float want) => AngleClose(gun, want);

		private static bool AngleClose(float a, float b)
		{
			float d = MathHelper.WrapAngle(b - a);
			return System.Math.Abs(d) < AimAlignThreshold;
		}

		private static float TurnTowards(float current, float target, float maxStep)
		{
			float diff = MathHelper.WrapAngle(target - current);
			if (System.Math.Abs(diff) <= maxStep)
				return target;
			return current + System.Math.Sign(diff) * maxStep;
		}

		public static NPC FindHighestHpTarget(Vector2 hub)
		{
			float r2 = TargetDetectionRadiusPixels * TargetDetectionRadiusPixels;
			NPC best = null;
			for (int k = 0; k < Main.maxNPCs; k++)
			{
				NPC npc = Main.npc[k];
				if (!IsHostileIndustrialTarget(npc))
					continue;
				if (Vector2.DistanceSquared(npc.Center, hub) > r2)
					continue;
				if (best == null)
				{
					best = npc;
					continue;
				}
				if (npc.lifeMax > best.lifeMax)
					best = npc;
				else if (npc.lifeMax == best.lifeMax && npc.life > best.life)
					best = npc;
			}

			return best;
		}

		private static bool IsHostileIndustrialTarget(NPC npc)
		{
			if (npc == null || !npc.active || npc.friendly || npc.dontTakeDamage)
				return false;
			if (NPCID.Sets.CountsAsCritter[npc.type])
				return false;
			if (npc.type == NPCID.TargetDummy)
				return false;
			return true;
		}

		private void SyncIfServer()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, number: ID);
		}

		public override void SaveData(TagCompound tag)
		{
			tag[nameof(CombatPhase)] = CombatPhase;
			tag[nameof(PhaseTimer)] = PhaseTimer;
			tag[nameof(WarmupRequiredTicks)] = WarmupRequiredTicks;
			tag[nameof(TargetNpcIndex)] = TargetNpcIndex;
			tag[nameof(GunAngleTop)] = GunAngleTop;
			tag[nameof(GunAngleBottom)] = GunAngleBottom;
		}

		public override void LoadData(TagCompound tag)
		{
			CombatPhase = tag.GetByte(nameof(CombatPhase));
			PhaseTimer = tag.GetInt(nameof(PhaseTimer));
			WarmupRequiredTicks = tag.ContainsKey(nameof(WarmupRequiredTicks)) ? tag.GetInt(nameof(WarmupRequiredTicks)) : WarmupMinTicks;
			TargetNpcIndex = tag.GetInt(nameof(TargetNpcIndex));
			GunAngleTop = tag.GetFloat(nameof(GunAngleTop));
			GunAngleBottom = tag.GetFloat(nameof(GunAngleBottom));
			GunAngleBottom = GunAngleTop;
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(CombatPhase);
			writer.Write(PhaseTimer);
			writer.Write(WarmupRequiredTicks);
			writer.Write(TargetNpcIndex);
			writer.Write(GunAngleTop);
			writer.Write(GunAngleBottom);
		}

		public override void NetReceive(BinaryReader reader)
		{
			CombatPhase = reader.ReadByte();
			PhaseTimer = reader.ReadInt32();
			WarmupRequiredTicks = reader.ReadInt32();
			TargetNpcIndex = reader.ReadInt32();
			GunAngleTop = reader.ReadSingle();
			GunAngleBottom = reader.ReadSingle();
			GunAngleBottom = GunAngleTop;
		}
	}
}
