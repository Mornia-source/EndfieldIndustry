using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace EndfieldIndustry.Projectiles
{
	public class ConveyorLayerDrawProjectile : ModProjectile
	{
		private static Asset<Texture2D> _conveyorTex;
		private static Asset<Texture2D> _pipeTex;
		private static Asset<Texture2D> _arrowTex;

		public override string Texture => "EndfieldIndustry/Content/Images/Item/传送带";

		public override void SetDefaults()
		{
			Projectile.width = 1;
			Projectile.height = 1;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 60;
			Projectile.netImportant = false;
			Projectile.hide = false;
		}

		public override bool ShouldUpdatePosition() => false;

		public override bool PreDraw(ref Color lightColor)
		{
			if (Main.dedServ)
				return false;

			_conveyorTex ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/传送带");
			_pipeTex ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/水管");
			_arrowTex ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/Conveyor_Arrow_gap1");
			DrawLayer(_conveyorTex?.Value, _arrowTex?.Value, isPipe: false);
			DrawLayer(_pipeTex?.Value, null, isPipe: true);
			return false;
		}

		private static void DrawLayer(Texture2D tex, Texture2D arrowTex, bool isPipe)
		{
			if (tex == null)
				return;

			int minI = (int)(Main.screenPosition.X / 16f) - 4;
			int maxI = (int)((Main.screenPosition.X + Main.screenWidth) / 16f) + 4;
			int minJ = (int)(Main.screenPosition.Y / 16f) - 4;
			int maxJ = (int)((Main.screenPosition.Y + Main.screenHeight) / 16f) + 4;
			if (minI < 0) minI = 0;
			if (minJ < 0) minJ = 0;
			if (maxI >= Main.maxTilesX) maxI = Main.maxTilesX - 1;
			if (maxJ >= Main.maxTilesY) maxJ = Main.maxTilesY - 1;

			(int offX, int offY) = InferGapSheetOffsets(tex.Width, tex.Height, 4, 4);
			const int step = 17;
			bool hasFrames = tex.Width >= offX + 4 * step && tex.Height >= offY + 4 * step;
			SpriteBatch sb = Main.spriteBatch;

			Dictionary<long, float> phaseByTile = null;
			if (!isPipe)
				phaseByTile = BuildVisibleConveyorPhaseMap(minI, maxI, minJ, maxJ);

			for (int i = minI; i <= maxI; i++)
			{
				for (int j = minJ; j <= maxJ; j++)
				{
					bool has = isPipe ? Systems.PipeLayerSystem.Has(i, j) : Systems.ConveyorLayerSystem.Has(i, j);
					if (!has)
						continue;

					int mask = isPipe ? Systems.PipeLayerSystem.GetConnectionMask(i, j) : Systems.ConveyorLayerSystem.GetConnectionMask(i, j);
					if (mask < 0) mask = 0;
					if (mask > 15) mask = 15;

					Rectangle src = hasFrames
						? new Rectangle(offX + (mask % 4) * step, offY + (mask / 4) * step, 16, 16)
						: new Rectangle(0, 0, tex.Width, tex.Height);

					Vector2 pos = new Vector2(i * 16f, j * 16f) - Main.screenPosition;
					Color color = Lighting.GetColor(i, j);
					if (!Systems.EndfieldPowerSystem.IndustrialMode)
						color *= 0.5f;

					if (isPipe)
					{
						if (Systems.PipeLayerSystem.ShouldDrawWaterOverlay(i, j))
						{
							byte w = Systems.PipeLayerSystem.GetWaterLevel(i, j);
							float waterFrac = w / 255f;
							float baseAlpha = 0.20f + waterFrac * 0.45f;
							float t = (float)Main.GlobalTimeWrappedHourly;
							float ripple = (float)System.Math.Sin((i * 0.55f + j * 0.35f) + t * 2.2f) * 0.08f;
							float alpha = Utils.Clamp(baseAlpha + ripple, 0.12f, 0.70f);

							Texture2D px = TextureAssets.MagicPixel.Value;
							Color waterColor = new Color(35, 120, 235); // 类原版水色
							sb.Draw(px, new Rectangle((int)pos.X, (int)pos.Y, 16, 16), waterColor * alpha);
						}
					}

					sb.Draw(tex, pos, src, color);

					if (!isPipe && arrowTex != null && Systems.ConveyorLayerSystem.TryGetDir(i, j, out int dir))
					{
						int conn = Systems.ConveyorLayerSystem.GetConnectionMask(i, j);
						if (conn == 0)
							continue;
						if (phaseByTile != null && phaseByTile.TryGetValue(Pack(i, j), out float phasePx))
							DrawContinuousArrowClipped(sb, arrowTex, i, j, dir, phasePx);
					}
				}
			}
		}

		private static void DrawContinuousArrowClipped(SpriteBatch sb, Texture2D arrowTex, int i, int j, int dir, float phasePx)
		{
			Rectangle arrowSrc = new Rectangle(0, Utils.Clamp(dir, 0, 3) * 32, 32, 32);
			Vector2 unit = dir switch
			{
				0 => new Vector2(0f, -1f),
				1 => new Vector2(0f, 1f),
				2 => new Vector2(-1f, 0f),
				_ => new Vector2(1f, 0f),
			};

			Vector2 tileWorldTopLeft = new Vector2(i * 16f, j * 16f);
			Vector2 tileCenter = tileWorldTopLeft + new Vector2(8f, 8f);

			float t = (float)Main.GlobalTimeWrappedHourly;
			const float speedPx = 18f;
			double travel = t * speedPx + phasePx;
			double mod = travel - System.Math.Floor(travel / 16.0) * 16.0;
			float offsetPx = (float)mod - 8f;
			Vector2 center = tileCenter + unit * offsetPx;
			DrawArrowInstance(sb, arrowTex, arrowSrc, center - new Vector2(8f, 8f));
		}

		private static Dictionary<long, float> BuildVisibleConveyorPhaseMap(int minI, int maxI, int minJ, int maxJ)
		{
			Dictionary<long, float> phase = new Dictionary<long, float>();
			HashSet<long> visited = new HashSet<long>();
			Queue<(int x, int y)> q = new Queue<(int x, int y)>();

			for (int i = minI; i <= maxI; i++)
			{
				for (int j = minJ; j <= maxJ; j++)
				{
					if (!Systems.ConveyorLayerSystem.Has(i, j))
						continue;
					long root = Pack(i, j);
					if (visited.Contains(root))
						continue;

					visited.Add(root);
					phase[root] = 0f;
					q.Enqueue((i, j));

					while (q.Count > 0)
					{
						var cur = q.Dequeue();
						long ck = Pack(cur.x, cur.y);
						float cp = phase[ck];

						TryVisit(cur.x, cur.y, cur.x, cur.y - 1, cp - 16f);
						TryVisit(cur.x, cur.y, cur.x + 1, cur.y, cp + 16f);
						TryVisit(cur.x, cur.y, cur.x, cur.y + 1, cp + 16f);
						TryVisit(cur.x, cur.y, cur.x - 1, cur.y, cp - 16f);
					}
				}
			}

			return phase;

			void TryVisit(int cx, int cy, int nx, int ny, float nextPhase)
			{
				if (nx < minI || nx > maxI || ny < minJ || ny > maxJ)
					return;
				if (!Systems.ConveyorLayerSystem.Has(nx, ny))
					return;
				if (!Systems.ConveyorLayerSystem.AreConnected(cx, cy, nx, ny))
					return;
				long nk = Pack(nx, ny);
				if (visited.Add(nk))
				{
					phase[nk] = nextPhase;
					q.Enqueue((nx, ny));
				}
			}
		}

		private static long Pack(int x, int y) => ((long)x & 0xFFFFFFFFL) | ((long)y << 32);

		private static void DrawArrowInstance(SpriteBatch sb, Texture2D arrowTex, Rectangle arrowSrc, Vector2 arrowWorldTopLeft)
		{
			Vector2 drawPos = arrowWorldTopLeft - Main.screenPosition;
			sb.Draw(arrowTex, new Rectangle((int)drawPos.X, (int)drawPos.Y, 16, 16), arrowSrc, Color.White);
		}

		private static (int offX, int offY) InferGapSheetOffsets(int rawW, int rawH, int tilesX, int tilesY)
		{
			int contentW = tilesX * 16 + (tilesX - 1);
			int contentH = tilesY * 16 + (tilesY - 1);
			int extraX = rawW - contentW;
			int extraY = rawH - contentH;
			int offX = extraX >= 2 ? (1 + (extraX - 2) / 2) : (extraX > 0 ? extraX / 2 : 0);
			int offY = extraY >= 2 ? (extraY - 1) : (extraY > 0 ? extraY : 0);
			if (offX < 0) offX = 0;
			if (offY < 0) offY = 0;
			return (offX, offY);
		}
	}
}
