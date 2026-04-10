using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.TileEntities;
using EndfieldIndustry.Tiles;

namespace EndfieldIndustry.Systems
{
	public class ConveyorLayerSystem : ModSystem
	{
		private static readonly Dictionary<long, byte> _dirByTile = new Dictionary<long, byte>();

		public static int Count => _dirByTile.Count;

		public static bool Has(int x, int y) => _dirByTile.ContainsKey(Pack(x, y));

		public static bool TryGetDir(int x, int y, out int dir)
		{
			if (_dirByTile.TryGetValue(Pack(x, y), out byte d))
			{
				dir = d;
				return true;
			}
			dir = 3;
			return false;
		}

		public static void SetDir(int x, int y, int dir)
		{
			if (dir < 0 || dir > 3) dir = 3;
			_dirByTile[Pack(x, y)] = (byte)dir;
		}

		public static bool PlaceAt(int x, int y, int dir)
		{
			long key = Pack(x, y);
			if (_dirByTile.ContainsKey(key)) return false;
			if (!CanPlaceAt(x, y)) return false;
			if (dir < 0 || dir > 3) dir = 3;
			_dirByTile[key] = (byte)dir;
			return true;
		}

		public static bool CanPlaceAt(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 2)) return false;
			if (Has(x, y)) return false;
			if (Has(x, y - 1) || Has(x + 1, y) || Has(x, y + 1) || Has(x - 1, y)) return true;
			if (ConveyorJunctionLayerSystem.Has(x, y - 1) || ConveyorJunctionLayerSystem.Has(x + 1, y) || ConveyorJunctionLayerSystem.Has(x, y + 1) || ConveyorJunctionLayerSystem.Has(x - 1, y)) return true;
			return IsMachinePortBeltTile(x, y);
		}

		private static bool IsMachinePortBeltTile(int x, int y)
		{
			if (IsProtocolStoragePortBeltTile(x, y))
				return true;

			foreach (TileEntity te in TileEntity.ByPosition.Values)
			{
				if (te is PlanterTE planter && IsPortBeltTile(planter.Position.X, planter.Position.Y, 7, 6, x, y)) return true;
				if (te is SeedHarvesterTE harvester && IsPortBeltTile(harvester.Position.X, harvester.Position.Y, 7, 4, x, y)) return true;
				if (te is RefineryTE refinery && IsPortBeltTile(refinery.Position.X, refinery.Position.Y, 5, 6, x, y)) return true;
				if (te is ShaperTE shaper && IsPortBeltTile(shaper.Position.X, shaper.Position.Y, 5, 5, x, y)) return true;
				if (te is BottlerTE bottler && IsPortBeltTile(bottler.Position.X, bottler.Position.Y, 9, 5, x, y)) return true;
			}
			return false;
		}

		private static bool IsProtocolStoragePortBeltTile(int x, int y)
		{
			int protocolType = ModContent.TileType<global::EndfieldIndustry.Tiles.ProtocolStorageChestTile>();
			const int widthTiles = 7;
			const int heightTiles = 7;
			int bottomLocalStart = heightTiles - 3;
			int bottomLocalEnd = heightTiles - 1;

			int leftTopLeftX = x + 1;
			for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
			{
				int topLeftY = y - localY;
				if (!WorldGen.InWorld(leftTopLeftX, topLeftY, 2)) continue;
				Tile tl = Framing.GetTileSafely(leftTopLeftX, topLeftY);
				if (tl.HasTile && tl.TileType == protocolType && tl.TileFrameX == 0 && tl.TileFrameY == 0) return true;
			}

			int rightTopLeftX = x - widthTiles;
			for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
			{
				int topLeftY = y - localY;
				if (!WorldGen.InWorld(rightTopLeftX, topLeftY, 2)) continue;
				Tile tl = Framing.GetTileSafely(rightTopLeftX, topLeftY);
				if (tl.HasTile && tl.TileType == protocolType && tl.TileFrameX == 0 && tl.TileFrameY == 0) return true;
			}
			return false;
		}

		private static bool IsPortBeltTile(int topLeftX, int topLeftY, int widthTiles, int heightTiles, int x, int y)
		{
			int bottomY = topLeftY + heightTiles - 1;
			for (int portY = bottomY - 2; portY <= bottomY; portY++)
			{
				if (x == topLeftX - 1 && y == portY) return true;
				if (x == topLeftX + widthTiles && y == portY) return true;
			}
			return false;
		}

		public static int InferPlacementDir(int x, int y, int playerDirection)
		{
			if (TryGetProtocolStoragePortInwardDir(x, y, out int portDir)) return portDir;
			if (TryGetMachinePortInwardDir(x, y, out int machDir)) return machDir;
			if (Has(x - 1, y) && TryGetDir(x - 1, y, out int nd) && nd == 3) return 3;
			if (Has(x + 1, y) && TryGetDir(x + 1, y, out nd) && nd == 2) return 2;
			if (Has(x, y - 1) && TryGetDir(x, y - 1, out nd) && nd == 1) return 1;
			if (Has(x, y + 1) && TryGetDir(x, y + 1, out nd) && nd == 0) return 0;
			if (Has(x - 1, y) && TryGetDir(x - 1, y, out nd)) return nd;
			if (Has(x + 1, y) && TryGetDir(x + 1, y, out nd)) return nd;
			if (Has(x, y - 1) && TryGetDir(x, y - 1, out nd)) return nd;
			if (Has(x, y + 1) && TryGetDir(x, y + 1, out nd)) return nd;
			return playerDirection == -1 ? 2 : 3;
		}

		private static bool TryGetMachinePortInwardDir(int x, int y, out int dir)
		{
			dir = 3;
			int planterTile = ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>();
			int harvesterTile = ModContent.TileType<global::EndfieldIndustry.Tiles.SeedHarvesterTile>();
			int hydroTile = ModContent.TileType<global::EndfieldIndustry.Tiles.HydroponicBoxTile>();
			int refineryTile = ModContent.TileType<global::EndfieldIndustry.Tiles.RefineryTile>();
			int shaperTile = ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>();
			int bottlerTile = ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>();
			foreach (TileEntity te in TileEntity.ByPosition.Values)
			{
				if (te is PlanterTE planter && TryGetPortDirForMachine(x, y, planter.Position.X, planter.Position.Y, 7, 6, 3, 2, planterTile, out dir)) return true;
				if (te is SeedHarvesterTE harvester && TryGetPortDirForMachine(x, y, harvester.Position.X, harvester.Position.Y, 7, 4, 3, 3, harvesterTile, out dir)) return true;
				if (te is HydroponicBoxTE hydro && TryGetPortDirForMachine(x, y, hydro.Position.X, hydro.Position.Y, 5, 3, 2, 3, hydroTile, out dir)) return true;
				if (te is RefineryTE refinery && TryGetPortDirForMachine(x, y, refinery.Position.X, refinery.Position.Y, 5, 6, 3, 2, refineryTile, out dir)) return true;
				if (te is ShaperTE shaper && TryGetPortDirForMachine(x, y, shaper.Position.X, shaper.Position.Y, 5, 5, 3, 2, shaperTile, out dir)) return true;
				if (te is BottlerTE bottler && TryGetPortDirForMachine(x, y, bottler.Position.X, bottler.Position.Y, 9, 5, 3, 2, bottlerTile, out dir)) return true;
			}
			return false;
		}

		/// <summary>面朝左时对调左右端口朝向语义，与物品出入逻辑一致。</summary>
		private static bool TryGetPortDirForMachine(int x, int y, int tx, int ty, int w, int h, int leftDir, int rightDir, int machineTileType, out int dir)
		{
			bool facingLeft = MachinePlacementHelper.IsFacingLeft(machineTileType, tx, ty, w);
			for (int ly = h - 3; ly <= h - 1; ly++)
			{
				if (x == tx - 1 && y == ty + ly)
				{
					dir = 3; // 左侧端口指向机体内部（向右）
					return true;
				}
				if (x == tx + w && y == ty + ly)
				{
					dir = 2; // 右侧端口指向机体内部（向左）
					return true;
				}
			}
			dir = 3;
			return false;
		}

		public static bool RemoveAt(int x, int y)
		{
			bool removed = _dirByTile.Remove(Pack(x, y));
			if (removed) ConveyorJunctionLayerSystem.RemoveAt(x, y, out _, out _);
			return removed;
		}

		public static int GetConnectionMask(int x, int y)
		{
			if (!Has(x, y)) return 0;
			int mask = 0;
			if (AreConnected(x, y, x, y - 1)) mask |= 1;
			if (AreConnected(x, y, x + 1, y)) mask |= 2;
			if (AreConnected(x, y, x, y + 1)) mask |= 4;
			if (AreConnected(x, y, x - 1, y)) mask |= 8;
			return mask;
		}

		public static bool AreConnected(int ax, int ay, int bx, int by)
		{
			if (!Has(ax, ay) || !Has(bx, by)) return false;
			int dx = bx - ax;
			int dy = by - ay;
			if ((dx == 0 && dy == 0) || (System.Math.Abs(dx) + System.Math.Abs(dy) != 1)) return false;
			TryGetDir(ax, ay, out int ad);
			TryGetDir(bx, by, out int bd);
			Point astep = DirToStep(ad);
			Point bstep = DirToStep(bd);
			return (astep.X == dx && astep.Y == dy) || (bstep.X == -dx && bstep.Y == -dy);
		}

		private static Point DirToStep(int dir) => dir switch
		{
			0 => new Point(0, -1),
			1 => new Point(0, 1),
			2 => new Point(-1, 0),
			_ => new Point(1, 0),
		};

		public override void ClearWorld() => _dirByTile.Clear();

		public override void SaveWorldData(TagCompound tag)
		{
			int n = _dirByTile.Count;
			int[] xs = new int[n];
			int[] ys = new int[n];
			byte[] ds = new byte[n];
			int k = 0;
			foreach (var kv in _dirByTile)
			{
				Unpack(kv.Key, out int x, out int y);
				xs[k] = x; ys[k] = y; ds[k] = kv.Value; k++;
			}
			tag["ConveyorLayer_X"] = xs;
			tag["ConveyorLayer_Y"] = ys;
			tag["ConveyorLayer_D"] = ds;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			_dirByTile.Clear();
			if (!tag.ContainsKey("ConveyorLayer_X")) return;
			int[] xs = tag.GetIntArray("ConveyorLayer_X");
			int[] ys = tag.GetIntArray("ConveyorLayer_Y");
			byte[] ds = tag.GetByteArray("ConveyorLayer_D");
			int n = xs.Length;
			if (ys.Length < n) n = ys.Length;
			if (ds.Length < n) n = ds.Length;
			for (int i = 0; i < n; i++)
			{
				if (!WorldGen.InWorld(xs[i], ys[i], 2)) continue;
				byte d = ds[i];
				if (d > 3) d = 3;
				_dirByTile[Pack(xs[i], ys[i])] = d;
			}
		}

		public static void SendPlacePacketToServer(Mod mod, int x, int y)
		{
			ModPacket p = mod.GetPacket();
			p.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.ConveyorLayerPlace);
			p.Write(x);
			p.Write(y);
			p.Send();
		}

		public static void HandlePlacePacketServer(Mod mod, BinaryReader reader, int whoAmI)
		{
			int x = reader.ReadInt32();
			int y = reader.ReadInt32();
			if (!WorldGen.InWorld(x, y, 2)) return;
			if (!EndfieldPowerSystem.IndustrialMode) return;
			int dir = InferPlacementDir(x, y, Main.player[whoAmI]?.direction ?? 1);
			if (!PlaceAt(x, y, dir)) return;
			BroadcastEdit(mod, x, y, placed: true, dir: dir, ignore: whoAmI);
		}

		private static bool TryGetProtocolStoragePortInwardDir(int x, int y, out int dir)
		{
			dir = 3;
			int protocolType = ModContent.TileType<global::EndfieldIndustry.Tiles.ProtocolStorageChestTile>();
			const int widthTiles = 7;
			const int heightTiles = 7;
			int bottomLocalStart = heightTiles - 3;
			int bottomLocalEnd = heightTiles - 1;
			int topLeftX = x + 1;
			for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
			{
				int topLeftY = y - localY;
				if (!WorldGen.InWorld(topLeftX, topLeftY, 2)) continue;
				Tile tl = Framing.GetTileSafely(topLeftX, topLeftY);
				if (tl.HasTile && tl.TileType == protocolType && tl.TileFrameX == 0 && tl.TileFrameY == 0) { dir = 3; return true; }
			}
			topLeftX = x - widthTiles;
			for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
			{
				int topLeftY = y - localY;
				if (!WorldGen.InWorld(topLeftX, topLeftY, 2)) continue;
				Tile tl = Framing.GetTileSafely(topLeftX, topLeftY);
				if (tl.HasTile && tl.TileType == protocolType && tl.TileFrameX == 0 && tl.TileFrameY == 0) { dir = 2; return true; }
			}
			return false;
		}

		public static void HandleWrenchRemovePacketServer(Mod mod, BinaryReader reader, int whoAmI)
		{
			int x = reader.ReadInt32();
			int y = reader.ReadInt32();
			if (!WorldGen.InWorld(x, y, 2)) return;
			if (ConveyorJunctionLayerSystem.RemoveAt(x, y, out bool wasTee, out bool wasCross))
			{
				Player plr = Main.player[whoAmI];
				if (plr != null && plr.active)
				{
					int junctionItemType = wasTee ? ModContent.ItemType<global::EndfieldIndustry.Items.ConveyorTeeItem>() : ModContent.ItemType<global::EndfieldIndustry.Items.ConveyorCrossItem>();
					plr.QuickSpawnItem(plr.GetSource_Misc("ConveyorWrenchRemoveJunction"), junctionItemType, 1);
				}
				ConveyorJunctionLayerSystem.BroadcastRemove(mod, x, y, ignore: whoAmI);
				return;
			}
			if (!RemoveAt(x, y)) return;
			Player plr2 = Main.player[whoAmI];
			if (plr2 != null && plr2.active)
				plr2.QuickSpawnItem(plr2.GetSource_Misc("ConveyorWrenchRemove"), ModContent.ItemType<global::EndfieldIndustry.Items.ConveyorItem>(), 1);
			BroadcastEdit(mod, x, y, placed: false, dir: 3, ignore: whoAmI);
		}

		public static void HandleBroadcastClient(BinaryReader reader)
		{
			int x = reader.ReadInt32();
			int y = reader.ReadInt32();
			bool placed = reader.ReadByte() != 0;
			int dir = reader.ReadByte();
			if (!WorldGen.InWorld(x, y, 2)) return;
			long key = Pack(x, y);
			if (!placed) _dirByTile.Remove(key); else _dirByTile[key] = (byte)(dir < 0 || dir > 3 ? 3 : dir);
		}

		private static void BroadcastEdit(Mod mod, int x, int y, bool placed, int dir, int ignore)
		{
			ModPacket b = mod.GetPacket();
			b.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.ConveyorLayerBroadcast);
			b.Write(x);
			b.Write(y);
			b.Write((byte)(placed ? 1 : 0));
			b.Write((byte)(dir < 0 || dir > 3 ? 3 : dir));
			b.Send(-1, ignore);
		}

		private static long Pack(int x, int y) => ((long)x & 0xFFFFFFFFL) | ((long)y << 32);
		private static void Unpack(long key, out int x, out int y) { x = (int)(key & 0xFFFFFFFFL); y = (int)(key >> 32); }
	}
}
