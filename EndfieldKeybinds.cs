using Terraria.ModLoader;

namespace EndfieldIndustry
{
	public class EndfieldKeybinds : ModSystem
	{
		public static ModKeybind StartPower { get; private set; }
		public static ModKeybind StopPower { get; private set; }
		public static ModKeybind RotateJunction { get; private set; }

		public override void Load()
		{
			StartPower = KeybindLoader.RegisterKeybind(Mod, "Start Power", "F");
			StopPower = KeybindLoader.RegisterKeybind(Mod, "Stop Power", "Escape");
			RotateJunction = KeybindLoader.RegisterKeybind(Mod, "Rotate Junction", "R");
		}

		public override void Unload()
		{
			StartPower = null;
			StopPower = null;
			RotateJunction = null;
		}
	}
}
