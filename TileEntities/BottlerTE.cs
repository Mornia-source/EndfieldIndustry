using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.TileEntities
{
	public class BottlerTE : ModTileEntity
	{
		public const int WidthTiles = 9;
		public const int HeightTiles = 5;
		public const int TicksPerCycle = 60 * 30;

		public Item Input = new Item();
		public Item AdditiveInput = new Item();
		public Item Output = new Item();
		public bool HydroModeEnabled = true;
		public int Progress;

		public static MachineRecipe[] Recipes { get; private set; }

		public static void InitRecipes()
		{
			Recipes = new[]
			{
				new MachineRecipe(ItemID.Bottle, 1, ItemID.BottledWater, 1),
				new MachineRecipe(ItemID.BottledWater, 1, ItemID.ArcheryPotion, 1),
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
			AdditiveInput ??= new Item();
			Output ??= new Item();
			if (Input.IsAir) Input.SetDefaults(ItemID.None);
			if (AdditiveInput.IsAir) AdditiveInput.SetDefaults(ItemID.None);
			if (Output.IsAir) Output.SetDefaults(ItemID.None);
		}

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile tile = Framing.GetTileSafely(x, y);
			return tile.HasTile && tile.TileType == ModContent.TileType<Tiles.BottlerTile>();
		}

		public override void Update()
		{
			if (!EndfieldPowerSystem.IsMachinePoweredHorizontal(Position.X, Position.X + WidthTiles - 1))
			{
				if (Progress != 0) Progress = 0;
				return;
			}

			Input ??= new Item();
			AdditiveInput ??= new Item();
			Output ??= new Item();
			if (Input.IsAir || Input.stack <= 0)
			{
				if (Progress != 0) Progress = 0;
				return;
			}
			if (HydroModeEnabled && !PipeLayerSystem.IsBottlerConnected(this))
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
			bool needsArtificialLens = recipe.OutputType == ItemID.ArcheryPotion;
			if (needsArtificialLens)
			{
				int lensType = ModContent.ItemType<global::EndfieldIndustry.Items.ArtificialLensItem>();
				if (AdditiveInput.IsAir || AdditiveInput.type != lensType || AdditiveInput.stack <= 0)
				{
					if (Progress != 0) Progress = 0;
					return;
				}
			}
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
			if (HydroModeEnabled && Progress % 60 == 0 && !PipeLayerSystem.TryConsumeWaterAtMachineBoundary(Position.X, Position.Y, WidthTiles, HeightTiles, 1))
			{
				Progress = 0;
				return;
			}
			if (Progress < TicksPerCycle)
				return;

			Input.stack -= recipe.InputCount;
			if (Input.stack <= 0) Input.TurnToAir();
			if (recipe.OutputType == ItemID.ArcheryPotion)
			{
				AdditiveInput.stack--;
				if (AdditiveInput.stack <= 0) AdditiveInput.TurnToAir();
			}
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
			tag[nameof(AdditiveInput)] = ItemIO.Save(AdditiveInput);
			tag[nameof(Output)] = ItemIO.Save(Output);
			tag[nameof(HydroModeEnabled)] = HydroModeEnabled;
			tag[nameof(Progress)] = Progress;
		}

		public override void LoadData(TagCompound tag)
		{
			Input = ItemIO.Load(tag.GetCompound(nameof(Input)));
			AdditiveInput = tag.ContainsKey(nameof(AdditiveInput)) ? ItemIO.Load(tag.GetCompound(nameof(AdditiveInput))) : new Item();
			Output = ItemIO.Load(tag.GetCompound(nameof(Output)));
			HydroModeEnabled = !tag.ContainsKey(nameof(HydroModeEnabled)) || tag.GetBool(nameof(HydroModeEnabled));
			Progress = tag.GetInt(nameof(Progress));
		}

		public override void NetSend(BinaryWriter writer)
		{
			ItemIO.Send(Input, writer, writeStack: true, writeFavorite: false);
			ItemIO.Send(AdditiveInput, writer, writeStack: true, writeFavorite: false);
			ItemIO.Send(Output, writer, writeStack: true, writeFavorite: false);
			writer.Write(HydroModeEnabled);
			writer.Write(Progress);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Input = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			AdditiveInput = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			Output = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			HydroModeEnabled = reader.ReadBoolean();
			Progress = reader.ReadInt32();
		}
	}
}
