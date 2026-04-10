using Microsoft.Xna.Framework;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using EndfieldIndustry.Tiles;
using EndfieldIndustry.TileEntities;

namespace EndfieldIndustry.Systems
{
	public class ConveyorItemTransferSystem : ModSystem
	{
		private struct CarryState
		{
			public Point Prev;
			public Point Tile;
			public Point Next;
			public float ProgressPx;
		}

		private static readonly Dictionary<long, uint> _lastOrientUpdate = new Dictionary<long, uint>();
		private static readonly HashSet<long> _manualLocked = new HashSet<long>();
		private const int OrientCooldownTicks = 30;
		private static readonly Dictionary<long, uint> _lastEjectTick = new Dictionary<long, uint>();
		private const uint EjectCooldownTicks = 60u * 3u;
		private static readonly Dictionary<int, CarryState> _carry = new Dictionary<int, CarryState>();
		private static readonly Dictionary<long, bool> _junctionToggle = new Dictionary<long, bool>();
		private const float CarrySpeedPxPerTick = 1.0f;

		public override void ClearWorld()
		{
			_lastOrientUpdate.Clear();
			_manualLocked.Clear();
			_lastEjectTick.Clear();
			_carry.Clear();
			_junctionToggle.Clear();
		}

		public static void ReverseConnectedConveyors(int startX, int startY)
		{
			if (!WorldGen.InWorld(startX, startY, 2))
				return;
			if (!ConveyorLayerSystem.Has(startX, startY))
				return;

			Queue<Point> q = new Queue<Point>();
			HashSet<long> visited = new HashSet<long>();
			q.Enqueue(new Point(startX, startY));
			visited.Add(PackTile(startX, startY));

			const int maxNodes = 16384;
			int nodes = 0;
			while (q.Count > 0)
			{
				Point p = q.Dequeue();
				nodes++;
				if (nodes > maxNodes)
					break;

				if (ConveyorLayerSystem.Has(p.X, p.Y))
				{
					_manualLocked.Add(PackTile(p.X, p.Y));
					if (!ConveyorLayerSystem.TryGetDir(p.X, p.Y, out int oldDir))
						oldDir = 3;
					int newDir = oldDir switch
					{
						0 => 1,
						1 => 0,
						2 => 3,
						_ => 2,
					};
					SetConveyorDir(p.X, p.Y, newDir);
				}

				int cm = ConveyorLayerSystem.GetConnectionMask(p.X, p.Y);
				TryEnqueueNeighbor(p.X, p.Y - 1, cm, 1);
				TryEnqueueNeighbor(p.X + 1, p.Y, cm, 2);
				TryEnqueueNeighbor(p.X, p.Y + 1, cm, 4);
				TryEnqueueNeighbor(p.X - 1, p.Y, cm, 8);

				void TryEnqueueNeighbor(int nx, int ny, int mask, int bit)
				{
					if ((mask & bit) == 0)
						return;
					if (!WorldGen.InWorld(nx, ny, 2))
						return;
					long nk = PackTile(nx, ny);
					if (visited.Contains(nk))
						return;
					visited.Add(nk);
					q.Enqueue(new Point(nx, ny));
				}
			}
		}

		public override void PostUpdateEverything()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			for (int k = 0; k < Main.maxItems; k++)
			{
				Item item = Main.item[k];
				if (item == null || item.IsAir)
					continue;
				if (!item.active)
					continue;
				var tag = item.GetGlobalItem<global::EndfieldIndustry.Items.MachineOutputCarryTagGlobalItem>();
				if (!tag.FromMachineOutput)
					continue;
				if (TryCarryItemOnConveyor(item))
					continue;

				Point tilePos = item.Center.ToTileCoordinates();
				if (!WorldGen.InWorld(tilePos.X, tilePos.Y, 2))
					continue;

				if (!ConveyorLayerSystem.Has(tilePos.X, tilePos.Y))
					continue;

				if (!TryGetNextTile(tilePos.X, tilePos.Y, prev: default, out Point nextTile))
					continue;

				TryInsertToMachine(tilePos.X, tilePos.Y, nextTile.X, nextTile.Y, item);
			}

			TryEjectFromMachines();
		}

