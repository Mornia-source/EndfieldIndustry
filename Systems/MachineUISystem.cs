using System.IO;

using Microsoft.Xna.Framework;

using Microsoft.Xna.Framework.Graphics;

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

	public class MachineUISystem : ModSystem

	{

		internal static UserInterface MachineInterface;

		internal static MachineUIState MachineState;

		internal static UserInterface RecipeInterface;

		internal static RecipeListUIState RecipeState;

		internal static UserInterface HydroponicInterface;

		internal static HydroponicBoxUIState HydroponicState;

		internal static UserInterface FishSelectorInterface;

		internal static FishSelectorUIState FishSelectorState;



		internal static Point16 OpenTopLeft;

		internal static MachineKind OpenKind;

		internal static Point16 OpenHydroTopLeft;



		public override void Load()

		{

			if (Main.dedServ) return;

			MachineInterface = new UserInterface();

			MachineState = new MachineUIState();

			MachineState.Activate();

			RecipeInterface = new UserInterface();

			RecipeState = new RecipeListUIState();

			RecipeState.Activate();

			HydroponicInterface = new UserInterface();

			HydroponicState = new HydroponicBoxUIState();

			HydroponicState.Activate();

			FishSelectorInterface = new UserInterface();

			FishSelectorState = new FishSelectorUIState();

			FishSelectorState.Activate();

		}



		public override void Unload()

		{

			MachineInterface = null; MachineState = null;

			RecipeInterface = null; RecipeState = null;

			HydroponicInterface = null; HydroponicState = null;

			FishSelectorInterface = null; FishSelectorState = null;

		}



		public override void UpdateUI(GameTime gameTime)

		{

			if (MachineInterface?.CurrentState != null)

			{

				MachineInterface.Update(gameTime);

				if (!IsStillValid()) Close();

			}

			if (HydroponicInterface?.CurrentState != null)

			{

				HydroponicInterface.Update(gameTime);

				if (!IsHydroponicValid()) CloseHydroponicBox();

			}

			if (FishSelectorInterface?.CurrentState != null)

			{

				FishSelectorInterface.Update(gameTime);

			}

			if (RecipeInterface?.CurrentState != null)

			{

				RecipeInterface.Update(gameTime);

			}

		}



		public override void ModifyInterfaceLayers(System.Collections.Generic.List<GameInterfaceLayer> layers)

		{

			int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Inventory"));

			if (inventoryIndex == -1) return;

			layers.Insert(inventoryIndex, new LegacyGameInterfaceLayer(

				"EndfieldIndustry: Machine UI",

				delegate

				{

					if (MachineInterface?.CurrentState != null) MachineInterface.Draw(Main.spriteBatch, new GameTime());

					if (HydroponicInterface?.CurrentState != null) HydroponicInterface.Draw(Main.spriteBatch, new GameTime());

					if (RecipeInterface?.CurrentState != null) RecipeInterface.Draw(Main.spriteBatch, new GameTime());

					if (FishSelectorInterface?.CurrentState != null) FishSelectorInterface.Draw(Main.spriteBatch, new GameTime());

					return true;

				},

				InterfaceScaleType.UI));

		}



		public static void Open(MachineKind kind, Point16 topLeft)

		{

			OpenKind = kind;

			OpenTopLeft = topLeft;

			if (MachineInterface == null || MachineState == null) return;

			ModTileEntity te = TryGetTE(kind, topLeft);

			if (te == null && Main.netMode != NetmodeID.MultiplayerClient)

			{

				switch (kind)

				{

					case MachineKind.SeedHarvester: ModContent.GetInstance<SeedHarvesterTE>().Place(topLeft.X, topLeft.Y); break;

					case MachineKind.Planter: ModContent.GetInstance<PlanterTE>().Place(topLeft.X, topLeft.Y); break;

					case MachineKind.Refinery: ModContent.GetInstance<RefineryTE>().Place(topLeft.X, topLeft.Y); break;

					case MachineKind.Shaper: ModContent.GetInstance<ShaperTE>().Place(topLeft.X, topLeft.Y); break;

					case MachineKind.Bottler: ModContent.GetInstance<BottlerTE>().Place(topLeft.X, topLeft.Y); break;

				}

				te = TryGetTE(kind, topLeft);

			}

			if (te == null) return;

			MachineState.SetTarget(kind, te);

			MachineInterface.SetState(MachineState);

		}



		public static void OpenFishSelector(HydroponicBoxTE te)

		{

			if (FishSelectorInterface == null || FishSelectorState == null || te == null) return;

			FishSelectorState.SetTarget(te);

			FishSelectorInterface.SetState(FishSelectorState);

		}



		public static void CloseFishSelector() => FishSelectorInterface?.SetState(null);



		public static void OpenHydroponicBox(Point16 topLeft)

		{

			OpenHydroTopLeft = topLeft;

			if (HydroponicInterface == null || HydroponicState == null) return;

			if (!TileEntity.ByPosition.TryGetValue(topLeft, out var te))

			{

				if (Main.netMode != NetmodeID.MultiplayerClient)

					ModContent.GetInstance<HydroponicBoxTE>().Place(topLeft.X, topLeft.Y);

				if (!TileEntity.ByPosition.TryGetValue(topLeft, out te)) return;

			}

			if (te is not HydroponicBoxTE hte) return;

			HydroponicState.SetTarget(hte);

			HydroponicInterface.SetState(HydroponicState);

		}



		public static void OpenRecipeList(MachineKind kind)

		{

			if (RecipeInterface == null || RecipeState == null) return;

			RecipeState.SetKind(kind);

			RecipeInterface.SetState(RecipeState);

		}



		public static void CloseRecipeList() => RecipeInterface?.SetState(null);

		public static void Close() { CloseRecipeList(); MachineInterface?.SetState(null); }

		public static void CloseHydroponicBox() { HydroponicInterface?.SetState(null); }



		private static bool IsStillValid()

		{

			Player p = Main.LocalPlayer;

			if (p == null || !p.active || p.dead) return false;

			Vector2 world = new Vector2((OpenTopLeft.X + 0.5f) * 16f, (OpenTopLeft.Y + 0.5f) * 16f);

			if (Vector2.Distance(p.Center, world) > 9f * 16f) return false;

			return TryGetTE(OpenKind, OpenTopLeft) != null;

		}



		private static bool IsHydroponicValid()

		{

			Player p = Main.LocalPlayer;

			if (p == null || !p.active || p.dead) return false;

			Vector2 world = new Vector2((OpenHydroTopLeft.X + 2.5f) * 16f, (OpenHydroTopLeft.Y + 1.5f) * 16f);

			if (Vector2.Distance(p.Center, world) > 9f * 16f) return false;

			return TileEntity.ByPosition.TryGetValue(OpenHydroTopLeft, out var te) && te is HydroponicBoxTE;

		}



		private static ModTileEntity TryGetTE(MachineKind kind, Point16 topLeft)

		{

			if (!TileEntity.ByPosition.TryGetValue(topLeft, out var te)) return null;

			return kind switch

			{

				MachineKind.SeedHarvester => te as SeedHarvesterTE,

				MachineKind.Planter => te as PlanterTE,

				MachineKind.Refinery => te as RefineryTE,

				MachineKind.Shaper => te as ShaperTE,

				MachineKind.Bottler => te as BottlerTE,

				_ => null,

			};

		}



		internal static void NotifyHydroModeChanged(MachineKind kind, bool enabled)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient) return;
			ModPacket p = ModContent.GetInstance<EndfieldIndustry>().GetPacket();
			p.Write((byte)EndfieldIndustry.PacketType.MachineSetHydroMode);
			p.Write((byte)kind);
			p.Write((short)OpenTopLeft.X);
			p.Write((short)OpenTopLeft.Y);
			p.Write((byte)(enabled ? 1 : 0));
			p.Send();
		}

		internal static void NotifySlotChanged(MachineKind kind, int slot, Item item)

		{

			if (Main.netMode != NetmodeID.MultiplayerClient) return;

			ModPacket p = ModContent.GetInstance<EndfieldIndustry>().GetPacket();

			p.Write((byte)EndfieldIndustry.PacketType.MachineSetSlot);

			p.Write((byte)kind);

			p.Write((short)OpenTopLeft.X);

			p.Write((short)OpenTopLeft.Y);

			p.Write((byte)slot);

			Terraria.ModLoader.IO.ItemIO.Send(item, p, writeStack: true, writeFavorite: false);

			p.Send();

		}



		internal static void HandleMachineSetHydroMode(BinaryReader reader, int whoAmI)
		{
			MachineKind kind = (MachineKind)reader.ReadByte();
			short x = reader.ReadInt16();
			short y = reader.ReadInt16();
			bool enabled = reader.ReadByte() != 0;
			Point16 pos = new Point16(x, y);
			if (!TileEntity.ByPosition.TryGetValue(pos, out var te)) return;

			if (kind == MachineKind.Planter && te is PlanterTE pte)
				pte.HydroModeEnabled = enabled;
			else if (kind == MachineKind.Bottler && te is BottlerTE bte)
				bte.HydroModeEnabled = enabled;
			else
				return;

			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, number: te.ID);
		}

		internal static void HandleMachineSetSlot(BinaryReader reader, int whoAmI)

		{

			MachineKind kind = (MachineKind)reader.ReadByte();

			short x = reader.ReadInt16();

			short y = reader.ReadInt16();

			byte slot = reader.ReadByte();

			Item item = Terraria.ModLoader.IO.ItemIO.Receive(reader, readStack: true, readFavorite: false);

			Point16 pos = new Point16(x, y);

			if (!TileEntity.ByPosition.TryGetValue(pos, out var te)) return;

			if (kind == MachineKind.SeedHarvester && te is SeedHarvesterTE s)

			{

				if (slot == 0) s.Input = item; else if (slot == 1) s.Output = item;

			}

			else if (kind == MachineKind.Planter && te is PlanterTE pte)

			{

				if (pte.HydroModeEnabled)
				{
					if (slot == 0) pte.InputTop = item; else if (slot == 1) pte.SeedInput = item; else if (slot == 2) pte.Output = item;
				}
				else
				{
					if (slot == 0) pte.SeedInput = item; else if (slot == 1) pte.Output = item;
				}

			}

			else if (kind == MachineKind.Refinery && te is RefineryTE rte)

			{

				if (slot == 0) rte.Input = item; else if (slot == 1) rte.Output = item;

			}

			else if (kind == MachineKind.Shaper && te is ShaperTE ste)

			{

				if (slot == 0) ste.Input = item; else if (slot == 1) ste.Output = item;

			}

			else if (kind == MachineKind.Bottler && te is BottlerTE bte)

			{

				if (slot == 0) bte.AdditiveInput = item; else if (slot == 1) bte.Input = item; else if (slot == 2) bte.Output = item;

			}

			if (Main.netMode == NetmodeID.Server)

				NetMessage.SendData(MessageID.TileEntitySharing, number: te.ID);

		}

	}

}

