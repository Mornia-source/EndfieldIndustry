using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using Terraria.GameContent;
using Terraria.DataStructures;
using EndfieldIndustry.TileEntities;
using EndfieldIndustry.Tiles;

namespace EndfieldIndustry.Projectiles
{
	public class MachineIconProjectile : ModProjectile
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/取货口";

		internal const int MachineKindPlanter = 0;
		internal const int MachineKindHarvester = 1;
		internal const int MachineKindProtocolStorage = 2;
		internal const int MachineKindHydroponicBox = 3;
		internal const int MachineKindRefinery = 4;
		internal const int MachineKindShaper = 5;
		internal const int MachineKindBottler = 6;
		internal const int MachineKindWaterPump = 7;
		/// <summary>AF1 融甲者：仅无供电图标，无待机与货口。</summary>
		internal const int MachineKindAF1Melter = 8;

		internal const int StatusNone = 0;
		internal const int StatusNoPower = 1;
		internal const int StatusIdle = 2;

		private static Asset<Texture2D> _idle;
		private static Asset<Texture2D> _noPower;
		private static Asset<Texture2D> _port;
		private static Asset<Texture2D> _waterPort;
		private static Asset<Texture2D>[] _progressBackplates;

		public override void SetDefaults()
		{
			Projectile.width = 1;
			Projectile.height = 1;
			Projectile.netImportant = true;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 10;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = false;
		}

		public override bool ShouldUpdatePosition() => false;

		private static int GetWidthTiles(int kind) => kind switch
		{
			MachineKindHydroponicBox => 5,
			MachineKindRefinery => 5,
			MachineKindShaper => 5,
			MachineKindBottler => 9,
			MachineKindWaterPump => 6,
			MachineKindAF1Melter => AF1MelterTile.WidthTiles,
			_ => 7,
		};

		private static int GetHeightTiles(int kind) => kind switch
		{
			MachineKindHarvester => 4,
			MachineKindProtocolStorage => 7,
			MachineKindHydroponicBox => 3,
			MachineKindRefinery => 6,
			MachineKindShaper => 5,
			MachineKindBottler => 5,
			MachineKindWaterPump => 7,
			MachineKindAF1Melter => AF1MelterTile.HeightTiles,
			_ => 6,
		};

		private static int GetDrawYOffset(int kind) => kind switch
		{
			MachineKindProtocolStorage => 0,
			MachineKindAF1Melter => global::EndfieldIndustry.Tiles.AF1MelterTile.MachineDrawYOffset,
			_ => 2,
		};

