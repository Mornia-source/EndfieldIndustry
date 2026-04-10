using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using EndfieldIndustry.TileEntities;
using EndfieldIndustry.UI;

namespace EndfieldIndustry.Systems
{
	public class IndustryBriefingSystem : ModSystem
	{
		internal static UserInterface BriefingInterface;
		internal static IndustryBriefingUIState BriefingState;

		private static Asset<Texture2D> _icon;
		private static Asset<Texture2D> _iconHover;

		internal readonly struct BriefRow
		{
			public readonly string Category;
			public readonly string Machine;
			public readonly string Product;
			public readonly int ProductType;
			public readonly float PerMinute;
			public readonly float Progress;

			public BriefRow(string category, string machine, string product, int productType, float perMinute, float progress)
			{
				Category = category;
				Machine = machine;
				Product = product;
				ProductType = productType;
				PerMinute = perMinute;
				Progress = progress;
			}
		}

		public override void Load()
		{
			if (Main.dedServ) return;
			BriefingInterface = new UserInterface();
			BriefingState = new IndustryBriefingUIState();
			BriefingState.Activate();
		}

		public override void Unload()
		{
			BriefingInterface = null;
			BriefingState = null;
			_icon = null;
			_iconHover = null;
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (BriefingInterface?.CurrentState != null)
				BriefingInterface.Update(gameTime);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Inventory"));
			if (inventoryIndex == -1) return;

			layers.Insert(inventoryIndex, new LegacyGameInterfaceLayer(
				"EndfieldIndustry: Industry Briefing",
				delegate
				{
					DrawEntryButton();
					if (BriefingInterface?.CurrentState != null)
						BriefingInterface.Draw(Main.spriteBatch, new GameTime());
					return true;
				},
				InterfaceScaleType.UI));
		}

		private static void DrawEntryButton()
		{
			if (!Main.playerInventory || Main.gameMenu)
				return;

			_icon ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/工业简报");
			_iconHover ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/工业简报_hover");
			if (_icon?.Value == null || _iconHover?.Value == null)
				return;

			Rectangle rect = new Rectangle(16, Main.screenHeight - 64, 40, 40);
			bool hover = rect.Contains(Main.mouseX, Main.mouseY);
			Texture2D tex = hover ? _iconHover.Value : _icon.Value;
			Main.spriteBatch.Draw(tex, rect, Color.White);

			if (hover)
			{
				Main.LocalPlayer.mouseInterface = true;
				Main.instance.MouseText("工业简报");
				if (Main.mouseLeft && Main.mouseLeftRelease)
					Open();
			}
		}

		public static void Open()
		{
			if (BriefingInterface == null || BriefingState == null) return;
			BriefingInterface.SetState(BriefingState);
		}

		public static void Close()
		{
			BriefingInterface?.SetState(null);
		}

		internal static List<BriefRow> CollectRows()
		{
			var rows = new List<BriefRow>();
			foreach (var te in TileEntity.ByPosition.Values)
			{
				switch (te)
				{
					case PlanterTE planter:
						if (planter.Progress > 0 && planter.SeedInput != null && !planter.SeedInput.IsAir)
						{
							var recipe = PlanterTE.FindRecipe(planter.SeedInput.type);
							int output = recipe?.OutputType ?? 0;
							rows.Add(new BriefRow("种植类", "种植机", SafeItemName(output), output, GetPerMinute(PlanterTE.TicksPerCycle, GetRecipeOutputCount(recipe)), planter.Progress * 100f / PlanterTE.TicksPerCycle));
						}
						break;
					case SeedHarvesterTE harvester:
						if (harvester.Progress > 0 && harvester.Input != null && !harvester.Input.IsAir)
						{
							var recipe = SeedHarvesterTE.FindRecipe(harvester.Input.type);
							int output = recipe?.OutputType ?? 0;
							rows.Add(new BriefRow("种植类", "采种机", SafeItemName(output), output, GetPerMinute(SeedHarvesterTE.TicksPerCycle, GetRecipeOutputCount(recipe)), harvester.Progress * 100f / SeedHarvesterTE.TicksPerCycle));
						}
						break;
					case HydroponicBoxTE hydro:
						if (hydro.Progress > 0 && hydro.TargetFishType > 0)
							rows.Add(new BriefRow("养殖类", "水培箱", SafeItemName(hydro.TargetFishType), hydro.TargetFishType, GetPerMinute(HydroponicBoxTE.TicksPerCycle, 1f), hydro.Progress * 100f / HydroponicBoxTE.TicksPerCycle));
						break;
					case RefineryTE refinery:
						if (refinery.Progress > 0 && refinery.Input != null && !refinery.Input.IsAir)
						{
							var recipe = RefineryTE.FindRecipe(refinery.Input.type);
							int output = recipe?.OutputType ?? 0;
							rows.Add(new BriefRow("加工类", "精炼炉", SafeItemName(output), output, GetPerMinute(RefineryTE.TicksPerCycle, GetRecipeOutputCount(recipe)), refinery.Progress * 100f / RefineryTE.TicksPerCycle));
						}
						break;
					case ShaperTE shaper:
						if (shaper.Progress > 0 && shaper.Input != null && !shaper.Input.IsAir)
						{
							var recipe = ShaperTE.FindRecipe(shaper.Input.type);
							int output = recipe?.OutputType ?? 0;
							rows.Add(new BriefRow("加工类", "塑形机", SafeItemName(output), output, GetPerMinute(ShaperTE.TicksPerCycle, GetRecipeOutputCount(recipe)), shaper.Progress * 100f / ShaperTE.TicksPerCycle));
						}
						break;
					case BottlerTE bottler:
						if (bottler.Progress > 0 && bottler.Input != null && !bottler.Input.IsAir)
						{
							var recipe = BottlerTE.FindRecipe(bottler.Input.type);
							int output = recipe?.OutputType ?? 0;
							rows.Add(new BriefRow("加工类", "灌装机", SafeItemName(output), output, GetPerMinute(BottlerTE.TicksPerCycle, GetRecipeOutputCount(recipe)), bottler.Progress * 100f / BottlerTE.TicksPerCycle));
						}
						break;
				}
			}

			rows.Sort((a, b) =>
			{
				int c = string.CompareOrdinal(a.Category, b.Category);
				if (c != 0) return c;
				return string.CompareOrdinal(a.Machine, b.Machine);
			});
			return rows;
		}

		private static float GetPerMinute(int ticksPerCycle, float outputCount)
		{
			if (ticksPerCycle <= 0)
				return 0f;
			return 3600f * outputCount / ticksPerCycle;
		}

		private static float GetRecipeOutputCount(MachineRecipe? recipe)
		{
			return recipe?.OutputCount ?? 1f;
		}

		private static string SafeItemName(int type)
		{
			if (type <= 0) return "无";
			string name = Lang.GetItemNameValue(type);
			return string.IsNullOrWhiteSpace(name) ? ("Item#" + type) : name;
		}
	}
}
