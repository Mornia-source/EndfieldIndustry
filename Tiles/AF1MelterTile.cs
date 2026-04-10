using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using EndfieldIndustry.Systems;
using EndfieldIndustry.TileEntities;

namespace EndfieldIndustry.Tiles
{
	public class AF1MelterTile : ModTile
	{
		public const int WidthTiles = 3;
		public const int HeightTiles = 6;

		/// <summary>与 TileObjectData.DrawYOffset 一致；本体与炮筒、TE 炮口共用。优先让 gap 切片底边贴齐占地最底行格底，若为 0 仍悬空再略增大。</summary>
		public const int MachineDrawYOffset = 0;

		/// <summary>3×6 gap 本体图集（16×16 格 + 1px 缝，整图应为 50×101px）。当前使用 <c>AF1融甲者_P_gap1.png</c>，地图与放置预览同路径。</summary>
		public const string BodyGapTexturePath = "EndfieldIndustry/Content/Images/Item/AF1融甲者_P_gap1";

		/// <summary>仅叠加在放置预览的垂直偏移上（正数向下）；与 <see cref="MachineDrawYOffset"/> 独立。预览与地图用不同 PNG 时再配合 <see cref="GapTileDrawHelper.DrawPreview"/> 的 textureOverride。</summary>
		public const int PlacementPreviewExtraDrawYOffset = 0;

		/// <summary>炮筒贴图 1:1 绘制；缩放曾导致只有炮管被放大、与机体脱节。</summary>
		public const float TurretVisualScale = 1f;

		/// <summary>
		/// 旋转中心为贴图中心；贴图默认炮管朝右为 +X 时，中心到炮口尖端的像素距离。粒子/弹体从该尖端发出，与 <see cref="DrawTurrets"/> 中 origin=中心 一致。
		/// </summary>
		public const float MelterTurretMuzzleForwardFromCenterPx = 22f;

		public override string Texture => BodyGapTexturePath;

		/// <summary>炮筒旋转中心（贴图中心）的世界坐标，格坐标 lx/ly 与 <see cref="MachineDrawYOffset"/> 同步。</summary>
		public static Vector2 GetTurretPivotTopWorld(int tileTopLeftX, int tileTopLeftY, bool facingLeft, float drawYOffset)
		{
			float lx = 1.38f;
			float ly = 0.38f;
			if (facingLeft)
				lx = WidthTiles - lx;
			return new Vector2((tileTopLeftX + lx) * 16f, (tileTopLeftY + ly) * 16f + drawYOffset);
		}

		public static Vector2 GetTurretPivotBottomWorld(int tileTopLeftX, int tileTopLeftY, bool facingLeft, float drawYOffset)
		{
			float lx = 1.38f;
			float ly = 3.52f;
			if (facingLeft)
				lx = WidthTiles - lx;
			return new Vector2((tileTopLeftX + lx) * 16f, (tileTopLeftY + ly) * 16f + drawYOffset);
		}

		public static Vector2 GetMuzzleTipWorld(Vector2 pivotWorld, float gunAngleRad)
			=> pivotWorld + Vector2.UnitX.RotatedBy(gunAngleRad) * MelterTurretMuzzleForwardFromCenterPx;

		private static Asset<Texture2D> _turretTex;

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = true;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.Width = WidthTiles;
			TileObjectData.newTile.Height = HeightTiles;
			TileObjectData.newTile.Origin = new Point16(1, HeightTiles - 1);
			TileObjectData.newTile.DrawYOffset = MachineDrawYOffset;
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinatePadding = 1;
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16, 16, 16, 16 };
			TileObjectData.newTile.StyleHorizontal = true;
			TileObjectData.newTile.Direction = TileObjectDirection.PlaceRight;
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<AF1MelterTE>().Generic_HookPostPlaceMyPlayer;

			TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
			TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceLeft;
			TileObjectData.addAlternate(1);

			TileObjectData.addTile(Type);