		public override void AI()
		{
			int topLeftX = (int)Projectile.ai[0];
			int topLeftY = (int)Projectile.ai[1];
			int kind = (int)Projectile.localAI[0];
			Projectile.Center = new Vector2((topLeftX + GetWidthTiles(kind) * 0.5f) * 16f, (topLeftY + GetHeightTiles(kind) * 0.5f) * 16f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (Main.dedServ)
				return false;

			_idle ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/待机");
			_noPower ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/无供电");
			_port ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/取货口");
			_waterPort ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/水存取货口");
			_progressBackplates ??= new[]
			{
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/0ph"),
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/12d5ph"),
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/25ph"),
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/37d5ph"),
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/50ph"),
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/62d5ph"),
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/75ph"),
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/87.5ph"),
				ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/99ph"),
			};

			int topLeftX = (int)Projectile.ai[0];
			int topLeftY = (int)Projectile.ai[1];
			int kind = (int)Projectile.localAI[0];
			int status = (int)Projectile.localAI[1];
			int widthTiles = GetWidthTiles(kind);
			int heightTiles = GetHeightTiles(kind);
			int drawYOffset = GetDrawYOffset(kind);
			bool facingLeft = IsFacingLeft(kind, topLeftX, topLeftY, widthTiles);
			bool hydroModeEnabled = IsHydroModeEnabled(kind, topLeftX, topLeftY);

			SpriteBatch sb = Main.spriteBatch;
			Vector2 screen = Main.screenPosition;
			const int outSize = 24;

			DrawWorkOverlay(sb, topLeftX, topLeftY, kind, widthTiles, drawYOffset, screen);

			if (kind == MachineKindAF1Melter)
			{
				if (status == StatusNoPower)
				{
					Texture2D tex = _noPower.Value;
					Vector2 worldCenter = new Vector2((topLeftX + widthTiles * 0.5f) * 16f, topLeftY * 16f + drawYOffset - 18f);
					Vector2 p = worldCenter - screen;
					int size = outSize;
					float stScale = size / (float)System.Math.Max(1, System.Math.Max(tex.Width, tex.Height));
					Vector2 stOrigin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
					sb.Draw(tex, p, null, Color.White, 0f, stOrigin, stScale, SpriteEffects.None, 0f);
				}

				return false;
			}

			if (status == StatusNoPower || status == StatusIdle)
			{
				Texture2D tex = status == StatusIdle ? _idle.Value : _noPower.Value;
				Vector2 worldCenter = new Vector2((topLeftX + widthTiles * 0.5f) * 16f, topLeftY * 16f + drawYOffset - 18f);
				Vector2 p = worldCenter - screen;
				int size = status == StatusIdle ? outSize * 2 : outSize;
				float stScale = size / (float)System.Math.Max(1, System.Math.Max(tex.Width, tex.Height));
				Vector2 stOrigin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
				sb.Draw(tex, p, null, Color.White, 0f, stOrigin, stScale, SpriteEffects.None, 0f);
			}

			if (_port?.Value == null)
				return false;

			float t = (float)Main.GlobalTimeWrappedHourly;
			float phase = (t * 0.85f) % 1f;
			if (phase < 0f) phase += 1f;
			float tri = phase < 0.5f ? phase * 2f : 2f - phase * 2f;
			float pulse = 0.85f + (1.35f - 0.85f) * tri;
			Vector2 origin = new Vector2(_port.Value.Width * 0.5f, _port.Value.Height * 0.5f);
			float scale = (outSize / (float)_port.Value.Width) * pulse;

			if (kind != MachineKindProtocolStorage && kind != MachineKindHydroponicBox && kind != MachineKindWaterPump)
			{
				int bottomY = topLeftY + heightTiles - 2;
				int inputX = facingLeft ? topLeftX + widthTiles - 1 : topLeftX;
				int outputX = facingLeft ? topLeftX : topLeftX + widthTiles - 1;
				DrawPort(sb, _port.Value, new Vector2(inputX * 16f + 8f, bottomY * 16f + 8f + drawYOffset) - screen, origin, scale, GetCargoPortEffects(facingLeft, inputX == topLeftX, isInput: true));
				DrawPort(sb, _port.Value, new Vector2(outputX * 16f + 8f, bottomY * 16f + 8f + drawYOffset) - screen, origin, scale, GetCargoPortEffects(facingLeft, outputX == topLeftX, isInput: false));
			}
			else if (kind == MachineKindProtocolStorage || kind == MachineKindHydroponicBox)
			{
				int bottomY = kind == MachineKindHydroponicBox ? topLeftY + heightTiles - 1 : topLeftY + heightTiles - 2;
				DrawPort(sb, _port.Value, new Vector2(topLeftX * 16f + 8f, bottomY * 16f + 8f + drawYOffset) - screen, origin, scale, kind == MachineKindProtocolStorage ? SpriteEffects.None : GetCargoPortEffects(false, isLeftPort: true, isInput: true));
				DrawPort(sb, _port.Value, new Vector2((topLeftX + widthTiles - 1) * 16f + 8f, bottomY * 16f + 8f + drawYOffset) - screen, origin, scale, kind == MachineKindProtocolStorage ? SpriteEffects.FlipHorizontally : GetCargoPortEffects(false, isLeftPort: false, isInput: false));
			}

			if ((kind == MachineKindHydroponicBox || kind == MachineKindPlanter) && hydroModeEnabled && _waterPort?.Value != null)
			{
				Vector2 worigin = new Vector2(_waterPort.Value.Width * 0.5f, _waterPort.Value.Height * 0.5f);
				float wscale = (outSize / (float)_waterPort.Value.Width) * pulse;
				int topY = topLeftY;
				int leftWaterX = facingLeft && kind == MachineKindPlanter ? topLeftX + widthTiles - 1 : topLeftX;
				int rightWaterX = facingLeft && kind == MachineKindPlanter ? topLeftX : topLeftX + widthTiles - 1;
				DrawPort(sb, _waterPort.Value, new Vector2(leftWaterX * 16f + 8f, topY * 16f + 4f + drawYOffset) - screen, worigin, wscale, facingLeft && kind == MachineKindPlanter ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
				DrawPort(sb, _waterPort.Value, new Vector2(rightWaterX * 16f + 8f, topY * 16f + 4f + drawYOffset) - screen, worigin, wscale, facingLeft && kind == MachineKindPlanter ? SpriteEffects.None : SpriteEffects.FlipHorizontally);
			}
			else if (kind == MachineKindBottler && hydroModeEnabled && _waterPort?.Value != null)
			{
				Vector2 worigin = new Vector2(_waterPort.Value.Width * 0.5f, _waterPort.Value.Height * 0.5f);
				float wscale = (outSize / (float)_waterPort.Value.Width) * pulse;
				int waterX = facingLeft ? topLeftX + widthTiles - 1 : topLeftX;
				DrawPort(sb, _waterPort.Value, new Vector2(waterX * 16f + 8f, topLeftY * 16f + 4f + drawYOffset) - screen, worigin, wscale, facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
			}
			else if (kind == MachineKindWaterPump && _waterPort?.Value != null)
			{
				Vector2 worigin = new Vector2(_waterPort.Value.Width * 0.5f, _waterPort.Value.Height * 0.5f);
				float wscale = (outSize / (float)_waterPort.Value.Width) * pulse;
				int waterX = facingLeft ? topLeftX + widthTiles : topLeftX - 1;
				int waterY = topLeftY + (heightTiles / 2);
				DrawPort(sb, _waterPort.Value, new Vector2(waterX * 16f + 8f, waterY * 16f + 8f + drawYOffset) - screen, worigin, wscale, facingLeft ? SpriteEffects.None : SpriteEffects.FlipHorizontally);
			}

			return false;
		}

		private static void DrawWorkOverlay(SpriteBatch sb, int topLeftX, int topLeftY, int kind, int widthTiles, int drawYOffset, Vector2 screen)
		{
			if (!TryGetCurrentProduction(kind, topLeftX, topLeftY, out int itemType, out float progress))
				return;

			Texture2D plate = _progressBackplates[GetProgressPlateIndex(progress)].Value;
			Vector2 world = new Vector2((topLeftX + widthTiles * 0.5f) * 16f, (topLeftY + 1.5f) * 16f + drawYOffset);
			Rectangle dst = new Rectangle((int)(world.X - screen.X) - 18, (int)(world.Y - screen.Y) - 18, 36, 36);
			sb.Draw(plate, dst, Color.White);

			if (itemType <= 0)
				return;

			Main.instance.LoadItem(itemType);
			Texture2D itemTex = TextureAssets.Item[itemType].Value;
			if (itemTex == null)
				return;
			Rectangle frame = Main.itemAnimations[itemType]?.GetFrame(itemTex) ?? itemTex.Frame();
			float scale = 20f / System.Math.Max(frame.Width, frame.Height);
			Vector2 origin = frame.Size() * 0.5f;
			sb.Draw(itemTex, new Vector2(dst.Center.X, dst.Center.Y), frame, Color.White, 0f, origin, scale, SpriteEffects.None, 0f);
		}

		private static int GetProgressPlateIndex(float progress)
		{
			if (progress >= 0.99f) return 8;
			if (progress >= 0.875f) return 7;
			if (progress >= 0.75f) return 6;
			if (progress >= 0.625f) return 5;
			if (progress >= 0.5f) return 4;
			if (progress >= 0.375f) return 3;
			if (progress >= 0.25f) return 2;
			if (progress >= 0.125f) return 1;
			return 0;
		}

		private static bool TryGetCurrentProduction(int kind, int topLeftX, int topLeftY, out int itemType, out float progress)
		{
			itemType = 0;
			progress = 0f;
			if (!TileEntity.ByPosition.TryGetValue(new Terraria.DataStructures.Point16(topLeftX, topLeftY), out TileEntity te))
				return false;

			switch (kind)
			{
				case MachineKindPlanter when te is PlanterTE planter:
					if (planter.Progress <= 0 || planter.SeedInput == null || planter.SeedInput.IsAir) return false;
					var planterRecipe = PlanterTE.FindRecipe(planter.SeedInput.type);
					if (planterRecipe == null) return false;
					itemType = planterRecipe.Value.OutputType;
					progress = planter.Progress / (float)PlanterTE.TicksPerCycle;
					return true;
				case MachineKindHarvester when te is SeedHarvesterTE harvester:
					if (harvester.Progress <= 0 || harvester.Input == null || harvester.Input.IsAir) return false;
					var harvRecipe = SeedHarvesterTE.FindRecipe(harvester.Input.type);
					if (harvRecipe == null) return false;
					itemType = harvRecipe.Value.OutputType;
					progress = harvester.Progress / (float)SeedHarvesterTE.TicksPerCycle;
					return true;
				case MachineKindHydroponicBox when te is HydroponicBoxTE hydro:
					if (hydro.Progress <= 0 || hydro.TargetFishType <= 0) return false;
					itemType = hydro.TargetFishType;
					progress = hydro.Progress / (float)HydroponicBoxTE.TicksPerCycle;
					return true;
				case MachineKindRefinery when te is RefineryTE refinery:
					if (refinery.Progress <= 0 || refinery.Input == null || refinery.Input.IsAir) return false;
					var refRecipe = RefineryTE.FindRecipe(refinery.Input.type);
					if (refRecipe == null) return false;
					itemType = refRecipe.Value.OutputType;
					progress = refinery.Progress / (float)RefineryTE.TicksPerCycle;
					return true;
				case MachineKindShaper when te is ShaperTE shaper:
					if (shaper.Progress <= 0 || shaper.Input == null || shaper.Input.IsAir) return false;
					var shapeRecipe = ShaperTE.FindRecipe(shaper.Input.type);
					if (shapeRecipe == null) return false;
					itemType = shapeRecipe.Value.OutputType;
					progress = shaper.Progress / (float)ShaperTE.TicksPerCycle;
					return true;
				case MachineKindBottler when te is BottlerTE bottler:
					if (bottler.Progress <= 0 || bottler.Input == null || bottler.Input.IsAir) return false;
					var bottlerRecipe = BottlerTE.FindRecipe(bottler.Input.type);
					if (bottlerRecipe == null) return false;
					itemType = bottlerRecipe.Value.OutputType;
					progress = bottler.Progress / (float)BottlerTE.TicksPerCycle;
					return true;
			}

			return false;
		}

		private static SpriteEffects GetCargoPortEffects(bool facingLeft, bool isLeftPort, bool isInput)
		{
			bool interiorOnRight = !facingLeft;
			bool arrowRight = isInput
				? (isLeftPort ? interiorOnRight : !interiorOnRight)
				: (isLeftPort ? !interiorOnRight : interiorOnRight);
			return arrowRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
		}

		private static bool IsHydroModeEnabled(int kind, int topLeftX, int topLeftY)
		{
			if (!TileEntity.ByPosition.TryGetValue(new Point16(topLeftX, topLeftY), out TileEntity te))
				return true;
			if (kind == MachineKindPlanter && te is PlanterTE planter)
				return planter.HydroModeEnabled;
			if (kind == MachineKindBottler && te is BottlerTE bottler)
				return bottler.HydroModeEnabled;
			return true;
		}

		private static bool IsFacingLeft(int kind, int topLeftX, int topLeftY, int widthTiles)
		{
			int tileType = kind switch
			{
				MachineKindPlanter => ModContent.TileType<global::EndfieldIndustry.Tiles.PlanterTile>(),
				MachineKindHarvester => ModContent.TileType<global::EndfieldIndustry.Tiles.SeedHarvesterTile>(),
				MachineKindRefinery => ModContent.TileType<global::EndfieldIndustry.Tiles.RefineryTile>(),
				MachineKindShaper => ModContent.TileType<global::EndfieldIndustry.Tiles.ShaperTile>(),
				MachineKindBottler => ModContent.TileType<global::EndfieldIndustry.Tiles.BottlerTile>(),
				MachineKindWaterPump => ModContent.TileType<global::EndfieldIndustry.Tiles.WaterPumpTile>(),
				MachineKindAF1Melter => ModContent.TileType<global::EndfieldIndustry.Tiles.AF1MelterTile>(),
				_ => -1,
			};
			return tileType >= 0 && MachinePlacementHelper.IsFacingLeft(tileType, topLeftX, topLeftY, widthTiles);
		}

		private static void DrawPort(SpriteBatch sb, Texture2D tex, Vector2 position, Vector2 origin, float scale, SpriteEffects effects)
		{
			sb.Draw(tex, position, null, Color.White, 0f, origin, scale, effects, 0f);
		}
	}
}