		private static bool TryCarryItemOnConveyor(Item item)
		{
			int idx = item.whoAmI;
			if (idx < 0)
				return false;

			if (_carry.TryGetValue(idx, out CarryState st))
			{
				// If item moved too far away from the expected tile (picked up etc.), stop carrying.
				Point curTile = item.Center.ToTileCoordinates();
				if (curTile != st.Tile && curTile != st.Next)
				{
					_carry.Remove(idx);
					return false;
				}
			}
			else
			{
				Point tile = item.Center.ToTileCoordinates();
				if (!WorldGen.InWorld(tile.X, tile.Y, 2))
					return false;
				if (!ConveyorLayerSystem.Has(tile.X, tile.Y))
					return false;
				if (!TryGetNextTile(tile.X, tile.Y, prev: default, out Point next))
					return false;
				st = new CarryState { Prev = tile, Tile = tile, Next = next, ProgressPx = 0f };
				_carry[idx] = st;
			}

			// Validate current tile is still a conveyor.
			if (!ConveyorLayerSystem.Has(st.Tile.X, st.Tile.Y))
			{
				_carry.Remove(idx);
				return false;
			}

			// Ensure next tile points from current tile, and is a conveyor.
			if (!TryGetNextTile(st.Tile.X, st.Tile.Y, st.Prev, out Point nextTile))
			{
				_carry.Remove(idx);
				return false;
			}
			st.Next = nextTile;
			if (!WorldGen.InWorld(st.Next.X, st.Next.Y, 2))
			{
				_carry.Remove(idx);
				return false;
			}
			if (!ConveyorLayerSystem.Has(st.Next.X, st.Next.Y))
			{
				_carry.Remove(idx);
				return false;
			}

			st.ProgressPx += CarrySpeedPxPerTick;
			while (st.ProgressPx >= 16f)
			{
				st.ProgressPx -= 16f;
				Point oldTile = st.Tile;
				st.Prev = oldTile;
				st.Tile = st.Next;
				if (!TryGetNextTile(st.Tile.X, st.Tile.Y, st.Prev, out Point nn))
				{
					_carry.Remove(idx);
					return false;
				}
				st.Next = nn;
				if (!WorldGen.InWorld(st.Next.X, st.Next.Y, 2))
				{
					_carry.Remove(idx);
					return false;
				}
				if (!ConveyorLayerSystem.Has(st.Next.X, st.Next.Y))
				{
					_carry.Remove(idx);
					return false;
				}
			}

			Vector2 from = new Vector2((st.Tile.X + 0.5f) * 16f, (st.Tile.Y + 0.5f) * 16f);
			Vector2 to = new Vector2((st.Next.X + 0.5f) * 16f, (st.Next.Y + 0.5f) * 16f);
			Vector2 pos = Vector2.Lerp(from, to, st.ProgressPx / 16f);
			item.velocity = Vector2.Zero;
			item.Center = pos;
			_carry[idx] = st;

			return true;
		}

		private static bool TryGetProtocolStorageInwardDirFromPortBelt(int beltX, int beltY, out int dir)
		{
			dir = 3;
			if (!TryFindProtocolStorageForInputPort(beltX, beltY, out Point16 topLeft))
				return false;

			// If this belt is on the right side of the protocol storage, inward is LEFT.
			// left belts:  x == topLeft.X - 1 -> inward RIGHT (3)
			// right belts: x == topLeft.X + 7 -> inward LEFT (2)
			if (beltX == topLeft.X + 7)
			{
				dir = 2;
				return true;
			}
			dir = 3;
			return true;
		}

		private static bool TryGetNextTile(int x, int y, Point prev, out Point nextTile)
		{
			nextTile = default;
			if (!ConveyorLayerSystem.Has(x, y))
				return false;

			if (!ConveyorLayerSystem.TryGetDir(x, y, out int dir))
				dir = 3;
			if (dir < 0 || dir > 3)
				dir = 3;

			int incomingSide = GetIncomingSideFromPrev(x, y, prev);

			if (incomingSide >= 0 && ConveyorJunctionLayerSystem.TryGet(x, y, out bool isTee, out bool isCross, out int rot))
			{
				if (isCross)
				{
					int outSide = incomingSide switch
					{
						0 => 2,
						2 => 0,
						1 => 3,
						_ => 1,
					};
					int outDir = SideToDir(outSide);
					Point step = DirToStep(outDir);
					nextTile = new Point(x + step.X, y + step.Y);
					return true;
				}

				if (isTee)
				{
					int teeMask = rot switch
					{
						0 => 14, // E,S,W open
						1 => 13, // N,S,W open
						2 => 11, // N,E,W open
						_ => 7,  // N,E,S open
					};

					if (PopCount4(teeMask) == 3)
					{
						int a = -1;
						int b = -1;
						for (int s = 0; s < 4; s++)
						{
							if (s == incomingSide)
								continue;
							if (!IsSideConnected(teeMask, s))
								continue;
							if (a < 0) a = s;
							else { b = s; break; }
						}

						if (a >= 0 && b >= 0)
						{
							long key = PackTile(x, y);
							_junctionToggle.TryGetValue(key, out bool toggle);
							int chooseSide = toggle ? b : a;
							_junctionToggle[key] = !toggle;
							int outDir = SideToDir(chooseSide);
							Point step = DirToStep(outDir);
							nextTile = new Point(x + step.X, y + step.Y);
							return true;
						}
					}
				}
			}

			Point step2 = DirToStep(dir);
			nextTile = new Point(x + step2.X, y + step2.Y);
			return true;
		}

