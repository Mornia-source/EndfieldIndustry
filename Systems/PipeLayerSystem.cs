using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Tiles;

namespace EndfieldIndustry.Systems
{
	public class PipeLayerSystem : ModSystem
	{
		private static readonly HashSet<long> _tiles = new HashSet<long>();
		private static readonly Dictionary<long, byte> _waterByTile = new Dictionary<long, byte>();
		private static readonly HashSet<long> _consumerReachable = new HashSet<long>();

		private const byte MaxWater = 255;
		private const int PumpInjectPerTick = 8;
		private const int FlowPerTick = 4;

		public static bool Has(int x, int y) => _tiles.Contains(Pack(x, y));

		public static bool TryConsumeWaterAtMachineBoundary(int tx, int ty, int w, int h, int amount)
		{
			if (amount <= 0) return true;
			for (int x = tx; x < tx + w; x++)
			{
				if (TryConsumeAt(x, ty - 1, amount)) return true;
				if (TryConsumeAt(x, ty + h, amount)) return true;
			}
			for (int y = ty; y < ty + h; y++)
			{
				if (TryConsumeAt(tx - 1, y, amount)) return true;
				if (TryConsumeAt(tx + w, y, amount)) return true;
			}
			return false;
		}

		public static byte GetWaterLevel(int x, int y)
		{
			if (_waterByTile.TryGetValue(Pack(x, y), out byte v)) return v;
			return 0;
		}

		public static bool ShouldDrawWaterOverlay(int x, int y)
		{
			long k = Pack(x, y);
			if (!_tiles.Contains(k)) return false;
			if (!_consumerReachable.Contains(k)) return false;
			return GetWaterLevel(x, y) > 0;
		}

		private static bool TryConsumeAt(int x, int y, int amount)
		{
			long k = Pack(x, y);
			if (!_tiles.Contains(k)) return false;
			if (!_waterByTile.TryGetValue(k, out byte cur) || cur < amount) return false;
			_waterByTile[k] = (byte)(cur - amount);
			return true;
		}

		public static int GetConnectedWaterForPump(int pumpTopLeftX, int pumpTopLeftY)
		{
			if (!WorldGen.InWorld(pumpTopLeftX, pumpTopLeftY, 2)) return 0;
			Tile tile = Framing.GetTileSafely(pumpTopLeftX, pumpTopLeftY);
			int tileType = ModContent.TileType<WaterPumpTile>();
			if (!tile.HasTile || tile.TileType != tileType) return 0;
			if (tile.TileFrameY != 0 || MachinePlacementHelper.GetLocalFrameX(tile, WaterPumpTile.WidthTiles) != 0) return 0;

			bool facingLeft = MachinePlacementHelper.IsFacingLeft(tile, WaterPumpTile.WidthTiles);
			int portX = facingLeft ? pumpTopLeftX + WaterPumpTile.WidthTiles : pumpTopLeftX - 1;
			int portY = pumpTopLeftY + (WaterPumpTile.HeightTiles / 2);
			if (!Has(portX, portY)) return 0;

			Queue<long> q = new Queue<long>();
			HashSet<long> visited = new HashSet<long>();
			q.Enqueue(Pack(portX, portY));
			int total = 0;
			while (q.Count > 0)
			{
				long k = q.Dequeue();
				if (!visited.Add(k)) continue;
				if (!_tiles.Contains(k)) continue;
				total += _waterByTile.TryGetValue(k, out byte w) ? w : 0;
				Unpack(k, out int x, out int y);
				AddIfHas(x, y - 1);
				AddIfHas(x + 1, y);
				AddIfHas(x, y + 1);
				AddIfHas(x - 1, y);
			}
			return total;

			void AddIfHas(int x, int y)
			{
				long nk = Pack(x, y);
				if (_tiles.Contains(nk) && !visited.Contains(nk)) q.Enqueue(nk);
			}
		}

		public static bool PlaceAt(int x, int y, int dirIgnored = 0)
		{
			long key = Pack(x, y);
			if (_tiles.Contains(key)) return false;
			if (!CanPlaceAt(x, y)) return false;
			_tiles.Add(key);
			if (!_waterByTile.ContainsKey(key)) _waterByTile[key] = 0;
			return true;
		}

		public static bool RemoveAt(int x, int y)
		{
			long key = Pack(x, y);
			bool removed = _tiles.Remove(key);
			if (removed)
			{
				_waterByTile.Remove(key);
			}
			return removed;
		}

