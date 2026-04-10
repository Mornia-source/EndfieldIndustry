using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace EndfieldIndustry.Systems
{
	public class ConveyorJunctionLayerSystem : ModSystem
	{
		private enum JunctionKind : byte
		{
			None = 0,
			Tee = 1,
			Cross = 2,
		}

		// packed byte: kind (0..3) in bits [0..1], rot (0..3) in bits [2..3]
		private static readonly Dictionary<long, byte> _junctionByTile = new Dictionary<long, byte>();

		public static bool Has(int x, int y) => _junctionByTile.ContainsKey(Pack(x, y));

		public static bool TryGet(int x, int y, out bool isTee, out bool isCross, out int rot)
		{
			isTee = false;
			isCross = false;
			rot = 0;
			if (!_junctionByTile.TryGetValue(Pack(x, y), out byte v))
				return false;
			JunctionKind kind = (JunctionKind)(v & 0b11);
			rot = (v >> 2) & 0b11;
			isTee = kind == JunctionKind.Tee;
			isCross = kind == JunctionKind.Cross;
			return kind != JunctionKind.None;
		}

		public static bool HasTee(int x, int y)
		{
			if (!_junctionByTile.TryGetValue(Pack(x, y), out byte v))
				return false;
			return ((JunctionKind)(v & 0b11)) == JunctionKind.Tee;
		}

		public static bool HasCross(int x, int y)
		{
			if (!_junctionByTile.TryGetValue(Pack(x, y), out byte v))
				return false;
			return ((JunctionKind)(v & 0b11)) == JunctionKind.Cross;
		}

		public static bool TryGetTeeRotation(int x, int y, out int rot)
		{
			rot = 0;
			if (!_junctionByTile.TryGetValue(Pack(x, y), out byte v))
				return false;
			if (((JunctionKind)(v & 0b11)) != JunctionKind.Tee)
				return false;
			rot = (v >> 2) & 0b11;
			return true;
		}

		public static bool PlaceTeeAt(int x, int y, int rot)
		{
			if (!ConveyorLayerSystem.Has(x, y))
				return false;
			long key = Pack(x, y);
			if (_junctionByTile.ContainsKey(key))
				return false;
			rot &= 0b11;
			_junctionByTile[key] = (byte)((byte)JunctionKind.Tee | (rot << 2));
			return true;
		}

		public static bool PlaceCrossAt(int x, int y)
		{
			if (!ConveyorLayerSystem.Has(x, y))
				return false;
			long key = Pack(x, y);
			if (_junctionByTile.ContainsKey(key))
				return false;
			_junctionByTile[key] = (byte)JunctionKind.Cross;
			return true;
		}

		public static bool RotateTeeAt(int x, int y)
		{
			long key = Pack(x, y);
			if (!_junctionByTile.TryGetValue(key, out byte v))
				return false;
			if (((JunctionKind)(v & 0b11)) != JunctionKind.Tee)
				return false;
			int rot = ((v >> 2) & 0b11);
			rot = (rot + 1) & 0b11;
			_junctionByTile[key] = (byte)((byte)JunctionKind.Tee | (rot << 2));
			return true;
		}

		public static bool RemoveAt(int x, int y, out bool wasTee, out bool wasCross)
		{
			wasTee = false;
			wasCross = false;
			long key = Pack(x, y);
			if (!_junctionByTile.TryGetValue(key, out byte v))
				return false;
			JunctionKind kind = (JunctionKind)(v & 0b11);
			wasTee = kind == JunctionKind.Tee;
			wasCross = kind == JunctionKind.Cross;
			return _junctionByTile.Remove(key);
		}

		public override void ClearWorld()
		{
			_junctionByTile.Clear();
		}

		public override void SaveWorldData(TagCompound tag)
		{
			int n = _junctionByTile.Count;
			int[] xs = new int[n];
			int[] ys = new int[n];
			byte[] vs = new byte[n];
			int k = 0;
			foreach (var kv in _junctionByTile)
			{
				Unpack(kv.Key, out int x, out int y);
				xs[k] = x;
				ys[k] = y;
				vs[k] = kv.Value;
				k++;
			}
			tag["ConveyorJunctionLayer_X"] = xs;
			tag["ConveyorJunctionLayer_Y"] = ys;
			tag["ConveyorJunctionLayer_V"] = vs;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			_junctionByTile.Clear();
			if (!tag.ContainsKey("ConveyorJunctionLayer_X"))
				return;

			int[] xs = tag.GetIntArray("ConveyorJunctionLayer_X");
			int[] ys = tag.GetIntArray("ConveyorJunctionLayer_Y");
			byte[] vs = tag.GetByteArray("ConveyorJunctionLayer_V");
			int n = xs.Length;
			if (ys.Length < n) n = ys.Length;
			if (vs.Length < n) n = vs.Length;
			for (int i = 0; i < n; i++)
			{
				int x = xs[i];
				int y = ys[i];
				if (!WorldGen.InWorld(x, y, 2))
					continue;
				if (!ConveyorLayerSystem.Has(x, y))
					continue;
				byte v = vs[i];
				JunctionKind kind = (JunctionKind)(v & 0b11);
				if (kind == JunctionKind.None)
					continue;
				_junctionByTile[Pack(x, y)] = v;
			}
		}

		public static void SendPlaceTeePacketToServer(Mod mod, int x, int y, int rot)
		{
			ModPacket p = mod.GetPacket();
			p.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.ConveyorJunctionPlace);
			p.Write((byte)1);
			p.Write(x);
			p.Write(y);
			p.Write((byte)(rot & 0b11));
			p.Send();
		}

		public static void SendPlaceCrossPacketToServer(Mod mod, int x, int y)
		{
			ModPacket p = mod.GetPacket();
			p.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.ConveyorJunctionPlace);
			p.Write((byte)2);
			p.Write(x);
			p.Write(y);
			p.Write((byte)0);
			p.Send();
		}

		public static void SendRotateTeePacketToServer(Mod mod, int x, int y)
		{
			ModPacket p = mod.GetPacket();
			p.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.ConveyorJunctionRotate);
			p.Write(x);
			p.Write(y);
			p.Send();
		}

		public static void HandlePlacePacketServer(Mod mod, BinaryReader reader, int whoAmI)
		{
			byte kind = reader.ReadByte();
			int x = reader.ReadInt32();
			int y = reader.ReadInt32();
			int rot = reader.ReadByte();
			if (!WorldGen.InWorld(x, y, 2))
				return;
			if (!EndfieldPowerSystem.IndustrialMode)
				return;
			if (!ConveyorLayerSystem.Has(x, y))
				return;

			bool ok = false;
			if (kind == 1)
				ok = PlaceTeeAt(x, y, rot);
			else if (kind == 2)
				ok = PlaceCrossAt(x, y);
			if (!ok)
				return;

			Broadcast(mod, x, y, placed: true, kind: kind == 1 ? (byte)JunctionKind.Tee : (byte)JunctionKind.Cross, rot: (byte)(rot & 0b11), ignore: whoAmI);
		}

		public static void HandleRotatePacketServer(Mod mod, BinaryReader reader, int whoAmI)
		{
			int x = reader.ReadInt32();
			int y = reader.ReadInt32();
			if (!WorldGen.InWorld(x, y, 2))
				return;
			if (!EndfieldPowerSystem.IndustrialMode)
				return;

			if (!RotateTeeAt(x, y))
				return;
			TryGetTeeRotation(x, y, out int rot);
			Broadcast(mod, x, y, placed: true, kind: (byte)JunctionKind.Tee, rot: (byte)(rot & 0b11), ignore: whoAmI);
		}

		public static void HandleBroadcastClient(BinaryReader reader)
		{
			int x = reader.ReadInt32();
			int y = reader.ReadInt32();
			bool placed = reader.ReadByte() != 0;
			byte kind = reader.ReadByte();
			byte rot = reader.ReadByte();
			if (!WorldGen.InWorld(x, y, 2))
				return;
			long key = Pack(x, y);
			if (!placed)
			{
				_junctionByTile.Remove(key);
				return;
			}
			if (!ConveyorLayerSystem.Has(x, y))
				return;

			byte v = (byte)(((kind & 0b11)) | ((rot & 0b11) << 2));
			_junctionByTile[key] = v;
		}

		public static void BroadcastRemove(Mod mod, int x, int y, int ignore)
		{
			Broadcast(mod, x, y, placed: false, kind: 0, rot: 0, ignore: ignore);
		}

		private static void Broadcast(Mod mod, int x, int y, bool placed, byte kind, byte rot, int ignore)
		{
			ModPacket b = mod.GetPacket();
			b.Write((byte)global::EndfieldIndustry.EndfieldIndustry.PacketType.ConveyorJunctionBroadcast);
			b.Write(x);
			b.Write(y);
			b.Write((byte)(placed ? 1 : 0));
			b.Write((byte)(kind & 0b11));
			b.Write((byte)(rot & 0b11));
			b.Send(-1, ignore);
		}

		private static long Pack(int x, int y) => ((long)x & 0xFFFFFFFFL) | ((long)y << 32);
		private static void Unpack(long key, out int x, out int y)
		{
			x = (int)(key & 0xFFFFFFFFL);
			y = (int)(key >> 32);
		}
	}
}
