using Terraria.ModLoader.Config;

namespace EndfieldIndustry.Configs
{
	public class EndfieldClientConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		public bool IndustrialMode = true;
		public bool ShowPowerRange = false;
	}
}