		private static int GetIncomingSideFromPrev(int x, int y, Point prev)
		{
			// side: 0=N,1=E,2=S,3=W (relative to current tile)
			if (prev == default)
				return -1;
			if (prev.X == x && prev.Y == y - 1) return 0;
			if (prev.X == x + 1 && prev.Y == y) return 1;
			if (prev.X == x && prev.Y == y + 1) return 2;
			if (prev.X == x - 1 && prev.Y == y) return 3;
			return -1;
		}

		private static bool IsSideConnected(int mask, int side)
		{
			return side switch
			{
				0 => (mask & 1) != 0,
				1 => (mask & 2) != 0,
				2 => (mask & 4) != 0,
				_ => (mask & 8) != 0,
			};
		}

		private static int SideToDir(int side)
		{
			return side switch
			{
				0 => 0,
				1 => 3,
				2 => 1,
				_ => 2,
			};
		}

		private static Point DirToStep(int dir)
		{
			return dir switch
			{
				0 => new Point(0, -1),
				1 => new Point(0, 1),
				2 => new Point(-1, 0),
				_ => new Point(1, 0),
			};
		}

		private static int PopCount4(int mask)
		{
			int c = 0;
			if ((mask & 1) != 0) c++;
			if ((mask & 2) != 0) c++;
			if ((mask & 4) != 0) c++;
			if ((mask & 8) != 0) c++;
			return c;
		}

		private static void TryInsertToMachine(int beltX, int beltY, int nextX, int nextY, Item item)
		{
			if (item == null || item.IsAir)
				return;
			if (!WorldGen.InWorld(nextX, nextY, 2))
				return;

			// 仅当传送带方向“指向机器端口”时才吸入：
			// 即 belt 的 nextTile 是机器本体格子。
			Tile nt = Framing.GetTileSafely(nextX, nextY);
			if (!nt.HasTile)
				return;

			// Protocol Storage Chest: input-only sink -> deposit into Integrated Core storage.
			if (TryFindProtocolStorageForInputPort(beltX, beltY, out Point16 protocolTopLeft))
			{
				TryDepositToNearestIntegratedCore(protocolTopLeft, item);
				return;
			}

			if (TryFindMachineForInputPort(beltX, beltY, out int kind, out Point16 topLeft))
			{
				if (!TileEntity.ByPosition.TryGetValue(topLeft, out var te))
					return;

				switch (kind)
				{
					case 0 when te is PlanterTE planter:
						TryInsertPlanter(planter, item);
						break;
					case 1 when te is SeedHarvesterTE harvester:
						TryInsertHarvester(harvester, item);
						break;
					case 2 when te is RefineryTE refinery:
						TryInsertRefinery(refinery, item);
						break;
					case 3 when te is ShaperTE shaper:
						TryInsertShaper(shaper, item);
						break;
					case 4 when te is BottlerTE bottler:
						TryInsertBottler(bottler, item);
						break;
				}
			}
		}

		private static bool TryFindMachineForInputPort(int beltX, int beltY, out int kind, out Point16 topLeft)
		{
			kind = -1;
			topLeft = Point16.Zero;

			int planterType = ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>();
			int harvesterType = ModContent.TileType<global::EndfieldIndustry.Tiles.SeedHarvesterTile>();
			int refineryType = ModContent.TileType<global::EndfieldIndustry.Tiles.RefineryTile>();
			int shaperType = ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>();
			int bottlerType = ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>();

			if (TryFindMachineTopLeftFromInputPort(beltX, beltY, planterType, 7, 6, out topLeft)) { kind = 0; return true; }
			if (TryFindMachineTopLeftFromInputPort(beltX, beltY, harvesterType, 7, 4, out topLeft)) { kind = 1; return true; }
			if (TryFindMachineTopLeftFromInputPort(beltX, beltY, refineryType, 5, 6, out topLeft)) { kind = 2; return true; }
			if (TryFindMachineTopLeftFromInputPort(beltX, beltY, shaperType, 5, 5, out topLeft)) { kind = 3; return true; }
			if (TryFindMachineTopLeftFromInputPort(beltX, beltY, bottlerType, 9, 5, out topLeft)) { kind = 4; return true; }
			return false;
		}