			RegisterItemDrop(ModContent.ItemType<Items.AF1MelterItem>());
			AddMapEntry(new Color(255, 120, 60), CreateMapEntryName());
			DustType = DustID.Torch;
			HitSound = SoundID.Mech;
		}

		public override void NearbyEffects(int i, int j, bool closer)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			Tile tile = Framing.GetTileSafely(i, j);
			MachinePlacementHelper.GetTopLeftFromTileFrame(i, j, tile, WidthTiles, out int topLeftX, out int topLeftY, out _);
			if (i != topLeftX || j != topLeftY)
				return;
			Point16 pos = new Point16(topLeftX, topLeftY);
			if (!TileEntity.ByPosition.ContainsKey(pos))
				ModContent.GetInstance<AF1MelterTE>().Place(pos.X, pos.Y);
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			Point16 pos = new Point16(i, j);
			if (TileEntity.ByPosition.TryGetValue(pos, out var te) && te is AF1MelterTE m)
				m.Kill(pos.X, pos.Y);
		}

		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
		{
			Tile tile = Framing.GetTileSafely(i, j);
			int step = MachinePlacementHelper.FrameStep;
			int localX = MachinePlacementHelper.GetLocalFrameX(tile, WidthTiles) / step;
			int localY = tile.TileFrameY / step;

			// 先画炮筒再画本体切片，炮口叠在本体贴图之下（后续子格的本体会盖住炮筒重叠区域）
			if (localX == 0 && localY == 0)
			{
				_turretTex ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/AF1融甲者炮筒");
				MachinePlacementHelper.GetTopLeftFromTileFrame(i, j, tile, WidthTiles, out int tlX, out int tlY, out bool facingLeft);
				DrawTurrets(spriteBatch, tlX, tlY, facingLeft);
			}

			return GapTileDrawHelper.Draw(Type, i, j, spriteBatch, WidthTiles, HeightTiles);
		}

		public override bool PreDrawPlacementPreview(int i, int j, SpriteBatch spriteBatch, ref Rectangle frame, ref Vector2 position, ref Color color, bool validPlacement, ref SpriteEffects spriteEffects)
			=> GapTileDrawHelper.DrawPreview(Type, i, j, spriteBatch, frame, color, spriteEffects, WidthTiles, HeightTiles, null, PlacementPreviewExtraDrawYOffset);

		private static void DrawTurrets(SpriteBatch sb, int tlX, int tlY, bool facingLeft)
		{
			if (_turretTex?.Value == null || Main.dedServ)
				return;

			Texture2D tex = _turretTex.Value;
			float drawYOffset = MachineDrawYOffset;
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			Vector2 screen = Main.screenPosition;

			float idle = AF1MelterTE.GetIdleAngle(facingLeft);
			float aimAngle = idle;
			bool spray = false;
			AF1MelterTE af1Te = null;

			if (TileEntity.ByPosition.TryGetValue(new Point16(tlX, tlY), out TileEntity te) && te is AF1MelterTE af1)
			{
				af1Te = af1;
				aimAngle = af1.GunAimAngle;
				bool powered = EndfieldPowerSystem.IsMachinePoweredHorizontal(tlX, tlX + WidthTiles - 1);
				spray = powered && af1.CombatPhase == 2;
			}

			Vector2 pivotTop = GetTurretPivotTopWorld(tlX, tlY, facingLeft, drawYOffset);
			Vector2 pivotBot = GetTurretPivotBottomWorld(tlX, tlY, facingLeft, drawYOffset);
			Vector2 tipTop = GetMuzzleTipWorld(pivotTop, aimAngle);
			Vector2 tipBot = GetMuzzleTipWorld(pivotBot, aimAngle);

			if (spray && af1Te != null)
			{
				float reach = GetFlameReachDistanceParallel(tipTop, tipBot, af1Te);
				SpawnMelterFlameCone(tipTop, aimAngle, reach);
				SpawnMelterFlameCone(tipBot, aimAngle, reach);
			}

			Vector2 origin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
			Color litTop = Lighting.GetColor((int)(pivotTop.X / 16f), (int)(pivotTop.Y / 16f));
			Color litBot = Lighting.GetColor((int)(pivotBot.X / 16f), (int)(pivotBot.Y / 16f));

			sb.Draw(tex, pivotTop - screen + zero, null, litTop, aimAngle, origin, TurretVisualScale, SpriteEffects.None, 0f);
			sb.Draw(tex, pivotBot - screen + zero, null, litBot, aimAngle, origin, TurretVisualScale, SpriteEffects.None, 0f);
		}

		/// <summary>双炮平行瞄准：取两炮口到目标较远一端作为共用焰流长度。</summary>
		private static float GetFlameReachDistanceParallel(Vector2 tipTop, Vector2 tipBot, AF1MelterTE af1)
		{
			if (af1 == null)
				return AF1MelterTE.TargetDetectionRadiusPixels * 0.5f;
			int idx = af1.TargetNpcIndex;
			if (idx < 0 || idx >= Main.maxNPCs)
				return AF1MelterTE.TargetDetectionRadiusPixels * 0.85f;
			NPC n = Main.npc[idx];
			if (n == null || !n.active)
				return AF1MelterTE.TargetDetectionRadiusPixels * 0.85f;
			Vector2 c = n.Center;
			float d = Math.Max(Vector2.Distance(tipTop, c), Vector2.Distance(tipBot, c));
			return MathHelper.Clamp(d, 120f, AF1MelterTE.TargetDetectionRadiusPixels);
		}

		private static Color RandomMelterFireColor()
		{
			float t = Main.rand.NextFloat();
			return Main.rand.Next(3) switch
			{
				0 => Color.Lerp(new Color(220, 45, 0), new Color(255, 145, 45), t),
				1 => Color.Lerp(Color.OrangeRed, Color.Yellow, t),
				_ => Color.Lerp(new Color(255, 95, 0), new Color(255, 215, 110), t)
			};
		}

		/// <summary>融甲者焰流：仅 Torch + 红橙黄配色，无诅咒绿；沿整条 reach 加密粒子，无重力。</summary>
		private static void SpawnMelterFlameCone(Vector2 muzzle, float mainAngle, float reachDistance)
		{
			Vector2 dir = Vector2.UnitX.RotatedBy(mainAngle);
			Vector2 perp = new Vector2(-dir.Y, dir.X);
			float clamped = MathHelper.Clamp(reachDistance, 120f, AF1MelterTE.TargetDetectionRadiusPixels);
			float speedMul = MathHelper.Clamp(clamped / 340f, 0.52f, 3.65f) * 1.08f;

			int streamSteps = Math.Clamp((int)(clamped / 16f) + 16, 28, 72);
			for (int s = 0; s < streamSteps; s++)
			{
				float t = streamSteps <= 1 ? 0f : s / (float)(streamSteps - 1);
				Vector2 along = muzzle + dir * (clamped * t);
				for (int k = 0; k < 2; k++)
				{
					Vector2 pos = along + perp * Main.rand.NextFloat(-5f, 5f) + Main.rand.NextVector2Circular(4f, 4f);
					float spread = Main.rand.NextFloat(-0.38f, 0.38f);
					Vector2 vel = Vector2.UnitX.RotatedBy(mainAngle + spread) * Main.rand.NextFloat(9f, 19f) * speedMul;
					Color fc = RandomMelterFireColor();
					int d = Dust.NewDust(pos, 8, 8, DustID.Torch, vel.X, vel.Y, Main.rand.Next(40, 110), fc, Main.rand.NextFloat(0.95f, 1.55f));
					Main.dust[d].noGravity = true;
				}
			}

			const int AlongFillCount = 56;
			for (int i = 0; i < AlongFillCount; i++)
			{
				float len = Main.rand.NextFloat(0f, clamped * 0.99f);
				Vector2 pos = muzzle + dir * len + perp * Main.rand.NextFloat(-7f, 7f) + Main.rand.NextVector2Circular(2.5f, 2.5f);
				float spread = Main.rand.NextFloat(-0.65f, 0.65f);
				float speed = Main.rand.NextFloat(11f, 24f) * speedMul;
				Vector2 vel = Vector2.UnitX.RotatedBy(mainAngle + spread) * speed;
				Color fc = RandomMelterFireColor();
				int d = Dust.NewDust(pos, 6, 6, DustID.Torch, vel.X, vel.Y, Main.rand.Next(45, 115), fc, Main.rand.NextFloat(1f, 1.7f));
				Main.dust[d].noGravity = true;
				Main.dust[d].fadeIn = 0.32f + Main.rand.NextFloat(0f, 0.22f);
			}

			for (int i = 0; i < 34; i++)
			{
				float len = Main.rand.NextFloat(0f, clamped * 0.98f);
				Vector2 pos = muzzle + dir * len + perp * Main.rand.NextFloat(-6f, 6f) + Main.rand.NextVector2Circular(5f, 5f);
				float spread = Main.rand.NextFloat(-0.45f, 0.45f);
				Vector2 vel = Vector2.UnitX.RotatedBy(mainAngle + spread) * Main.rand.NextFloat(15f, 30f) * speedMul;
				Color fc = Color.Lerp(RandomMelterFireColor(), Color.Yellow, Main.rand.NextFloat(0f, 0.35f));
				int d = Dust.NewDust(pos, 10, 10, DustID.Torch, vel.X, vel.Y, 80, fc, Main.rand.NextFloat(1.1f, 1.85f));
				Main.dust[d].noGravity = true;
			}

			for (int i = 0; i < 22; i++)
			{
				float len = Main.rand.NextFloat(0f, clamped * 0.97f);
				Vector2 pos = muzzle + dir * len + Main.rand.NextVector2Circular(3f, 3f);
				float spread = Main.rand.NextFloat(-0.22f, 0.22f);
				Vector2 vel = Vector2.UnitX.RotatedBy(mainAngle + spread) * Main.rand.NextFloat(19f, 36f) * speedMul;
				Color fc = Color.Lerp(Color.White, Color.Lerp(Color.OrangeRed, Color.Yellow, Main.rand.NextFloat(0.25f, 1f)), Main.rand.NextFloat(0.2f, 0.65f));
				int d = Dust.NewDust(pos, 10, 10, DustID.Torch, vel.X, vel.Y, Main.rand.Next(50, 95), fc, Main.rand.NextFloat(0.85f, 1.35f));
				Main.dust[d].noGravity = true;
			}
		}
	}
}
