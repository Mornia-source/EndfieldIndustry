using System.IO;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.TileEntities
{
	public class RefineryTE : ModTileEntity
	{
		public const int WidthTiles = 5;
		public const int HeightTiles = 6;
		public const int TicksPerCycle = 60 * 60;

		public Item Input = new Item();
		public Item Output = new Item();
		public int Progress;

		public static MachineRecipe[] Recipes { get; private set; }

		public static void InitRecipes()
		{
			Recipes = new[]
			{
				new MachineRecipe(ItemID.CobaltOre, 3, ItemID.CobaltBar, 1),
				new MachineRecipe(ItemID.CopperOre, 3, ItemID.CopperBar, 1),
				new MachineRecipe(ItemID.CrimtaneOre, 3, ItemID.CrimtaneBar, 1),
				new MachineRecipe(ItemID.DemoniteOre, 3, ItemID.DemoniteBar, 1),
				new MachineRecipe(ItemID.SandBlock, 2, ItemID.Glass, 1),
				new MachineRecipe(ItemID.GoldOre, 4, ItemID.GoldBar, 1),
				new MachineRecipe(ItemID.IronOre, 3, ItemID.IronBar, 1),
				new MachineRecipe(ItemID.LeadOre, 3, ItemID.LeadBar, 1),
				new MachineRecipe(ItemID.Meteorite, 3, ItemID.MeteoriteBar, 1),
				new MachineRecipe(ItemID.MythrilOre, 4, ItemID.MythrilBar, 1),
				new MachineRecipe(ItemID.OrichalcumOre, 4, ItemID.OrichalcumBar, 1),
				new MachineRecipe(ItemID.PalladiumOre, 3, ItemID.PalladiumBar, 1),
				new MachineRecipe(ItemID.PlatinumOre, 4, ItemID.PlatinumBar, 1),
				new MachineRecipe(ItemID.Pumpkin, 15, ItemID.PumpkinPie, 1),
				new MachineRecipe(ItemID.SilverOre, 4, ItemID.SilverBar, 1),
				new MachineRecipe(ItemID.TinOre, 3, ItemID.TinBar, 1),
				new MachineRecipe(ItemID.TungstenOre, 4, ItemID.TungstenBar, 1),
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
			return tile.HasTile && tile.TileType == ModContent.TileType<Tiles.RefineryTile>();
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
