using System;
using System.IO;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.TileEntities
{
	public class PlanterTE : ModTileEntity
	{
		public const int WidthTiles = 7;
		public const int HeightTiles = 6;
		public const int TicksPerCycle = 60 * 60;
		private const int SyncInterval = 60;

		public Item InputTop = new Item();
		public Item SeedInput = new Item();
		public Item Output = new Item();
		public bool HydroModeEnabled = true;
		public int Progress;

		public static MachineRecipe[] Recipes { get; private set; }

		public static void InitRecipes()
		{
			var list = new List<MachineRecipe>
			{
				new MachineRecipe(ItemID.DaybloomSeeds,    ItemID.Daybloom,    1),
				new MachineRecipe(ItemID.MoonglowSeeds,    ItemID.Moonglow,    1),
				new MachineRecipe((int)2357, (int)2358,  2),
				new MachineRecipe(ItemID.BlinkrootSeeds,   ItemID.Blinkroot,   1),
				new MachineRecipe(ItemID.DeathweedSeeds,   ItemID.Deathweed,   1),
				new MachineRecipe(ItemID.WaterleafSeeds,   ItemID.Waterleaf,   1),
				new MachineRecipe(ItemID.FireblossomSeeds, ItemID.Fireblossom, 1),
			};
			int lifeFruitSeedType = ModContent.ItemType<Items.LifeFruitSeedItem>();
			list.Add(new MachineRecipe(lifeFruitSeedType, ItemID.LifeFruit, 1));
			Recipes = list.ToArray();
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
			InputTop ??= new Item();
			SeedInput ??= new Item();
			Output ??= new Item();
			if (InputTop.IsAir) InputTop.SetDefaults(ItemID.None);
			if (SeedInput.IsAir) SeedInput.SetDefaults(ItemID.None);
			if (Output.IsAir) Output.SetDefaults(ItemID.None);
		}

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile tile = Framing.GetTileSafely(x, y);
			return tile.HasTile && tile.TileType == ModContent.TileType<Tiles.PlanterTile>();
		}

		public override void Update()
		{
			if (!IsPowered())
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}
			if (HydroModeEnabled && !PipeLayerSystem.IsPlanterConnected(this))
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}

			SeedInput ??= new Item();
			Output ??= new Item();

			if (SeedInput.IsAir || SeedInput.stack <= 0)
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}

			MachineRecipe? recipeOpt = FindRecipe(SeedInput.type);
			if (recipeOpt == null)
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}
			MachineRecipe recipe = recipeOpt.Value;

			Progress++;
			if (HydroModeEnabled && Progress % 60 == 0 && !PipeLayerSystem.TryConsumeWaterAtMachineBoundary(Position.X, Position.Y, WidthTiles, HeightTiles, 1))
			{
				Progress = 0;
				SyncIfServer();
				return;
			}
			if (Progress % SyncInterval == 0) SyncIfServer(light: true);
			if (Progress < TicksPerCycle) return;

			if (!CanAcceptOutput(recipe.OutputType, recipe.OutputCount))
			{
				Progress = TicksPerCycle;
				return;
			}

			SeedInput.stack--;
			if (SeedInput.stack <= 0) SeedInput.TurnToAir();

			if (Output.IsAir) { Output.SetDefaults(recipe.OutputType); Output.stack = 0; }
			Output.stack += recipe.OutputCount;

			Progress = 0;
			SyncIfServer();
		}

		private bool IsPowered()
		{
			const int widthTiles = 7;
			return EndfieldPowerSystem.IsMachinePoweredHorizontal(Position.X, Position.X + widthTiles - 1);
		}

		private bool CanAcceptOutput(int itemType, int amount)
		{
			if (amount <= 0) return true;
			if (Output.IsAir) return true;
			if (Output.type != itemType) return false;
			return Output.stack + amount <= Output.maxStack;
		}

		private void SyncIfServer(bool light = false)
		{
			if (Main.netMode != NetmodeID.Server) return;
			NetMessage.SendData(MessageID.TileEntitySharing, number: ID);
		}

		public override void SaveData(TagCompound tag)
		{
			tag[nameof(InputTop)] = ItemIO.Save(InputTop);
			tag[nameof(SeedInput)] = ItemIO.Save(SeedInput);
			tag[nameof(Output)] = ItemIO.Save(Output);
			tag[nameof(HydroModeEnabled)] = HydroModeEnabled;
			tag[nameof(Progress)] = Progress;
		}

		public override void LoadData(TagCompound tag)
		{
			InputTop = ItemIO.Load(tag.GetCompound(nameof(InputTop)));
			SeedInput = ItemIO.Load(tag.GetCompound(nameof(SeedInput)));
			Output = ItemIO.Load(tag.GetCompound(nameof(Output)));
			HydroModeEnabled = !tag.ContainsKey(nameof(HydroModeEnabled)) || tag.GetBool(nameof(HydroModeEnabled));
			Progress = tag.GetInt(nameof(Progress));
		}

		public override void NetSend(BinaryWriter writer)
		{
			ItemIO.Send(InputTop, writer, writeStack: true, writeFavorite: false);
			ItemIO.Send(SeedInput, writer, writeStack: true, writeFavorite: false);
			ItemIO.Send(Output, writer, writeStack: true, writeFavorite: false);
			writer.Write(HydroModeEnabled);
			writer.Write(Progress);
		}

		public override void NetReceive(BinaryReader reader)
		{
			InputTop = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			SeedInput = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			Output = ItemIO.Receive(reader, readStack: true, readFavorite: false);
			HydroModeEnabled = reader.ReadBoolean();
			Progress = reader.ReadInt32();
		}
	}
}
