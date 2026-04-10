using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.TileEntities
{
	public class ShaperTE : ModTileEntity
	{
		public const int WidthTiles = 5;
		public const int HeightTiles = 5;
		public const int TicksPerCycle = 60 * 30;

		public Item Input = new Item();
		public Item Output = new Item();
		public int Progress;

		public static MachineRecipe[] Recipes { get; private set; }

		public static void InitRecipes()
		{
			Recipes = new[]
			{
				new MachineRecipe(ItemID.Glass, 1, ItemID.Bottle, 2),
				new MachineRecipe(ItemID.Lens, 1, ModContent.ItemType<global::EndfieldIndustry.Items.ArtificialLensItem>(), 1),
			};
		}

		public static MachineRecipe? FindRecipe(int itemType)
		{
			if (Recipes == null) return null;
			foreach (var r in Recipes)
				if (r.InputType == itemType) return r;
			return null;
		}

		public override void OnNetPlace()
		{
			Input ??= new Item();
			Output ??= new Item();
			if (Input.IsAir) Input.SetDefaults(ItemID.None);
			if (Output.IsAir) Output.SetDefaults(ItemID.None);
		}

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile tile = Framing.GetTileSafely(x, y);
			return tile.HasTile && tile.TileType == ModContent.TileType<Tiles.ShaperTile>();
		}

		public override void Update()
		{
			if (!EndfieldPowerSystem.IsMachinePoweredHorizontal(Position.X, Position.X + WidthTiles - 1))
			{
				if (Progress != 0) Progress = 0;
				return;
			}

			Input ??= new Item();
			Output ??= new Item();
			if (Input.IsAir || Input.stack <= 0)
			{
				if (Progress != 0) Progress = 0;
				return;
			}

			MachineRecipe? recipeOpt = FindRecipe(Input.type);
			if (recipeOpt == null)
			{
				if (Progress != 0) Progress = 0;
				return;
			}

			MachineRecipe recipe = recipeOpt.Value;
			if (Input.stack < recipe.InputCount)
			{
				if (Progress != 0) Progress = 0;
				return;
			}
			if (!CanAcceptOutput(recipe.OutputType, recipe.OutputCount))
			{
				Progress = TicksPerCycle;
				return;
			}

			Progress++;
			if (Progress < TicksPerCycle)
				return;

			Input.stack -= recipe.InputCount;
			if (Input.stack <= 0) Input.TurnToAir();
			if (Output.IsAir) { Output.SetDefaults(recipe.OutputType); Output.stack = 0; }
			Output.stack += recipe.OutputCount;
			Progress = 0;
			SyncIfServer();
		}

		private bool CanAcceptOutput(int itemType, int amount)
		{
			if (Output.IsAir) return true;
			if (Output.type != itemType) return false;
			return Output.stack + amount <= Output.maxStack;
		}

		private void SyncIfServer()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, number: ID);
		}

		public override void SaveData(TagCompound tag)
		{
			tag[nameof(Input)] = ItemIO.Save(Input);
			tag[nameof(Output)] = ItemIO.Save(Output);
			tag[nameof(Progress)] = Progress;
		}

		public override void LoadData(TagCompound tag)
		{
			Input = ItemIO.Load(tag.GetCompound(nameof(Input)));
			Output = ItemIO.Load(tag.GetCompound(nameof(Output)));
			Progress = tag.GetInt(nameof(Progress));
		}

		public override void NetSend(BinaryWriter writer)
		{
			ItemIO.Send(Input, writer, writeStack: true, writeFavorite: false);
			ItemIO.Send(Output, writer, writeStack: true, writeFavorite: false);
			writer.Write(Progress);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Input = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			Output = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			Progress = reader.ReadInt32();
		}
	}
}
