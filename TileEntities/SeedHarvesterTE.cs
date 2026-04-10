using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.TileEntities
{
	public class SeedHarvesterTE : ModTileEntity
	{
		public const int WidthTiles = 7;
		public const int HeightTiles = 4;
		public const int TicksPerCycle = 60 * 60;
		private const int SyncInterval = 60;

		public Item Input = new Item();
		public Item Output = new Item();
		public int Progress;

		/// <summary>All recipes this machine can process (input -> output).</summary>
		public static MachineRecipe[] Recipes { get; private set; }

		public static void InitRecipes()
		{
			var list = new List<MachineRecipe>
			{
				new MachineRecipe(ItemID.Daybloom,      ItemID.DaybloomSeeds,   2),
				new MachineRecipe(ItemID.Moonglow,      ItemID.MoonglowSeeds,   2),
				new MachineRecipe((int)2358, (int)2357, 1),
				new MachineRecipe(ItemID.Blinkroot,     ItemID.BlinkrootSeeds,  2),
				new MachineRecipe(ItemID.Deathweed,     ItemID.DeathweedSeeds,  2),
				new MachineRecipe(ItemID.Waterleaf,     ItemID.WaterleafSeeds,  2),
				new MachineRecipe(ItemID.Fireblossom,   ItemID.FireblossomSeeds, 2),
			};
			// LifeFruit seed (modded)
			int lifeFruitSeedType = ModContent.ItemType<Items.LifeFruitSeedItem>();
			list.Add(new MachineRecipe(ItemID.LifeFruit, lifeFruitSeedType, 2));
			Recipes = list.ToArray();
		}

		/// <summary>Find the recipe matching the current input item. Returns null if none.</summary>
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
			return tile.HasTile && tile.TileType == ModContent.TileType<Tiles.SeedHarvesterTile>();
		}

		public override void Update()
		{
			if (!IsPowered())
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}

			Input ??= new Item();
			Output ??= new Item();

			if (Input.IsAir || Input.stack <= 0)
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}

			MachineRecipe? recipeOpt = FindRecipe(Input.type);
			if (recipeOpt == null)
			{
				if (Progress != 0) { Progress = 0; SyncIfServer(); }
				return;
			}
			MachineRecipe recipe = recipeOpt.Value;

			Progress++;
			if (Progress % SyncInterval == 0) SyncIfServer(light: true);
			if (Progress < TicksPerCycle) return;

			if (!CanAcceptOutput(recipe.OutputType, recipe.OutputCount))
			{
				Progress = TicksPerCycle;
				return;
			}

			Input.stack--;
			if (Input.stack <= 0) Input.TurnToAir();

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