		public static bool CanPlaceAt(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 2)) return false;
			if (Has(x, y)) return false;
			if (Has(x, y - 1) || Has(x + 1, y) || Has(x, y + 1) || Has(x - 1, y)) return true;
			return IsMachineWaterPortTile(x, y);
		}

		private static bool IsMachineWaterPortTile(int x, int y)
		{
			int planterType = ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>();
			int hydroType = ModContent.TileType<global::EndfieldIndustry.Tiles.HydroponicBoxTile>();
			int bottlerType = ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>();
			int shaperType = ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>();
			int pumpType = ModContent.TileType<global::EndfieldIndustry.Tiles.WaterPumpTile>();

			if (TryMatchTopPortFromTile(x, y, planterType, 7)) return true;
			if (TryMatchTopPortFromTile(x, y, hydroType, 5)) return true;
			if (TryMatchSidePortFromTile(x, y, bottlerType, 9, 5)) return true;
			if (TryMatchSidePortFromTile(x, y, shaperType, 5, 5)) return true;
			if (TryMatchPumpWaterPortFromTile(x, y, pumpType)) return true;

			return IsWaterPumpPortFromWorld(x, y);
		}

		private static bool IsConsumerWaterPortTile(int x, int y)
		{
			int planterType = ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>();
			int hydroType = ModContent.TileType<global::EndfieldIndustry.Tiles.HydroponicBoxTile>();
			int bottlerType = ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>();
			int shaperType = ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>();
			if (TryMatchTopPortFromTile(x, y, planterType, 7)) return true;
			if (TryMatchTopPortFromTile(x, y, hydroType, 5)) return true;
			if (TryMatchSidePortFromTile(x, y, bottlerType, 9, 5)) return true;
			if (TryMatchSidePortFromTile(x, y, shaperType, 5, 5)) return true;
			return false;
		}

		private static bool TryMatchTopPortFromTile(int x, int y, int tileType, int widthTiles)
		{
			int topLeftY = y + 1;
			for (int dx = 0; dx < widthTiles; dx++)
			{
				int topLeftX = x - dx;
				if (!WorldGen.InWorld(topLeftX, topLeftY, 2)) continue;
				Tile tile = Framing.GetTileSafely(topLeftX, topLeftY);
				if (!tile.HasTile || tile.TileType != tileType || tile.TileFrameY != 0) continue;
				if (MachinePlacementHelper.GetLocalFrameX(tile, widthTiles) / 17 != dx) continue;
				return true;
			}
			return false;
		}

		private static bool TryMatchSidePortFromTile(int x, int y, int tileType, int w, int h)
		{
			for (int dy = 0; dy < h; dy++)
			{
				int ty = y - dy;
				// Check left side of machine
				if (WorldGen.InWorld(x + 1, ty, 2))
				{
					Tile t = Framing.GetTileSafely(x + 1, ty);
					if (t.HasTile && t.TileType == tileType && t.TileFrameY / 17 == dy && MachinePlacementHelper.GetLocalFrameX(t, w) == 0) return true;
				}
				// Check right side of machine
				if (WorldGen.InWorld(x - w, ty, 2))
				{
					Tile t = Framing.GetTileSafely(x - w, ty);
					if (t.HasTile && t.TileType == tileType && t.TileFrameY / 17 == dy && MachinePlacementHelper.GetLocalFrameX(t, w) / 17 == w - 1) return true;
				}
			}
			// Also check top side
			return TryMatchTopPortFromTile(x, y, tileType, w);
		}

		private static bool TryMatchPumpWaterPortFromTile(int x, int y, int tileType)
		{
			int localY = WaterPumpTile.HeightTiles / 2;
			int topLeftY = y - localY;
			if (TryMatchTopLeft(topLeftX: x + 1, topLeftY, tileType, WaterPumpTile.WidthTiles, facingLeft: false)) return true;
			return TryMatchTopLeft(topLeftX: x - WaterPumpTile.WidthTiles, topLeftY, tileType, WaterPumpTile.WidthTiles, facingLeft: true);
		}

		private static bool TryMatchTopLeft(int topLeftX, int topLeftY, int tileType, int widthTiles, bool facingLeft)
		{
			if (!WorldGen.InWorld(topLeftX, topLeftY, 2)) return false;
			Tile tile = Framing.GetTileSafely(topLeftX, topLeftY);
			if (!tile.HasTile || tile.TileType != tileType || tile.TileFrameY != 0)
				return false;
			if (MachinePlacementHelper.GetLocalFrameX(tile, widthTiles) != 0)
				return false;
			return MachinePlacementHelper.IsFacingLeft(tile, widthTiles) == facingLeft;
		}

		private static bool IsWaterPumpPortFromWorld(int x, int y)
		{
			int tileType = ModContent.TileType<WaterPumpTile>();
			for (int topLeftX = x - WaterPumpTile.WidthTiles; topLeftX <= x + WaterPumpTile.WidthTiles; topLeftX++)
				for (int topLeftY = y - WaterPumpTile.HeightTiles; topLeftY <= y; topLeftY++)
				{
					if (!WorldGen.InWorld(topLeftX, topLeftY, 2)) continue;
					Tile tile = Framing.GetTileSafely(topLeftX, topLeftY);
					if (!tile.HasTile || tile.TileType != tileType || tile.TileFrameY != 0 || MachinePlacementHelper.GetLocalFrameX(tile, WaterPumpTile.WidthTiles) != 0) continue;
					bool facingLeft = MachinePlacementHelper.IsFacingLeft(tile, WaterPumpTile.WidthTiles);
					int portX = facingLeft ? topLeftX + WaterPumpTile.WidthTiles : topLeftX - 1;
					int portY = topLeftY + (WaterPumpTile.HeightTiles / 2);
					if (x == portX && y == portY) return true;
				}
			return false;
		}

		private static int GetBottlerWaterPortX(int topLeftX, int topLeftY)
		{
			Tile tile = Framing.GetTileSafely(topLeftX, topLeftY);
			bool facingLeft = tile.HasTile && tile.TileType == ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>() && MachinePlacementHelper.IsFacingLeft(tile, TileEntities.BottlerTE.WidthTiles);
			return facingLeft ? topLeftX + TileEntities.BottlerTE.WidthTiles : topLeftX - 1;
		}

		public static int InferPlacementDir(int x, int y, int playerDirection) => playerDirection == -1 ? 2 : 3;

		public static int GetConnectionMask(int x, int y)
		{
			if (!Has(x, y)) return 0;
			int mask = 0;
			if (Has(x, y - 1)) mask |= 1;
			if (Has(x + 1, y)) mask |= 2;
			if (Has(x, y + 1)) mask |= 4;
			if (Has(x - 1, y)) mask |= 8;
			return mask;
		}

		public static bool IsPlanterConnected(TileEntities.PlanterTE te)
		{
			if (te == null) return false;
			if (!TryResolveTopLeft(ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>(), 7, 6, te.Position, out Point16 topLeft)) topLeft = te.Position;
			return IsPipeConnectedToWaterSource(topLeft.X, topLeft.Y, 7, 6);
		}

		public static bool IsHydroConnected(TileEntities.HydroponicBoxTE te)
		{
			if (te == null) return false;
			if (!TryResolveTopLeft(ModContent.TileType<global::EndfieldIndustry.Tiles.HydroponicBoxTile>(), 5, 3, te.Position, out Point16 topLeft)) topLeft = te.Position;
			return IsPipeConnectedToWaterSource(topLeft.X, topLeft.Y, 5, 3);
		}

		public static bool IsBottlerConnected(TileEntities.BottlerTE te)
		{
			if (te == null) return false;
			if (!TryResolveTopLeft(ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>(), 9, 5, te.Position, out Point16 topLeft)) topLeft = te.Position;
			return IsPipeConnectedToWaterSource(topLeft.X, topLeft.Y, 9, 5);
		}

		public static bool IsShaperConnected(TileEntities.ShaperTE te)
		{
			if (te == null) return false;
			if (!TryResolveTopLeft(ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>(), 5, 5, te.Position, out Point16 topLeft)) topLeft = te.Position;
			return IsPipeConnectedToWaterSource(topLeft.X, topLeft.Y, 5, 5);
		}

		private static bool IsPipeConnectedToWaterSource(int tx, int ty, int w, int h)
		{
			Queue<long> q = new Queue<long>();
			HashSet<long> visited = new HashSet<long>();

			// Add all adjacent pipe nodes to search
			for (int x = tx; x < tx + w; x++)
			{
				AddIfHas(x, ty - 1, q); AddIfHas(x, ty + h, q);
			}
			for (int y = ty; y < ty + h; y++)
			{
				AddIfHas(tx - 1, y, q); AddIfHas(tx + w, y, q);
			}

			while (q.Count > 0)
			{
				long k = q.Dequeue();
				if (!visited.Add(k)) continue;
				Unpack(k, out int x, out int y);
				if (IsWaterPumpPortFromWorld(x, y)) return true;
				AddIfHas(x, y - 1, q); AddIfHas(x + 1, y, q); AddIfHas(x, y + 1, q); AddIfHas(x - 1, y, q);
			}
			return false;

			void AddIfHas(int x, int y, Queue<long> queue) { if (Has(x, y)) queue.Enqueue(Pack(x, y)); }
		}

		private static bool TryResolveTopLeft(int tileType, int widthTiles, int heightTiles, Point16 approx, out Point16 topLeft)
		{
			topLeft = Point16.Zero;
			for (int dx = -widthTiles; dx <= widthTiles; dx++)
				for (int dy = -heightTiles; dy <= heightTiles; dy++)
				{
					int x = approx.X + dx; int y = approx.Y + dy;
					if (!WorldGen.InWorld(x, y, 2)) continue;
					Tile tile = Framing.GetTileSafely(x, y);
					if (tile.HasTile && tile.TileType == tileType && tile.TileFrameY == 0 && MachinePlacementHelper.GetLocalFrameX(tile, widthTiles) == 0)
					{ topLeft = new Point16(x, y); return true; }
				}
			return false;
		}

		private static bool IsWaterPumpPortTile(int x, int y)
		{
			return IsWaterPumpPortFromWorld(x, y);
		}

		public override void PostUpdateEverything()
		{
			RebuildConsumerReachable();

			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (_tiles.Count == 0)
				return;

			// 1) 水泵向其连接口注水
			foreach (var key in _tiles)
			{
				Unpack(key, out int x, out int y);
				if (!IsWaterPumpPortTile(x, y))
					continue;
				InjectWaterAt(x, y, PumpInjectPerTick);
			}

			// 2) 管内均压流动（每 tick 小步扩散）
			Dictionary<long, int> delta = new Dictionary<long, int>();
			foreach (var key in _tiles)
			{
				Unpack(key, out int x, out int y);
				FlowEdge(x, y, x + 1, y, delta);
				FlowEdge(x, y, x, y + 1, delta);
			}
			foreach (var kv in delta)
			{
				byte cur = _waterByTile.TryGetValue(kv.Key, out byte c) ? c : (byte)0;
				int next = cur + kv.Value;
				if (next < 0) next = 0;
				if (next > MaxWater) next = MaxWater;
				_waterByTile[kv.Key] = (byte)next;
			}
		}

		private static void InjectWaterAt(int x, int y, int amount)
		{
			long k = Pack(x, y);
			if (!_tiles.Contains(k)) return;
			byte cur = _waterByTile.TryGetValue(k, out byte c) ? c : (byte)0;
			int next = cur + amount;
			if (next > MaxWater) next = MaxWater;
			_waterByTile[k] = (byte)next;
		}

		private static void FlowEdge(int ax, int ay, int bx, int by, Dictionary<long, int> delta)
		{
			long ka = Pack(ax, ay);
			long kb = Pack(bx, by);
			if (!_tiles.Contains(ka) || !_tiles.Contains(kb)) return;
			int wa = _waterByTile.TryGetValue(ka, out byte a) ? a : 0;
			int wb = _waterByTile.TryGetValue(kb, out byte b) ? b : 0;
			int diff = wa - wb;
			if (diff == 0) return;
			int move = System.Math.Min(System.Math.Abs(diff) / 2, FlowPerTick);
			if (move <= 0) return;
			if (diff > 0)
			{
				AddDelta(delta, ka, -move);
				AddDelta(delta, kb, move);
			}
			else
			{
				AddDelta(delta, ka, move);
				AddDelta(delta, kb, -move);
			}
		}

		private static void AddDelta(Dictionary<long, int> delta, long key, int dv)
		{
			delta.TryGetValue(key, out int cur);
			delta[key] = cur + dv;
		}

		private static void RebuildConsumerReachable()
		{
			_consumerReachable.Clear();
			if (_tiles.Count == 0)
				return;

			Queue<long> q = new Queue<long>();
			foreach (long key in _tiles)
			{
				Unpack(key, out int x, out int y);
				if (IsConsumerWaterPortTile(x, y))
				{
					if (_consumerReachable.Add(key))
						q.Enqueue(key);
				}
			}

			while (q.Count > 0)
			{
				long k = q.Dequeue();
				Unpack(k, out int x, out int y);
				TryVisit(x, y - 1);
				TryVisit(x + 1, y);
				TryVisit(x, y + 1);
				TryVisit(x - 1, y);
			}

			void TryVisit(int x, int y)
			{
				long nk = Pack(x, y);
				if (!_tiles.Contains(nk)) return;
				if (_consumerReachable.Add(nk)) q.Enqueue(nk);
			}
		}

		public static void LeakOnRemove(int x, int y)
		{
			long k = Pack(x, y);
			if (!_waterByTile.TryGetValue(k, out byte water) || water <= 0)
				return;
			if (Main.netMode == NetmodeID.Server)
			{
				WorldGen.PlaceLiquid(x, y, (byte)System.Math.Min(255, (int)water), (byte)LiquidID.Water);
				NetMessage.sendWater(x, y);
			}
			else
			{
				WorldGen.PlaceLiquid(x, y, (byte)System.Math.Min(255, (int)water), (byte)LiquidID.Water);
			}
			_waterByTile.Remove(k);
		}

		public override void ClearWorld() { _tiles.Clear(); _waterByTile.Clear(); _consumerReachable.Clear(); }

		public override void SaveWorldData(TagCompound tag)
		{
			int n = _tiles.Count;
			int[] xs = new int[n], ys = new int[n];
			byte[] ws = new byte[n];
			int k = 0;
			foreach (long key in _tiles)
			{
				Unpack(key, out int x, out int y);
				xs[k] = x;
				ys[k] = y;
				ws[k] = _waterByTile.TryGetValue(key, out byte w) ? w : (byte)0;
				k++;
			}
			tag["PipeLayer_X"] = xs;
			tag["PipeLayer_Y"] = ys;
			tag["PipeLayer_W"] = ws;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			_tiles.Clear();
			_waterByTile.Clear();
			_consumerReachable.Clear();
			if (!tag.ContainsKey("PipeLayer_X")) return;
			int[] xs = tag.GetIntArray("PipeLayer_X"), ys = tag.GetIntArray("PipeLayer_Y");
			byte[] ws = tag.ContainsKey("PipeLayer_W") ? tag.GetByteArray("PipeLayer_W") : null;
			int n = System.Math.Min(xs.Length, ys.Length);
			for (int i = 0; i < n; i++)
			{
				if (!WorldGen.InWorld(xs[i], ys[i], 2)) continue;
				long key = Pack(xs[i], ys[i]);
				_tiles.Add(key);
				byte w = (ws != null && i < ws.Length) ? ws[i] : (byte)0;
				if (w > 0) _waterByTile[key] = w;
			}
		}

		public static void SendPlacePacketToServer(Mod mod, int x, int y)
		{
			ModPacket p = mod.GetPacket();
			p.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.PipeLayerPlace);
			p.Write(x); p.Write(y); p.Send();
		}

		public static void HandlePlacePacketServer(Mod mod, BinaryReader reader, int whoAmI)
		{
			int x = reader.ReadInt32(), y = reader.ReadInt32();
			if (!WorldGen.InWorld(x, y, 2) || !EndfieldPowerSystem.IndustrialMode) return;
			if (PlaceAt(x, y, 0)) BroadcastEdit(mod, x, y, placed: true, ignore: whoAmI);
		}

		public static void HandleBroadcastClient(BinaryReader reader)
		{
			int x = reader.ReadInt32(), y = reader.ReadInt32();
			bool placed = reader.ReadByte() != 0;
			if (!WorldGen.InWorld(x, y, 2)) return;
			long key = Pack(x, y);
			if (placed)
			{
				_tiles.Add(key);
				if (!_waterByTile.ContainsKey(key)) _waterByTile[key] = 0;
			}
			else
			{
				_tiles.Remove(key);
				_waterByTile.Remove(key);
			}
		}

		public static void HandleWrenchRemovePacketServer(Mod mod, BinaryReader reader, int whoAmI)
		{
			int x = reader.ReadInt32(), y = reader.ReadInt32();
			if (!WorldGen.InWorld(x, y, 2)) return;
			LeakOnRemove(x, y);
			if (!RemoveAt(x, y)) return;
			Player plr = Main.player[whoAmI];
			if (plr != null && plr.active) plr.QuickSpawnItem(plr.GetSource_Misc("PipeWrenchRemove"), ModContent.ItemType<global::EndfieldIndustry.Items.PipeItem>(), 1);
			BroadcastEdit(mod, x, y, placed: false, ignore: whoAmI);
		}

		private static void BroadcastEdit(Mod mod, int x, int y, bool placed, int ignore)
		{
			ModPacket b = mod.GetPacket();
			b.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.PipeLayerBroadcast);
			b.Write(x); b.Write(y); b.Write((byte)(placed ? 1 : 0)); b.Send(-1, ignore);
		}

		private static long Pack(int x, int y) => ((long)x & 0xFFFFFFFFL) | ((long)y << 32);
		private static void Unpack(long key, out int x, out int y) { x = (int)(key & 0xFFFFFFFFL); y = (int)(key >> 32); }
	}
}
