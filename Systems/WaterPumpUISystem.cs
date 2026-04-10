using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.UI;
using EndfieldIndustry.UI;

namespace EndfieldIndustry.Systems
{
	public class WaterPumpUISystem : ModSystem
	{
		internal static UserInterface PumpInterface;
		internal static WaterPumpUIState PumpState;
		internal static Point16 OpenTopLeft;

		public override void Load()
		{
			if (Main.dedServ) return;
			PumpInterface = new UserInterface();
			PumpState = new WaterPumpUIState();
			PumpState.Activate();
		}

		public override void Unload()
		{
			PumpInterface = null;
			PumpState = null;
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (PumpInterface?.CurrentState != null)
			{
				PumpInterface.Update(gameTime);
				if (!IsStillValid())
					Close();
			}
		}

		public override void ModifyInterfaceLayers(System.Collections.Generic.List<GameInterfaceLayer> layers)
		{
			int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Inventory"));
			if (inventoryIndex == -1) return;
			layers.Insert(inventoryIndex, new LegacyGameInterfaceLayer(
				"EndfieldIndustry: Water Pump UI",
				delegate
				{
					if (PumpInterface?.CurrentState != null)
						PumpInterface.Draw(Main.spriteBatch, new GameTime());
					return true;
				},
				InterfaceScaleType.UI));
		}

		public static void Open(Point16 topLeft)
		{
			OpenTopLeft = topLeft;
			if (PumpInterface == null || PumpState == null)
				return;
			PumpState.SetTarget(topLeft);
			PumpInterface.SetState(PumpState);
		}

		public static void Close() => PumpInterface?.SetState(null);

		private static bool IsStillValid()
		{
			Player p = Main.LocalPlayer;
			if (p == null || !p.active || p.dead)
				return false;
			Vector2 world = new Vector2((OpenTopLeft.X + 3f) * 16f, (OpenTopLeft.Y + 3.5f) * 16f);
			if (Vector2.Distance(p.Center, world) > 12f * 16f)
				return false;

			int tileType = ModContent.TileType<Tiles.WaterPumpTile>();
			Tile t = Framing.GetTileSafely(OpenTopLeft.X, OpenTopLeft.Y);
			return t.HasTile && t.TileType == tileType;
		}
	}
}
