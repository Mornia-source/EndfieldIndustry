using Microsoft.Xna.Framework;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;
using EndfieldIndustry.Projectiles;
using EndfieldIndustry.TileEntities;
using EndfieldIndustry.Tiles;

namespace EndfieldIndustry.Systems
{
	public class MachineIconProjectileSystem : ModSystem
	{
		private static int _updateCounter;

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.netMode == Terraria.ID.NetmodeID.Server)
				return;
			if (++_updateCounter % 6 != 0)
				return;

			int projType = ModContent.ProjectileType<MachineIconProjectile>();
			int planterTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>();
			int harvesterTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.SeedHarvesterTile>();
			int protocolTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.ProtocolStorageChestTile>();
			int hydroponicTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.HydroponicBoxTile>();
			int refineryTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.RefineryTile>();
			int shaperTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>();
			int bottlerTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>();
			int waterPumpTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.WaterPumpTile>();
			int af1MelterTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.AF1MelterTile>();
			HashSet<long> updatedByTE = new HashSet<long>();

			foreach (TileEntity te in TileEntity.ByPosition.Values)
			{
				if (te is HydroponicBoxTE hydro)
				{
					UpdateFromTE(projType, hydro.Position.X, hydro.Position.Y, 5, 3, hydro.Progress > 0 && hydro.Progress < HydroponicBoxTE.TicksPerCycle, EndfieldPowerSystem.IsMachinePoweredHorizontal(hydro.Position.X, hydro.Position.X + 4), MachineIconProjectile.MachineKindHydroponicBox);
					updatedByTE.Add(PackKey(hydro.Position.X, hydro.Position.Y));
				}
				else if (te is PlanterTE planter && TryGetValidTopLeft(planter.Position, planterTileType, 7, 6, out int px, out int py))
				{
					UpdateFromTE(projType, px, py, 7, 6, planter.Progress > 0 && planter.Progress < PlanterTE.TicksPerCycle, EndfieldPowerSystem.IsMachinePoweredHorizontal(px, px + 6), MachineIconProjectile.MachineKindPlanter);
					updatedByTE.Add(PackKey(px, py));
				}
				else if (te is SeedHarvesterTE harvester && TryGetValidTopLeft(harvester.Position, harvesterTileType, 7, 4, out int hx, out int hy))
				{
					UpdateFromTE(projType, hx, hy, 7, 4, harvester.Progress > 0 && harvester.Progress < SeedHarvesterTE.TicksPerCycle, EndfieldPowerSystem.IsMachinePoweredHorizontal(hx, hx + 6), MachineIconProjectile.MachineKindHarvester);
					updatedByTE.Add(PackKey(hx, hy));
				}
				else if (te is RefineryTE refinery && TryGetValidTopLeft(refinery.Position, refineryTileType, 5, 6, out int rx, out int ry))
				{
					UpdateFromTE(projType, rx, ry, 5, 6, refinery.Progress > 0 && refinery.Progress < RefineryTE.TicksPerCycle, EndfieldPowerSystem.IsMachinePoweredHorizontal(rx, rx + 4), MachineIconProjectile.MachineKindRefinery);
					updatedByTE.Add(PackKey(rx, ry));
				}
				else if (te is ShaperTE shaper && TryGetValidTopLeft(shaper.Position, shaperTileType, 5, 5, out int sx, out int sy))
				{
					UpdateFromTE(projType, sx, sy, 5, 5, shaper.Progress > 0 && shaper.Progress < ShaperTE.TicksPerCycle, EndfieldPowerSystem.IsMachinePoweredHorizontal(sx, sx + 4), MachineIconProjectile.MachineKindShaper);
					updatedByTE.Add(PackKey(sx, sy));
				}
				else if (te is BottlerTE bottler && TryGetValidTopLeft(bottler.Position, bottlerTileType, 9, 5, out int bx, out int by))
				{
					bool powered = EndfieldPowerSystem.IsMachinePoweredHorizontal(bx, bx + 8);
					bool waterOk = !bottler.HydroModeEnabled || PipeLayerSystem.IsBottlerConnected(bottler);
					bool working = powered && waterOk && bottler.Progress > 0 && bottler.Progress < BottlerTE.TicksPerCycle;
					int status = !powered ? MachineIconProjectile.StatusNoPower : (working ? MachineIconProjectile.StatusNone : MachineIconProjectile.StatusIdle);
					EnsureIconProjectile(projType, bx, by, MachineIconProjectile.MachineKindBottler, status);
					updatedByTE.Add(PackKey(bx, by));
				}
				else if (te is AF1MelterTE af1 && TryGetValidTopLeft(af1.Position, af1MelterTileType, AF1MelterTile.WidthTiles, AF1MelterTile.HeightTiles, out int ax, out int ay))
				{
					bool powered = EndfieldPowerSystem.IsMachinePoweredHorizontal(ax, ax + AF1MelterTile.WidthTiles - 1);
					EnsureIconProjectile(projType, ax, ay, MachineIconProjectile.MachineKindAF1Melter, powered ? MachineIconProjectile.StatusNone : MachineIconProjectile.StatusNoPower);
					updatedByTE.Add(PackKey(ax, ay));
				}
			}