		private static bool TryFindProtocolStorageForInputPort(int beltX, int beltY, out Point16 topLeft)
		{
			topLeft = Point16.Zero;
			int protocolType = ModContent.TileType<global::EndfieldIndustry.Tiles.ProtocolStorageChestTile>();

			// Protocol storage has INPUT ports on BOTH sides, spanning the bottom 3 tiles.
			// Left port belts:  (topLeftX - 1, topLeftY + 4..6)
			// Right port belts: (topLeftX + 7, topLeftY + 4..6)
			const int widthTiles = 7;
			const int heightTiles = 7;
			int bottomLocalStart = heightTiles - 3;
			int bottomLocalEnd = heightTiles - 1;

			// Try interpret (beltX,beltY) as LEFT side port.
			{
				int topLeftX = beltX + 1;
				for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
				{
					int topLeftY = beltY - localY;
					if (!WorldGen.InWorld(topLeftX, topLeftY, 2))
						continue;
					Tile tl = Framing.GetTileSafely(topLeftX, topLeftY);
					if (!tl.HasTile || tl.TileType != protocolType)
						continue;
					if (tl.TileFrameY != 0 || MachinePlacementHelper.GetLocalFrameX(tl, widthTiles) != 0)
						continue;
					topLeft = new Point16(topLeftX, topLeftY);
					return true;
				}
			}

			// Try interpret (beltX,beltY) as RIGHT side port.
			{
				int topLeftX = beltX - widthTiles;
				for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
				{
					int topLeftY = beltY - localY;
					if (!WorldGen.InWorld(topLeftX, topLeftY, 2))
						continue;
					Tile tl = Framing.GetTileSafely(topLeftX, topLeftY);
					if (!tl.HasTile || tl.TileType != protocolType)
						continue;
					if (tl.TileFrameY != 0 || MachinePlacementHelper.GetLocalFrameX(tl, widthTiles) != 0)
						continue;
					topLeft = new Point16(topLeftX, topLeftY);
					return true;
				}
			}

			return false;
		}

