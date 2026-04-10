using Terraria;
using Terraria.ModLoader;

namespace EndfieldIndustry.Items
{
	public class MachineOutputCarryTagGlobalItem : GlobalItem
	{
		public override bool InstancePerEntity => true;
		public bool FromMachineOutput;

		public override GlobalItem Clone(Item item, Item itemClone)
		{
			return new MachineOutputCarryTagGlobalItem
			{
				FromMachineOutput = FromMachineOutput,
			};
		}
	}
}
