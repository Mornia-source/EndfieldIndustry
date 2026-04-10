using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using EndfieldIndustry.Items;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.Players
{
	public class ConveyorJunctionPlayer : ModPlayer
	{
		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (!EndfieldPowerSystem.IndustrialMode)
				return;

			bool pressedRotate = (EndfieldKeybinds.RotateJunction != null && EndfieldKeybinds.RotateJunction.JustPressed)
				|| (Main.keyState.IsKeyDown(Keys.R) && Main.oldKeyState.IsKeyUp(Keys.R));
			if (!pressedRotate)
				return;

			if (Player.HeldItem == null)
				return;
			if (Player.HeldItem.type != ModContent.ItemType<ConveyorTeeItem>())
				return;

			int i = Player.tileTargetX;
			int j = Player.tileTargetY;
			if (!WorldGen.InWorld(i, j, 2))
				return;
			if (!ConveyorJunctionLayerSystem.HasTee(i, j))
				return;

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ConveyorJunctionLayerSystem.SendRotateTeePacketToServer(ModContent.GetInstance<global::EndfieldIndustry.EndfieldIndustry>(), i, j);
				return;
			}

			ConveyorJunctionLayerSystem.RotateTeeAt(i, j);
		}
	}
}