		private static void TryDepositToNearestIntegratedCore(Point16 fromTopLeft, Item src)
		{
			if (src == null || src.IsAir || src.stack <= 0)
				return;

			IntegratedCoreTE core = FindNearestIntegratedCore(fromTopLeft);
			if (core == null)
				return;

			if (core.Items == null || core.Items.Length != IntegratedCoreTE.Slots)
				core.Items = new Item[IntegratedCoreTE.Slots];
			for (int i = 0; i < core.Items.Length; i++)
				core.Items[i] ??= new Item();

			DepositIntoCore(core, src);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, number: core.ID);
		}

		private static IntegratedCoreTE FindNearestIntegratedCore(Point16 fromTopLeft)
		{
			EnsureIntegratedCoreEntities();
			IntegratedCoreTE best = null;
			float bestDist = float.MaxValue;
			Vector2 fromWorld = new Vector2((fromTopLeft.X + 1f) * 16f, (fromTopLeft.Y + 1f) * 16f);
			foreach (TileEntity te in TileEntity.ByPosition.Values)
			{
				if (te is not IntegratedCoreTE core)
					continue;
				Vector2 coreWorld = new Vector2((core.Position.X + 6f) * 16f, (core.Position.Y + 8f) * 16f);
				float d = Vector2.DistanceSquared(fromWorld, coreWorld);
				if (d < bestDist)
				{
					bestDist = d;
					best = core;
				}
			}
			return best;
		}

		private static void EnsureIntegratedCoreEntities()
		{
			int coreTileType = ModContent.TileType<global::EndfieldIndustry.Tiles.IntegratedCoreTile>();
			for (int x = 5; x < Main.maxTilesX - 5; x++)
			{
				for (int y = 5; y < Main.maxTilesY - 5; y++)
				{
					Tile tile = Framing.GetTileSafely(x, y);
					if (!tile.HasTile || tile.TileType != coreTileType)
						continue;
					if (tile.TileFrameX != 0 || tile.TileFrameY != 0)
						continue;
					Point16 topLeft = new Point16(x, y);
					if (!TileEntity.ByPosition.ContainsKey(topLeft))
						ModContent.GetInstance<IntegratedCoreTE>().Place(x, y);
				}
			}
		}

		private static void DepositIntoCore(IntegratedCoreTE core, Item src)
		{
			if (core == null || core.Items == null)
				return;
			if (src == null || src.IsAir || src.stack <= 0)
				return;

			// 1) Merge into existing stacks.
			for (int i = 0; i < core.Items.Length; i++)
			{
				Item dest = core.Items[i];
				if (dest == null || dest.IsAir)
					continue;
				if (dest.type != src.type)
					continue;
				int can = dest.maxStack - dest.stack;
				if (can <= 0)
					continue;
				int move = src.stack;
				if (move > can)
					move = can;
				dest.stack += move;
				src.stack -= move;
				if (src.stack <= 0)
				{
					src.TurnToAir();
					return;
				}
			}

			// 2) Put into empty slots.
			for (int i = 0; i < core.Items.Length; i++)
			{
				Item dest = core.Items[i];
				if (dest == null)
				{
					dest = new Item();
					core.Items[i] = dest;
				}
				if (!dest.IsAir)
					continue;
				dest.SetDefaults(src.type);
				int move = src.stack;
				if (move > dest.maxStack)
					move = dest.maxStack;
				dest.stack = move;
				src.stack -= move;
				if (src.stack <= 0)
				{
					src.TurnToAir();
					return;
				}
			}
		}

		/// <summary>入货口：面朝右时在机体西侧传送带列，面朝左时在东侧列（与出货对调）。</summary>
		private static bool TryFindMachineTopLeftFromInputPort(int portX, int portY, int machineType, int widthTiles, int heightTiles, out Point16 topLeft)
		{
			topLeft = Point16.Zero;
			int bottomLocalStart = heightTiles - 3;
			int bottomLocalEnd = heightTiles - 1;

			int westCandidateTopLeftX = portX + 1;
			for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
			{
				int candTopLeftY = portY - localY;
				if (!WorldGen.InWorld(westCandidateTopLeftX, candTopLeftY, 2))
					continue;
				Tile tl = Framing.GetTileSafely(westCandidateTopLeftX, candTopLeftY);
				if (!tl.HasTile || tl.TileType != machineType)
					continue;
				if (tl.TileFrameY != 0 || MachinePlacementHelper.GetLocalFrameX(tl, widthTiles) != 0)
					continue;
				bool facingLeft = MachinePlacementHelper.IsFacingLeft(tl, widthTiles);
				if (!facingLeft && portX == westCandidateTopLeftX - 1)
				{
					topLeft = new Point16(westCandidateTopLeftX, candTopLeftY);
					return true;
				}
			}

			int eastCandidateTopLeftX = portX - widthTiles;
			for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
			{
				int candTopLeftY = portY - localY;
				if (!WorldGen.InWorld(eastCandidateTopLeftX, candTopLeftY, 2))
					continue;
				Tile tl = Framing.GetTileSafely(eastCandidateTopLeftX, candTopLeftY);
				if (!tl.HasTile || tl.TileType != machineType)
					continue;
				if (tl.TileFrameY != 0 || MachinePlacementHelper.GetLocalFrameX(tl, widthTiles) != 0)
					continue;
				bool facingLeft = MachinePlacementHelper.IsFacingLeft(tl, widthTiles);
				if (facingLeft && portX == eastCandidateTopLeftX + widthTiles)
				{
					topLeft = new Point16(eastCandidateTopLeftX, candTopLeftY);
					return true;
				}
			}
			return false;
		}

		private static void TryInsertPlanter(PlanterTE planter, Item item)
		{
			var recipe = PlanterTE.FindRecipe(item.type);
			if (recipe == null) return;
			planter.SeedInput ??= new Item();
			TryInsertStack(planter.SeedInput, item);
		}

		private static void TryInsertHarvester(SeedHarvesterTE harvester, Item item)
		{
			var recipe = SeedHarvesterTE.FindRecipe(item.type);
			if (recipe == null) return;
			harvester.Input ??= new Item();
			TryInsertStack(harvester.Input, item);
		}

		private static void TryInsertRefinery(RefineryTE refinery, Item item)
		{
			var recipe = RefineryTE.FindRecipe(item.type);
			if (recipe == null) return;
			refinery.Input ??= new Item();
			TryInsertStack(refinery.Input, item);
		}

		private static void TryInsertShaper(ShaperTE shaper, Item item)
		{
			var recipe = ShaperTE.FindRecipe(item.type);
			if (recipe == null && item.type != ItemID.Bottle) return;
			shaper.Input ??= new Item();
			TryInsertStack(shaper.Input, item);
		}

		private static void TryInsertBottler(BottlerTE bottler, Item item)
		{
			if (item == null || item.IsAir) return;
			bottler.Input ??= new Item();
			bottler.AdditiveInput ??= new Item();
			int artificialLens = ModContent.ItemType<global::EndfieldIndustry.Items.ArtificialLensItem>();
			if (item.type == artificialLens)
			{
				TryInsertStack(bottler.AdditiveInput, item);
				return;
			}
			if (item.type == ItemID.Bottle || item.type == ItemID.BottledWater)
				TryInsertStack(bottler.Input, item);
		}

		private static void TryInsertStack(Item dest, Item src)
		{
			if (src == null || src.IsAir || src.stack <= 0)
				return;

			if (dest.IsAir)
			{
				dest.SetDefaults(src.type);
				dest.stack = 0;
			}
			if (dest.type != src.type)
				return;

			int can = dest.maxStack - dest.stack;
			if (can <= 0)
				return;

			int move = src.stack;
			if (move > can)
				move = can;
			dest.stack += move;
			src.stack -= move;
			if (src.stack <= 0)
				src.TurnToAir();
		}

		private static void TryEjectFromMachines()
		{
			foreach (TileEntity te in TileEntity.ByPosition.Values)
			{
				if (te is PlanterTE planter) TryEjectPlanter(planter);
				else if (te is SeedHarvesterTE harvester) TryEjectHarvester(harvester);
				else if (te is HydroponicBoxTE hydro) TryEjectSingleOutputMachine(hydro.Position, hydro.Output, 5, 3, ModContent.TileType<global::EndfieldIndustry.Tiles.HydroponicBoxTile>());
				else if (te is RefineryTE refinery) TryEjectSingleOutputMachine(refinery.Position, refinery.Output, 5, 6, ModContent.TileType<global::EndfieldIndustry.Tiles.RefineryTile>());
				else if (te is ShaperTE shaper) TryEjectSingleOutputMachine(shaper.Position, shaper.Output, 5, 5, ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>());
				else if (te is BottlerTE bottler) TryEjectSingleOutputMachine(bottler.Position, bottler.Output, 9, 5, ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>());
			}
		}

		private static void TryEjectPlanter(PlanterTE planter)
		{
			if (planter.Output == null || planter.Output.IsAir || planter.Output.stack <= 0)
				return;

			Point16 topLeft = planter.Position;
			long key = PackTile(topLeft.X, topLeft.Y);
			uint now = (uint)Main.GameUpdateCount;
			if (_lastEjectTick.TryGetValue(key, out uint last) && now - last < EjectCooldownTicks)
				return;
			int planterTile = ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>();
			if (!IsNetworkConnectedAndOriented(topLeft.X, topLeft.Y, widthTiles: 7, heightTiles: 6, planterTile))
				return;

			if (TryGetFirstOutputPortBelt(topLeft.X, topLeft.Y, widthTiles: 7, heightTiles: 6, planterTile, out Point16 outBelt))
			{
				SpawnFromOutputPort(outBelt, planter.Output, takeCount: 1);
				_lastEjectTick[key] = now;
			}
		}

		private static void TryEjectHarvester(SeedHarvesterTE harvester)
		{
			if (harvester.Output == null || harvester.Output.IsAir || harvester.Output.stack <= 0)
				return;

			Point16 topLeft = harvester.Position;
			long key = PackTile(topLeft.X, topLeft.Y);
			uint now = (uint)Main.GameUpdateCount;
			if (_lastEjectTick.TryGetValue(key, out uint last) && now - last < EjectCooldownTicks)
				return;
			int harvesterTile = ModContent.TileType<global::EndfieldIndustry.Tiles.SeedHarvesterTile>();
			if (!IsNetworkConnectedAndOriented(topLeft.X, topLeft.Y, widthTiles: 7, heightTiles: 4, harvesterTile))
				return;

			if (TryGetFirstOutputPortBelt(topLeft.X, topLeft.Y, widthTiles: 7, heightTiles: 4, harvesterTile, out Point16 outBelt))
			{
				SpawnFromOutputPort(outBelt, harvester.Output, takeCount: 1);
				_lastEjectTick[key] = now;
			}
		}

		private static void TryEjectSingleOutputMachine(Point16 topLeft, Item output, int widthTiles, int heightTiles, int machineTileType)
		{
			if (output == null || output.IsAir || output.stack <= 0)
				return;

			long key = PackTile(topLeft.X, topLeft.Y);
			uint now = (uint)Main.GameUpdateCount;
			if (_lastEjectTick.TryGetValue(key, out uint last) && now - last < EjectCooldownTicks)
				return;
			if (!IsNetworkConnectedAndOriented(topLeft.X, topLeft.Y, widthTiles, heightTiles, machineTileType))
				return;

			if (TryGetFirstOutputPortBelt(topLeft.X, topLeft.Y, widthTiles, heightTiles, machineTileType, out Point16 outBelt))
			{
				SpawnFromOutputPort(outBelt, output, takeCount: 1);
				_lastEjectTick[key] = now;
			}
		}

		private static bool IsNetworkConnectedAndOriented(int topLeftX, int topLeftY, int widthTiles, int heightTiles, int machineTileType)
		{
			if (!TryGetFirstOutputPortBelt(topLeftX, topLeftY, widthTiles, heightTiles, machineTileType, out Point16 outBelt))
				return false;

			HashSet<long> targetInputs = GatherAllInputPortBelts();
			if (targetInputs.Count == 0)
				return false;

			// 输出端口不要把“自己机器的输入端口”算作目标，否则单机也会判定为连通。
			foreach (Point16 selfIn in EnumerateInputPortBelts(topLeftX, topLeftY, widthTiles, heightTiles, machineTileType))
				targetInputs.Remove(PackTile(selfIn.X, selfIn.Y));

			// 连通后自动重定向：把整个连通网络的箭头统一成“朝向任意入货口”。
			long key = PackTile(topLeftX, topLeftY);
			uint now = (uint)Main.GameUpdateCount;
			if (!_lastOrientUpdate.TryGetValue(key, out uint last) || now - last >= OrientCooldownTicks)
			{
				if (!NormalizeComponentTowardsInputs(outBelt.X, outBelt.Y, targetInputs))
					return false;
				_lastOrientUpdate[key] = now;
			}

			return true;
		}

		private static long PackTile(int x, int y) => ((long)x & 0xFFFFFFFFL) | ((long)y << 32);

		private static bool NormalizeComponentTowardsInputs(int startX, int startY, HashSet<long> targets)
		{
			// 1) BFS to collect connected component tiles.
			List<Point> component = new List<Point>();
			Queue<Point> q = new Queue<Point>();
			HashSet<long> visited = new HashSet<long>();
			long startKey = PackTile(startX, startY);
			q.Enqueue(new Point(startX, startY));
			visited.Add(startKey);

			const int maxNodes = 8192;
			int nodes = 0;
			while (q.Count > 0)
			{
				Point p = q.Dequeue();
				component.Add(p);
				nodes++;
				if (nodes > maxNodes)
					break;

				Point[] neigh = new[]
				{
					new Point(p.X, p.Y - 1),
					new Point(p.X + 1, p.Y),
					new Point(p.X, p.Y + 1),
					new Point(p.X - 1, p.Y),
				};
				for (int i = 0; i < neigh.Length; i++)
				{
					Point n = neigh[i];
					if (!WorldGen.InWorld(n.X, n.Y, 2))
						continue;
					long nk = PackTile(n.X, n.Y);
					if (visited.Contains(nk))
						continue;
					if (!ConveyorLayerSystem.Has(n.X, n.Y))
						continue;
					visited.Add(nk);
					q.Enqueue(n);
				}
			}

			// 2) Identify which targets are inside this component.
			Queue<Point> dq = new Queue<Point>();
			Dictionary<long, int> dist = new Dictionary<long, int>();
			HashSet<long> compSet = visited;
			foreach (Point p in component)
			{
				long k = PackTile(p.X, p.Y);
				if (targets.Contains(k))
				{
					dist[k] = 0;
					dq.Enqueue(p);
				}
			}
			if (dq.Count == 0)
				return false;

			// 3) Multi-source BFS distances from all input-port belts.
			while (dq.Count > 0)
			{
				Point p = dq.Dequeue();
				int d = dist[PackTile(p.X, p.Y)];
				Point[] neigh = new[]
				{
					new Point(p.X, p.Y - 1),
					new Point(p.X + 1, p.Y),
					new Point(p.X, p.Y + 1),
					new Point(p.X - 1, p.Y),
				};
				for (int i = 0; i < neigh.Length; i++)
				{
					Point n = neigh[i];
					long nk = PackTile(n.X, n.Y);
					if (!compSet.Contains(nk))
						continue;
					if (dist.ContainsKey(nk))
						continue;
					dist[nk] = d + 1;
					dq.Enqueue(n);
				}
			}

			// 4) Apply directions: each tile points to a neighbor with smaller distance.
			for (int i = 0; i < component.Count; i++)
			{
				Point p = component[i];
				long pk = PackTile(p.X, p.Y);
				if (_manualLocked.Contains(pk))
					continue;
				if (!dist.TryGetValue(pk, out int d))
					continue;

				int dir = -1;
				// Input-port belts should always point into the machine body (right).
				if (targets.Contains(pk))
				{
					if (!TryGetProtocolStorageInwardDirFromPortBelt(p.X, p.Y, out dir))
						dir = ConveyorLayerSystem.InferPlacementDir(p.X, p.Y, 1);
				}
				else
				{
					// deterministic priority: E,W,S,N
					Point[] neigh = new[]
					{
						new Point(p.X + 1, p.Y),
						new Point(p.X - 1, p.Y),
						new Point(p.X, p.Y + 1),
						new Point(p.X, p.Y - 1),
					};
					int[] ndir = new[] { 3, 2, 1, 0 };
					for (int k = 0; k < neigh.Length; k++)
					{
						long nk = PackTile(neigh[k].X, neigh[k].Y);
						if (!dist.TryGetValue(nk, out int nd))
							continue;
						if (nd < d)
						{
							dir = ndir[k];
							break;
						}
					}
				}

				if (dir < 0)
					continue;
				SetConveyorDir(p.X, p.Y, dir);
			}

			return true;
		}

		private static void SetConveyorDir(int x, int y, int dir)
		{
			if (!ConveyorLayerSystem.Has(x, y))
				return;
			ConveyorLayerSystem.SetDir(x, y, dir);
		}

		private static HashSet<long> GatherAllInputPortBelts()
		{
			HashSet<long> targets = new HashSet<long>();
			int planterTile = ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>();
			int harvesterTile = ModContent.TileType<global::EndfieldIndustry.Tiles.SeedHarvesterTile>();
			int refineryTile = ModContent.TileType<global::EndfieldIndustry.Tiles.RefineryTile>();
			int shaperTile = ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>();
			int bottlerTile = ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>();
			foreach (TileEntity te in TileEntity.ByPosition.Values)
			{
				if (te is PlanterTE planter)
				{
					foreach (Point16 p in EnumerateInputPortBelts(planter.Position.X, planter.Position.Y, 7, 6, planterTile)) targets.Add(PackTile(p.X, p.Y));
				}
				else if (te is SeedHarvesterTE harvester)
				{
					foreach (Point16 p in EnumerateInputPortBelts(harvester.Position.X, harvester.Position.Y, 7, 4, harvesterTile)) targets.Add(PackTile(p.X, p.Y));
				}
				else if (te is RefineryTE refinery)
				{
					foreach (Point16 p in EnumerateInputPortBelts(refinery.Position.X, refinery.Position.Y, 5, 6, refineryTile)) targets.Add(PackTile(p.X, p.Y));
				}
				else if (te is ShaperTE shaper)
				{
					foreach (Point16 p in EnumerateInputPortBelts(shaper.Position.X, shaper.Position.Y, 5, 5, shaperTile)) targets.Add(PackTile(p.X, p.Y));
				}
				else if (te is BottlerTE bottler)
				{
					foreach (Point16 p in EnumerateInputPortBelts(bottler.Position.X, bottler.Position.Y, 9, 5, bottlerTile)) targets.Add(PackTile(p.X, p.Y));
				}
			}

			foreach (Point16 p in EnumerateProtocolStorageInputPortBelts())
				targets.Add(PackTile(p.X, p.Y));

			return targets;
		}

		private static IEnumerable<Point16> EnumerateProtocolStorageInputPortBelts()
		{
			int protocolType = ModContent.TileType<global::EndfieldIndustry.Tiles.ProtocolStorageChestTile>();
			const int widthTiles = 7;
			const int heightTiles = 7;
			int bottomLocalStart = heightTiles - 3;
			int bottomLocalEnd = heightTiles - 1;

			for (int x = 5; x < Main.maxTilesX - 5; x++)
			{
				for (int y = 5; y < Main.maxTilesY - 5; y++)
				{
					Tile t = Framing.GetTileSafely(x, y);
					if (!t.HasTile || t.TileType != protocolType)
						continue;
					if (t.TileFrameY != 0 || MachinePlacementHelper.GetLocalFrameX(t, widthTiles) != 0)
						continue;

					// Protocol storage has ports on BOTH sides, spanning the bottom 3 tiles.
					for (int localY = bottomLocalStart; localY <= bottomLocalEnd; localY++)
					{
						int by = y + localY;
						int leftBx = x - 1;
						int rightBx = x + widthTiles;
						if (WorldGen.InWorld(leftBx, by, 2) && ConveyorLayerSystem.Has(leftBx, by))
							yield return new Point16(leftBx, by);
						if (WorldGen.InWorld(rightBx, by, 2) && ConveyorLayerSystem.Has(rightBx, by))
							yield return new Point16(rightBx, by);
					}
				}
			}
		}

		private static IEnumerable<Point16> EnumerateInputPortBelts(int topLeftX, int topLeftY, int widthTiles, int heightTiles, int machineTileType)
		{
			bool facingLeft = MachinePlacementHelper.IsFacingLeft(machineTileType, topLeftX, topLeftY, widthTiles);
			int x = facingLeft ? topLeftX + widthTiles : topLeftX - 1;
			int bottomY = topLeftY + heightTiles - 1;
			for (int y = bottomY - 2; y <= bottomY; y++)
			{
				if (!WorldGen.InWorld(x, y, 2))
					continue;
				if (ConveyorLayerSystem.Has(x, y))
					yield return new Point16(x, y);
			}
		}

		private static bool TryGetFirstOutputPortBelt(int topLeftX, int topLeftY, int widthTiles, int heightTiles, int machineTileType, out Point16 outBelt)
		{
			bool facingLeft = MachinePlacementHelper.IsFacingLeft(machineTileType, topLeftX, topLeftY, widthTiles);
			int x = facingLeft ? topLeftX - 1 : topLeftX + widthTiles;
			int bottomY = topLeftY + heightTiles - 1;
			for (int y = bottomY - 2; y <= bottomY; y++)
			{
				if (!WorldGen.InWorld(x, y, 2))
					continue;
				if (ConveyorLayerSystem.Has(x, y))
				{
					outBelt = new Point16(x, y);
					return true;
				}
			}
			outBelt = Point16.Zero;
			return false;
		}

		private static void SpawnFromOutputPort(Point16 portTile, Item output, int takeCount)
		{
			if (output == null || output.IsAir || output.stack <= 0)
				return;
			if (takeCount <= 0)
				return;

			int move = takeCount;
			if (move > output.stack)
				move = output.stack;

			var src = new EntitySource_TileInteraction(null, portTile.X, portTile.Y);
			Vector2 world = new Vector2((portTile.X + 0.5f) * 16f, (portTile.Y + 0.5f) * 16f);
			int idx = Item.NewItem(src, world, output.type, move);
			if (idx >= 0 && idx < Main.maxItems)
			{
				Main.item[idx].velocity = Vector2.Zero;
				Main.item[idx].GetGlobalItem<global::EndfieldIndustry.Items.MachineOutputCarryTagGlobalItem>().FromMachineOutput = true;
			}

			output.stack -= move;
			if (output.stack <= 0)
				output.TurnToAir();
		}
	}
}