			GetVisibleTileRange(out int minI, out int maxI, out int minJ, out int maxJ);
			for (int i = minI; i <= maxI; i++)
			{
				for (int j = minJ; j <= maxJ; j++)
				{
					Tile t = Framing.GetTileSafely(i, j);
					if (!t.HasTile || t.TileFrameX != 0 || t.TileFrameY != 0)
						continue;
				if (updatedByTE.Contains(PackKey(i, j)))
						continue;

					if (t.TileType == planterTileType) EnsureIdleOrNoPower(projType, i, j, 7, 6, MachineIconProjectile.MachineKindPlanter);
					else if (t.TileType == harvesterTileType) EnsureIdleOrNoPower(projType, i, j, 7, 4, MachineIconProjectile.MachineKindHarvester);
					else if (t.TileType == protocolTileType) EnsureIconProjectile(projType, i, j, MachineIconProjectile.MachineKindProtocolStorage, MachineIconProjectile.StatusNone);
					else if (t.TileType == hydroponicTileType) EnsureIdleOrNoPower(projType, i, j, 5, 3, MachineIconProjectile.MachineKindHydroponicBox);
					else if (t.TileType == refineryTileType) EnsureIdleOrNoPower(projType, i, j, 5, 6, MachineIconProjectile.MachineKindRefinery);
					else if (t.TileType == shaperTileType) EnsureIdleOrNoPower(projType, i, j, 5, 5, MachineIconProjectile.MachineKindShaper);
					else if (t.TileType == bottlerTileType) EnsureIdleOrNoPower(projType, i, j, 9, 5, MachineIconProjectile.MachineKindBottler);
					else if (t.TileType == waterPumpTileType) EnsureIconProjectile(projType, i, j, MachineIconProjectile.MachineKindWaterPump, MachineIconProjectile.StatusNone);
					else if (t.TileType == af1MelterTileType)
					{
						bool powered = EndfieldPowerSystem.IsMachinePoweredHorizontal(i, i + AF1MelterTile.WidthTiles - 1);
						EnsureIconProjectile(projType, i, j, MachineIconProjectile.MachineKindAF1Melter, powered ? MachineIconProjectile.StatusNone : MachineIconProjectile.StatusNoPower);
					}
				}
			}
		}

		private static void UpdateFromTE(int projType, int x, int y, int width, int height, bool working, bool powered, int kind)
		{
			int status = !powered ? MachineIconProjectile.StatusNoPower : (working ? MachineIconProjectile.StatusNone : MachineIconProjectile.StatusIdle);
			EnsureIconProjectile(projType, x, y, kind, status);
		}

		private static void EnsureIdleOrNoPower(int projType, int x, int y, int width, int height, int kind)
		{
			bool powered = EndfieldPowerSystem.IsMachinePoweredHorizontal(x, x + width - 1);
			int status = powered ? MachineIconProjectile.StatusIdle : MachineIconProjectile.StatusNoPower;
			EnsureIconProjectile(projType, x, y, kind, status);
		}

		private static long PackKey(int x, int y) => ((long)x & 0xFFFFFFFFL) | ((long)y << 32);

		private static bool TryGetValidTopLeft(Point16 anyPos, int type, int widthTiles, int heightTiles, out int topLeftX, out int topLeftY)
		{
			topLeftX = anyPos.X;
			topLeftY = anyPos.Y;
			if (!WorldGen.InWorld(topLeftX, topLeftY, 2)) return false;
			Tile t = Framing.GetTileSafely(topLeftX, topLeftY);
			if (!t.HasTile || t.TileType != type)
			{
				bool found = false;
				for (int dx = -widthTiles; dx <= widthTiles && !found; dx++)
					for (int dy = -heightTiles; dy <= heightTiles; dy++)
					{
						int sx = topLeftX + dx, sy = topLeftY + dy;
						if (!WorldGen.InWorld(sx, sy, 2)) continue;
						Tile st = Framing.GetTileSafely(sx, sy);
						if (st.HasTile && st.TileType == type) { topLeftX = sx; topLeftY = sy; t = st; found = true; break; }
					}
				if (!found) return false;
			}
			int guessX = topLeftX - (MachinePlacementHelper.GetLocalFrameX(t, widthTiles) / MachinePlacementHelper.FrameStep), guessY = topLeftY - (t.TileFrameY / MachinePlacementHelper.FrameStep);
			if (IsValidTopLeft(guessX, guessY, type, widthTiles, heightTiles)) { topLeftX = guessX; topLeftY = guessY; return true; }
			for (int dx = -widthTiles; dx <= 0; dx++)
				for (int dy = -heightTiles; dy <= 0; dy++)
				{
					int cx = topLeftX + dx, cy = topLeftY + dy;
					if (!WorldGen.InWorld(cx, cy, 2)) continue;
					if (IsValidTopLeft(cx, cy, type, widthTiles, heightTiles)) { topLeftX = cx; topLeftY = cy; return true; }
				}
			return false;
		}

		private static bool IsValidTopLeft(int tlX, int tlY, int type, int wT, int hT)
		{
			Tile tl = Framing.GetTileSafely(tlX, tlY);
			if (!tl.HasTile || tl.TileType != type || tl.TileFrameX % MachinePlacementHelper.GetStyleSpan(wT) != 0 || tl.TileFrameY != 0) return false;
			Tile tr = Framing.GetTileSafely(tlX + wT - 1, tlY), bl = Framing.GetTileSafely(tlX, tlY + hT - 1), br = Framing.GetTileSafely(tlX + wT - 1, tlY + hT - 1);
			if (!tr.HasTile || tr.TileType != type || !bl.HasTile || bl.TileType != type || !br.HasTile || br.TileType != type) return false;
			int ex = (wT - 1) * MachinePlacementHelper.FrameStep, ey = (hT - 1) * MachinePlacementHelper.FrameStep;
			return tr.TileFrameX % MachinePlacementHelper.GetStyleSpan(wT) == ex && tr.TileFrameY == 0 && bl.TileFrameX % MachinePlacementHelper.GetStyleSpan(wT) == 0 && bl.TileFrameY == ey && br.TileFrameX % MachinePlacementHelper.GetStyleSpan(wT) == ex && br.TileFrameY == ey;
		}

		private static void EnsureIconProjectile(int projType, int tlX, int tlY, int kind, int status)
		{
			int found = -1;
			for (int k = 0; k < Main.maxProjectiles; k++)
			{
				Projectile p = Main.projectile[k];
				if (!p.active || p.type != projType) continue;
				if ((int)p.ai[0] == tlX && (int)p.ai[1] == tlY) { found = k; break; }
			}
			int w = kind switch { MachineIconProjectile.MachineKindHydroponicBox => 5, MachineIconProjectile.MachineKindRefinery => 5, MachineIconProjectile.MachineKindShaper => 5, MachineIconProjectile.MachineKindBottler => 9, MachineIconProjectile.MachineKindWaterPump => 6, MachineIconProjectile.MachineKindAF1Melter => AF1MelterTile.WidthTiles, _ => 7 };
			int h = kind switch { MachineIconProjectile.MachineKindHarvester => 4, MachineIconProjectile.MachineKindHydroponicBox => 3, MachineIconProjectile.MachineKindProtocolStorage => 7, MachineIconProjectile.MachineKindRefinery => 6, MachineIconProjectile.MachineKindShaper => 5, MachineIconProjectile.MachineKindBottler => 5, MachineIconProjectile.MachineKindWaterPump => 7, MachineIconProjectile.MachineKindAF1Melter => AF1MelterTile.HeightTiles, _ => 6 };
			if (found >= 0)
			{
				Projectile p = Main.projectile[found];
				p.localAI[0] = kind; p.localAI[1] = status; p.timeLeft = 10; p.Center = new Vector2((tlX + w * 0.5f) * 16f, (tlY + h * 0.5f) * 16f); p.netUpdate = false; return;
			}
			int idx = Projectile.NewProjectile(new EntitySource_Misc("MachineIconProjectile"), Vector2.Zero, Vector2.Zero, projType, 0, 0f, Main.myPlayer);
			if (idx >= 0 && idx < Main.maxProjectiles)
			{
				Projectile p = Main.projectile[idx];
				p.ai[0] = tlX; p.ai[1] = tlY; p.localAI[0] = kind; p.localAI[1] = status; p.timeLeft = 10; p.Center = new Vector2((tlX + w * 0.5f) * 16f, (tlY + h * 0.5f) * 16f); p.netUpdate = false;
			}
		}

		private static void GetVisibleTileRange(out int minI, out int maxI, out int minJ, out int maxJ)
		{
			int pad = 4;
			minI = (int)(Main.screenPosition.X / 16f) - pad;
			minJ = (int)(Main.screenPosition.Y / 16f) - pad;
			maxI = (int)((Main.screenPosition.X + Main.screenWidth) / 16f) + pad;
			maxJ = (int)((Main.screenPosition.Y + Main.screenHeight) / 16f) + pad;
			if (minI < 0) minI = 0; if (minJ < 0) minJ = 0;
			if (maxI >= Main.maxTilesX) maxI = Main.maxTilesX - 1;
			if (maxJ >= Main.maxTilesY) maxJ = Main.maxTilesY - 1;
		}
	}
}
