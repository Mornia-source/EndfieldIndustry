using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using EndfieldIndustry.TileEntities;
using EndfieldIndustry.UI;

namespace EndfieldIndustry.Systems
{
	public class CoreStorageUISystem : ModSystem
	{
		internal static UserInterface StorageInterface;
		internal static CoreStorageUIState StorageState;

		internal static Point16 OpenTopLeft;

		public override void Load()
		{
			if (Main.dedServ)
				return;
			StorageInterface = new UserInterface();
			StorageState = new CoreStorageUIState();
			StorageState.Activate();
		}

		public override void Unload()
		{
			StorageInterface = null;
			StorageState = null;
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (StorageInterface?.CurrentState != null)
			{
				if (!IsStillValid())
					Close();
				StorageInterface.Update(gameTime);
			}
		}

		public override void ModifyInterfaceLayers(System.Collections.Generic.List<GameInterfaceLayer> layers)
		{
			int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Inventory"));
			if (inventoryIndex == -1)
				return;

			layers.Insert(inventoryIndex, new LegacyGameInterfaceLayer(
				"EndfieldIndustry: Core Storage UI",
				delegate
				{
					if (StorageInterface?.CurrentState != null)
						StorageInterface.Draw(Main.spriteBatch, new GameTime());
					return true;
				},
				InterfaceScaleType.UI));
		}

		public static void Open(Point16 topLeft)
		{
			OpenTopLeft = topLeft;
			if (StorageInterface == null || StorageState == null)
				return;

			ModTileEntity te = TryGetTE(topLeft);
			if (te == null && Main.netMode != NetmodeID.MultiplayerClient)
			{
				ModContent.GetInstance<IntegratedCoreTE>().Place(topLeft.X, topLeft.Y);
				te = TryGetTE(topLeft);
			}
			if (te is not IntegratedCoreTE core)
				return;

			StorageState.SetTarget(core);
			StorageInterface.SetState(StorageState);
		}

		public static void Close()
		{
			StorageInterface?.SetState(null);
		}

		private static bool IsStillValid()
		{
			Player p = Main.LocalPlayer;
			if (p == null || !p.active || p.dead)
				return false;
			Vector2 world = EndfieldPowerSystem.GetIntegratedCoreInteractWorld(new Point(OpenTopLeft.X, OpenTopLeft.Y));
			if (Vector2.Distance(p.Center, world) > 12f * 16f)
				return false;
			return TryGetTE(OpenTopLeft) != null;
		}

		private static ModTileEntity TryGetTE(Point16 topLeft)
		{
			if (!TileEntity.ByPosition.TryGetValue(topLeft, out var te))
				return null;
			return te as IntegratedCoreTE;
		}

		internal static void NotifySlotChanged(int slot, Item item)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				return;

			ModPacket p = ModContent.GetInstance<EndfieldIndustry>().GetPacket();
			p.Write((byte)EndfieldIndustry.PacketType.CoreStorageSetSlot);
			p.Write((short)OpenTopLeft.X);
			p.Write((short)OpenTopLeft.Y);
			p.Write((byte)slot);
			Terraria.ModLoader.IO.ItemIO.Send(item, p, writeStack: true, writeFavorite: false);
			p.Send();
		}

		internal static void HandleCoreStorageSetSlot(BinaryReader reader, int whoAmI)
		{
			short x = reader.ReadInt16();
			short y = reader.ReadInt16();
			byte slot = reader.ReadByte();
			Item item = Terraria.ModLoader.IO.ItemIO.Receive(reader, readStack: true, readFavorite: false);

			Point16 pos = new Point16(x, y);
			if (!TileEntity.ByPosition.TryGetValue(pos, out var te))
				return;
			if (te is not IntegratedCoreTE core)
				return;
			if (slot >= IntegratedCoreTE.Slots)
				return;

			core.Items[slot] = item;

			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, number: te.ID);
		}
	}
}
