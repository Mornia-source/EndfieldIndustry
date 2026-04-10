using Terraria.ModLoader;

namespace EndfieldIndustry.TileEntities
{
	/// <summary>
	/// Describes a single input->output recipe for a machine.
	/// </summary>
	public readonly struct MachineRecipe
	{
		public readonly int InputType;
		public readonly int InputCount;
		public readonly int OutputType;
		public readonly int OutputCount;

		public MachineRecipe(int inputType, int outputType, int outputCount = 1)
			: this(inputType, 1, outputType, outputCount)
		{
		}

		public MachineRecipe(int inputType, int inputCount, int outputType, int outputCount)
		{
			InputType = inputType;
			InputCount = inputCount;
			OutputType = outputType;
			OutputCount = outputCount;
		}
	}
}
