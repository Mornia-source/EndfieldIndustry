using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using Terraria.UI;
using EndfieldIndustry.Players;
using EndfieldIndustry.Tiles;
using EndfieldIndustry.Configs;

namespace EndfieldIndustry.Systems
{
	public class EndfieldPowerSystem : ModSystem
	{
		internal enum PromptContext : byte
		{
			None = 0,
			Core = 1,
			Repeater = 2,
		}

		internal static PromptContext CurrentPrompt = PromptContext.None;
		internal static Point CurrentPromptTopLeft;
		internal static int SelectedPromptOption;
		internal static bool CurrentPromptCanComplete;
		internal static int CurrentPromptOptionsMask;
		internal static string CurrentPromptFailText;

		private static Asset<Texture2D> _wireTexture;
		private static Asset<Texture2D> _powerRangeIconOff;
		private static Asset<Texture2D> _powerRangeIconOffHover;
		private static Asset<Texture2D> _powerRangeIconOn;
		private static Asset<Texture2D> _powerRangeIconOnHover;
		private static readonly List<PoweredLink> _links = new();
		private static int _dustCounter;
		public static bool ShowPowerRange;
		public static bool IndustrialMode;
		private const float RepeaterInteractLocalYTiles = 12f;

		private readonly record struct PoweredLink(Point CoreTopLeft, Point RepeaterTopLeft);

		public override void Load()
		{
			if (!Main.dedServ)
			{
				_wireTexture = ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/四号谷地电线");
				_powerRangeIconOff = ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/电力区域_关闭");
				_powerRangeIconOffHover = ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/电力区域_关闭_hover");
				_powerRangeIconOn = ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/电力区域_激活");
				_powerRangeIconOnHover = ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/电力区域_激活_hover");
			}
			_dustCounter = 0;
			var cfg = ModContent.GetInstance<EndfieldClientConfig>();
			ShowPowerRange = cfg.ShowPowerRange;
			IndustrialMode = cfg.IndustrialMode;
		}

		public override void Unload()
		{
			_wireTexture = null;
			_powerRangeIconOff = null;
			_powerRangeIconOffHover = null;
			_powerRangeIconOn = null;
			_powerRangeIconOnHover = null;
			_links.Clear();
			ShowPowerRange = false;
			IndustrialMode = true;
		}

		private static int PackPoint(Point p) => (p.X & 0xFFFF) | (p.Y << 16);
		private static Point UnpackPoint(int packed) => new Point(packed & 0xFFFF, packed >> 16);

		public override void SaveWorldData(TagCompound tag)
		{
			var packed = new List<int>(_links.Count * 2);
			for (int i = 0; i < _links.Count; i++)
			{
				packed.Add(PackPoint(_links[i].CoreTopLeft));
				packed.Add(PackPoint(_links[i].RepeaterTopLeft));
			}
			tag["power_links"] = packed;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			_links.Clear();
			if (!tag.ContainsKey("power_links"))
				return;

			var packed = tag.GetList<int>("power_links");
			for (int i = 0; i + 1 < packed.Count; i += 2)
			{
				Point core = UnpackPoint(packed[i]);
				Point rep = UnpackPoint(packed[i + 1]);
				_links.Add(new PoweredLink(core, rep));
			}
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((ushort)_links.Count);
			for (int i = 0; i < _links.Count; i++)
			{
				writer.Write((short)_links[i].CoreTopLeft.X);
				writer.Write((short)_links[i].CoreTopLeft.Y);
				writer.Write((short)_links[i].RepeaterTopLeft.X);
				writer.Write((short)_links[i].RepeaterTopLeft.Y);
			}
		}

		public override void NetReceive(BinaryReader reader)
		{
			_links.Clear();
			int count = reader.ReadUInt16();
			for (int i = 0; i < count; i++)
			{
				Point core = new Point(reader.ReadInt16(), reader.ReadInt16());
				Point rep = new Point(reader.ReadInt16(), reader.ReadInt16());
				_links.Add(new PoweredLink(core, rep));
			}
		}

		public static bool IsMachinePoweredHorizontal(int machineLeftTileX, int machineRightTileX)
		{
			const int rangeTiles = 8;
			int repWidthTiles = TileObjectData.GetTileData(ModContent.TileType<PowerPostTile>(), 0)?.Width ?? 4;
			for (int i = 0; i < _links.Count; i++)
			{
				Point powerPostTopLeft = _links[i].RepeaterTopLeft;
				float centerX = powerPostTopLeft.X + repWidthTiles * 0.5f;
				int left = (int)System.Math.Floor(centerX - rangeTiles);
				int right = (int)System.Math.Ceiling(centerX + rangeTiles);
				if (machineRightTileX >= left && machineLeftTileX <= right)
					return true;
			}
			return false;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;

			if (_links.Count == 0 && !ShowPowerRange)
				return;

			for (int i = _links.Count - 1; i >= 0; i--)
			{
				PoweredLink link = _links[i];
				if (!IsValidIntegratedCoreTopLeft(link.CoreTopLeft) || !IsValidRepeaterTopLeft(link.RepeaterTopLeft))
					_links.RemoveAt(i);
			}

			_dustCounter++;
			if (_dustCounter % 3 != 0)
				return;

			for (int i = 0; i < _links.Count; i++)
			{
				PoweredLink link = _links[i];
				Vector2 a = GetIntegratedCoreTopCenterWorld(link.CoreTopLeft);
				Vector2 b = GetRepeaterTopCenterWorld(link.RepeaterTopLeft);
				Vector2 diff = b - a;
				float len = diff.Length();
				if (len <= 0.1f)
					continue;

				Vector2 dir = diff / len;
				float step = 18f;
				for (float t = 0f; t <= len; t += step)
				{
					Vector2 pos = a + dir * t;
					Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, Vector2.Zero, 150, Color.Yellow, 1.2f);
					d.noGravity = true;
					d.velocity *= 0f;
				}
			}

			if (ShowPowerRange)
				SpawnPowerPostRangeDust();
		}

		private static bool IsValidIntegratedCoreTopLeft(Point topLeft)
		{
			if (!WorldGen.InWorld(topLeft.X, topLeft.Y, 10))
				return false;

			Tile tile = Framing.GetTileSafely(topLeft.X, topLeft.Y);
			if (!tile.HasTile || tile.TileType != ModContent.TileType<IntegratedCoreTile>())
				return false;

			return tile.TileFrameX == 0 && tile.TileFrameY == 0;
		}

		private static bool IsValidRepeaterTopLeft(Point topLeft)
		{
			if (!WorldGen.InWorld(topLeft.X, topLeft.Y, 10))
				return false;

			Tile tile = Framing.GetTileSafely(topLeft.X, topLeft.Y);
			if (!tile.HasTile || tile.TileType != ModContent.TileType<PowerPostTile>())
				return false;

			return tile.TileFrameX == 0 && tile.TileFrameY == 0;
		}

		private static void SpawnPowerPostRangeDust()
		{
			Player player = Main.LocalPlayer;
			if (player == null || !player.active)
				return;

			Point playerTile = player.Center.ToTileCoordinates();
			const int scanRadius = 60;
			const int rangeTiles = 8;
			int type = ModContent.TileType<PowerPostTile>();
			int step = GetFrameStepPx(type);

			for (int dx = -scanRadius; dx <= scanRadius; dx++)
			{
				for (int dy = -scanRadius; dy <= scanRadius; dy++)
				{
					int i = playerTile.X + dx;
					int j = playerTile.Y + dy;
					if (!WorldGen.InWorld(i, j, 10))
						continue;

					Tile tile = Framing.GetTileSafely(i, j);
					if (!tile.HasTile || tile.TileType != type)
						continue;

					int topLeftX = i - (tile.TileFrameX / step);
					int topLeftY = j - (tile.TileFrameY / step);

					if (i != topLeftX || j != topLeftY)
						continue;

					int y = topLeftY + 13;
					int repWidthTiles = TileObjectData.GetTileData(ModContent.TileType<PowerPostTile>(), 0)?.Width ?? 4;
					float centerX = topLeftX + repWidthTiles * 0.5f;
					int startX = (int)System.Math.Floor(centerX - rangeTiles);
					int endX = (int)System.Math.Ceiling(centerX + rangeTiles);
					for (int x = startX; x <= endX; x++)
					{
						for (int row = 0; row < 2; row++)
						{
							Vector2 world = new Vector2((x + 0.5f) * 16f, (y + row + 0.5f) * 16f);
							Vector2 screen = world - Main.screenPosition;
							if (screen.X < -64f || screen.X > Main.screenWidth + 64f || screen.Y < -64f || screen.Y > Main.screenHeight + 64f)
								continue;

							for (int k = 0; k < 3; k++)
							{
								float ox = (k - 1) * 4f;
								Vector2 pos = world + new Vector2(ox + Main.rand.NextFloat(-1.1f, 1.1f), Main.rand.NextFloat(-0.7f, 0.7f));
								Dust d = Dust.NewDustPerfect(pos, DustID.BlueTorch, Vector2.Zero, 150, new Color(100, 180, 255), 1.15f);
								d.noGravity = true;
								d.velocity *= 0f;
							}
						}
					}
				}
			}
		}

		public override void ModifyInterfaceLayers(System.Collections.Generic.List<GameInterfaceLayer> layers)
		{
			int mouseTextIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text", StringComparison.Ordinal));
			if (mouseTextIndex == -1)
				return;

			layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
				"EndfieldIndustry: IntegratedCore Prompt",
				DrawPromptLayer,
				InterfaceScaleType.UI
			));
		}

		private bool DrawPromptLayer()
		{
			Player player = Main.LocalPlayer;
			if (player == null || !player.active)
				return true;

			CurrentPrompt = PromptContext.None;
			CurrentPromptTopLeft = default;
			CurrentPromptCanComplete = false;
			CurrentPromptOptionsMask = 0;
			CurrentPromptFailText = null;

			if (Main.playerInventory)
				DrawPowerRangeToggleButton();

			EndfieldPowerPlayer mp = player.GetModPlayer<EndfieldPowerPlayer>();
			if (mp.Powering)
			{
				Point? nearbyRepeater = FindNearbyRepeater(player);
				bool nearRepeater = false;
				bool canComplete = false;
				string failText = null;
				if (nearbyRepeater.HasValue)
				{
					Vector2 repPos = GetRepeaterInteractWorld(nearbyRepeater.Value);
					nearRepeater = Vector2.Distance(player.Center, repPos) <= 80f;
					if (nearRepeater)
					{
						float wireTiles = mp.GetCurrentWireLengthTiles(player.Center);
						canComplete = wireTiles <= 240f;
						if (!canComplete)
							failText = "超出最大连接距离";
						else if (mp.ActiveCoreTile.HasValue && HasPoweredLink(mp.ActiveCoreTile.Value, nearbyRepeater.Value))
						{
							canComplete = false;
							failText = "已与此设备连接！";
						}
					}
				}

				if (!Main.dedServ && _wireTexture != null && mp.WirePoints.Count >= 1)
				{
					Color wireColor = Color.White;
					float wireTiles = mp.GetCurrentWireLengthTiles(player.Center);
					if (wireTiles > 240f)
						wireColor = Color.Red;

					// 在 UI Layer 中绘制电线，需要使用 GameViewMatrix（世界视图矩阵）。
					// 这里用 try/finally 保证 End/Begin 成对，避免污染全局渲染状态。
					Texture2D tex = _wireTexture.Value;
					float scrollPixels = (float)(Main.GlobalTimeWrappedHourly * 60.0);
					var gd = Main.spriteBatch.GraphicsDevice;
					SamplerState oldSampler = gd.SamplerStates[0];
					try
					{
						Main.spriteBatch.End();
						Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
						gd.SamplerStates[0] = SamplerState.PointClamp;
						DrawWirePath(tex, mp.WirePoints, player.Center, wireColor, scrollPixels);
					}
					finally
					{
						gd.SamplerStates[0] = oldSampler;
						Main.spriteBatch.End();
						Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.UIScaleMatrix);
					}
				}

				if (mp.WirePoints.Count >= 1)
				{
					float wireTiles = mp.GetCurrentWireLengthTiles(player.Center);
					int distInt = (int)System.Math.Round(wireTiles);

					Color color = Color.White;
					if (wireTiles > 240f)
						color = Color.Red;

					string distText = $"电线距离 {distInt}/240";
					Vector2 distSize = Terraria.UI.Chat.ChatManager.GetStringSize(FontAssets.MouseText.Value, distText, Vector2.One);
					Vector2 distPos = new Vector2((Main.screenWidth - distSize.X) * 0.5f, Main.screenHeight * 0.18f);
					Utils.DrawBorderString(Main.spriteBatch, distText, distPos, color);

					float y = distPos.Y + distSize.Y + 6f;
					if (wireTiles > 240f)
					{
						string warnText = "超出电线最大距离";
						Vector2 warnSize = Terraria.UI.Chat.ChatManager.GetStringSize(FontAssets.MouseText.Value, warnText, Vector2.One);
						Vector2 warnPos = new Vector2((Main.screenWidth - warnSize.X) * 0.5f, y);
						Utils.DrawBorderString(Main.spriteBatch, warnText, warnPos, Color.Red);
						y += warnSize.Y + 6f;
					}

					string cancelText = "O键取消电力传输";
					Vector2 cancelSize = Terraria.UI.Chat.ChatManager.GetStringSize(FontAssets.MouseText.Value, cancelText, Vector2.One);
					Vector2 cancelPos = new Vector2((Main.screenWidth - cancelSize.X) * 0.5f, y);
					Utils.DrawBorderString(Main.spriteBatch, cancelText, cancelPos, Color.White);

					if (nearRepeater)
					{
						CurrentPrompt = PromptContext.Repeater;
						CurrentPromptTopLeft = nearbyRepeater.Value;
						CurrentPromptCanComplete = canComplete;
						CurrentPromptOptionsMask = (1 << 1);
						CurrentPromptFailText = failText;
						if (SelectedPromptOption != 1)
							SelectedPromptOption = 1;

						string completeText = canComplete ? "1 选择：完成电力传输" : (failText ?? "不可完成");
						Color completeColor = canComplete ? (SelectedPromptOption == 1 ? Color.Yellow : Color.White) : Color.Red;
						Vector2 completeSize = Terraria.UI.Chat.ChatManager.GetStringSize(FontAssets.MouseText.Value, completeText, Vector2.One);
						Vector2 completePos = new Vector2(Main.screenWidth - completeSize.X - 60f, Main.screenHeight * 0.78f);
						Utils.DrawBorderString(Main.spriteBatch, completeText, completePos, completeColor);

						string confirmText = "F键确认";
						Vector2 confirmSize = Terraria.UI.Chat.ChatManager.GetStringSize(FontAssets.MouseText.Value, confirmText, Vector2.One);
						Vector2 confirmPos = new Vector2(Main.screenWidth - confirmSize.X - 60f, completePos.Y + completeSize.Y + 4f);
						Utils.DrawBorderString(Main.spriteBatch, confirmText, confirmPos, Color.White);
					}
				}

				return true;
			}

			Point? nearbyCore = FindNearbyIntegratedCore(player);
			if (!nearbyCore.HasValue)
				return true;

			Vector2 corePos = GetIntegratedCoreInteractWorld(nearbyCore.Value);
			if (Vector2.Distance(player.Center, corePos) > 80f)
				return true;

			CurrentPrompt = PromptContext.Core;
			CurrentPromptTopLeft = nearbyCore.Value;
			CurrentPromptOptionsMask = (1 << 1) | (1 << 2);
			if ((CurrentPromptOptionsMask & (1 << SelectedPromptOption)) == 0)
				SelectedPromptOption = 1;

			Color color1 = SelectedPromptOption == 1 ? Color.Yellow : Color.White;
			Color color2 = SelectedPromptOption == 2 ? Color.Yellow : Color.White;
			string text = "1 选择：开始供电";
			Vector2 size = Terraria.UI.Chat.ChatManager.GetStringSize(FontAssets.MouseText.Value, text, Vector2.One);

			Vector2 pos = new Vector2(Main.screenWidth - size.X - 60f, Main.screenHeight * 0.72f);
			Utils.DrawBorderString(Main.spriteBatch, text, pos, color1);

			string storageText = "2 选择：打开仓储";
			Vector2 storageSize = Terraria.UI.Chat.ChatManager.GetStringSize(FontAssets.MouseText.Value, storageText, Vector2.One);
			Vector2 storagePos = new Vector2(Main.screenWidth - storageSize.X - 60f, Main.screenHeight * 0.72f + size.Y + 6f);
			Utils.DrawBorderString(Main.spriteBatch, storageText, storagePos, color2);

			string confirmTextCore = "F键确认";
			Vector2 confirmSizeCore = Terraria.UI.Chat.ChatManager.GetStringSize(FontAssets.MouseText.Value, confirmTextCore, Vector2.One);
			Vector2 confirmPosCore = new Vector2(Main.screenWidth - confirmSizeCore.X - 60f, storagePos.Y + storageSize.Y + 4f);
			Utils.DrawBorderString(Main.spriteBatch, confirmTextCore, confirmPosCore, Color.White);
			return true;
		}

		public static Vector2 GetIntegratedCoreInteractWorld(Point coreTopLeft)
		{
			int type = ModContent.TileType<IntegratedCoreTile>();
			int widthTiles = TileObjectData.GetTileData(type, 0)?.Width ?? 12;
			int heightTiles = TileObjectData.GetTileData(type, 0)?.Height ?? 19;
			return new Vector2(
				(coreTopLeft.X + widthTiles * 0.5f) * 16f,
				(coreTopLeft.Y + heightTiles - 1 + 0.5f) * 16f);
		}

		internal static int CycleOption(int current, int dir, int optionsMask)
		{
			if (dir == 0)
				return current;
			if (optionsMask == 0)
				return current;

			int step = dir > 0 ? 1 : -1;
			int next = current;
			for (int i = 0; i < 3; i++)
			{
				next += step;
				if (next < 1) next = 3;
				if (next > 3) next = 1;
				if ((optionsMask & (1 << next)) != 0)
					return next;
			}
			return current;
		}

		private static void DrawPowerRangeToggleButton()
		{
			const float size = 32f;
			Vector2 pos = new Vector2(Main.screenWidth - 225f, 138f); //电力传输模式按钮位置
			Rectangle hitbox = new Rectangle((int)pos.X, (int)pos.Y, (int)size, (int)size);

			bool hovering = hitbox.Contains(Main.mouseX, Main.mouseY);
			if (hovering)
			{
				Main.LocalPlayer.mouseInterface = true;
				Main.blockMouse = true;
				string mode = IndustrialMode ? "工业模式：开" : "工业模式：关";
				string range = ShowPowerRange ? "供电范围：显示" : "供电范围：隐藏";
				Main.instance.MouseText(mode + "\n" + range);

				if (Main.mouseLeft && Main.mouseLeftRelease)
				{
					IndustrialMode = !IndustrialMode;
					var cfg = ModContent.GetInstance<EndfieldClientConfig>();
					cfg.IndustrialMode = IndustrialMode;
					cfg.SaveChanges();
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
				if (Main.mouseRight && Main.mouseRightRelease)
				{
					ShowPowerRange = !ShowPowerRange;
					var cfg = ModContent.GetInstance<EndfieldClientConfig>();
					cfg.ShowPowerRange = ShowPowerRange;
					cfg.SaveChanges();
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
			}

			Asset<Texture2D> icon;
			if (!IndustrialMode)
				icon = hovering ? _powerRangeIconOffHover : _powerRangeIconOff;
			else
				icon = hovering ? _powerRangeIconOnHover : _powerRangeIconOn;

			if (icon != null)
				Main.spriteBatch.Draw(icon.Value, hitbox, Color.White);
		}

		private static int GetDrawYOffsetPx(int tileType)
		{
			return TileObjectData.GetTileData(tileType, 0)?.DrawYOffset ?? 0;
		}

		private static int GetFrameStepPx(int tileType)
		{
			var data = TileObjectData.GetTileData(tileType, 0);
			int w = data?.CoordinateWidth ?? 16;
			int pad = data?.CoordinatePadding ?? 2;
			int step = w + pad;
			if (step <= 0)
				step = 18;
			return step;
		}

		public static Vector2 GetIntegratedCoreTopCenterWorld(Point coreTopLeft)
		{
			int type = ModContent.TileType<IntegratedCoreTile>();
			int widthTiles = TileObjectData.GetTileData(type, 0)?.Width ?? 12;
			int drawYOffset = GetDrawYOffsetPx(type);
			return new Vector2(
				(coreTopLeft.X + widthTiles * 0.5f) * 16f,
				coreTopLeft.Y * 16f + drawYOffset);
		}

		public static Vector2 GetRepeaterTopCenterWorld(Point repeaterTopLeft)
		{
			int type = ModContent.TileType<PowerPostTile>();
			int widthTiles = TileObjectData.GetTileData(type, 0)?.Width ?? 4;
			int drawYOffset = GetDrawYOffsetPx(type);
			return new Vector2(
				(repeaterTopLeft.X + widthTiles * 0.5f) * 16f,
				repeaterTopLeft.Y * 16f + drawYOffset);
		}

		public static Vector2 GetRepeaterInteractWorld(Point repeaterTopLeft)
		{
			int type = ModContent.TileType<PowerPostTile>();
			int widthTiles = TileObjectData.GetTileData(type, 0)?.Width ?? 4;
			int drawYOffset = GetDrawYOffsetPx(type);
			return new Vector2(
				(repeaterTopLeft.X + widthTiles * 0.5f) * 16f,
				(repeaterTopLeft.Y + RepeaterInteractLocalYTiles) * 16f + drawYOffset);
		}

		public static void AddPoweredLink(Point coreTopLeft, Point repeaterTopLeft)
		{
			PoweredLink link = new PoweredLink(coreTopLeft, repeaterTopLeft);
			if (!_links.Contains(link))
				_links.Add(link);
		}

		public static bool HasPoweredLink(Point coreTopLeft, Point repeaterTopLeft)
		{
			return _links.Contains(new PoweredLink(coreTopLeft, repeaterTopLeft));
		}

		public static bool TryAddPoweredLink(Point coreTopLeft, Point repeaterTopLeft)
		{
			PoweredLink link = new PoweredLink(coreTopLeft, repeaterTopLeft);
			if (_links.Contains(link))
				return false;
			_links.Add(link);
			return true;
		}

		private static void DrawRepeatedTexture(Texture2D tex, Vector2 startWorld, Vector2 endWorld, Color color)
		{
			Vector2 diff = endWorld - startWorld;
			float len = diff.Length();
			if (len <= 0.1f)
				return;

			Vector2 dir = diff / len;
			float rot = dir.ToRotation();
			float step = Math.Max(4f, tex.Width);

			for (float t = 0f; t <= len; t += step)
			{
				Vector2 worldPos = startWorld + dir * t;
				Vector2 screenPos = worldPos - Main.screenPosition;
				Main.spriteBatch.Draw(tex, screenPos, null, color, rot, new Vector2(tex.Width * 0.5f, tex.Height * 0.5f), 1f, SpriteEffects.None, 0f);
			}
		}

		private static void DrawWirePath(Texture2D tex, System.Collections.Generic.IReadOnlyList<Vector2> points, Vector2 endWorld, Color color, float scrollPixels)
		{
			if (points == null || points.Count == 0)
				return;

			float step = Math.Max(4f, tex.Width);
			float phase = scrollPixels % step;
			float totalLen = 0f;
			for (int i = 1; i <= points.Count; i++)
			{
				Vector2 a = points[i - 1];
				Vector2 b = (i < points.Count) ? points[i] : endWorld;
				totalLen += Vector2.Distance(a, b);
			}
			if (totalLen <= 0.1f)
				return;

			Vector2 segStart = points[0];
			float globalStart = 0f;
			for (int i = 1; i <= points.Count; i++)
			{
				Vector2 segEnd = (i < points.Count) ? points[i] : endWorld;
				Vector2 diff = segEnd - segStart;
				float len = diff.Length();
				if (len > 0.1f)
				{
					Vector2 dir = diff / len;
					float rot = dir.ToRotation();
					float n = (float)System.Math.Ceiling((globalStart - phase) / step);
					float global = phase + n * step;
					float globalEnd = globalStart + len;
					for (; global <= globalEnd; global += step)
					{
						if (global < 0f || global > totalLen)
							continue;

						float fadeLen = step;
						float a0 = MathHelper.Clamp(global / fadeLen, 0f, 1f);
						float a1 = MathHelper.Clamp((totalLen - global) / fadeLen, 0f, 1f);
						float alpha = MathHelper.SmoothStep(0f, 1f, a0) * MathHelper.SmoothStep(0f, 1f, a1);
						if (alpha <= 0.001f)
							continue;

						float t = global - globalStart;
						Vector2 worldPos = segStart + dir * t;
						Vector2 screenPos = worldPos - Main.screenPosition;
						Color c = color * alpha;
						Main.spriteBatch.Draw(tex, screenPos, null, c, rot, new Vector2(tex.Width * 0.5f, tex.Height * 0.5f), 1f, SpriteEffects.None, 0f);
					}

					globalStart = globalEnd;
				}
				segStart = segEnd;
			}
		}

		public static Point? FindNearbyIntegratedCore(Player player)
		{
			Point playerTile = player.Center.ToTileCoordinates();
			const int scanRadius = 20;
			int type = ModContent.TileType<IntegratedCoreTile>();
			int step = GetFrameStepPx(type);

			for (int dx = -scanRadius; dx <= scanRadius; dx++)
			{
				for (int dy = -scanRadius; dy <= scanRadius; dy++)
				{
					int i = playerTile.X + dx;
					int j = playerTile.Y + dy;
					if (!WorldGen.InWorld(i, j, 10))
						continue;

					Tile tile = Framing.GetTileSafely(i, j);
					if (!tile.HasTile || tile.TileType != type)
						continue;

					int localX = tile.TileFrameX / step;
					int localY = tile.TileFrameY / step;
					int topLeftX = i - localX;
					int topLeftY = j - localY;
					return new Point(topLeftX, topLeftY);
				}
			}

			return null;
		}

		// 新版集成核心无动画，单帧高度 = 19*16 + 18*1 = 322px
		private const int IntegratedCoreTileFrameHeightPx = 322;

		public static Point? FindNearbyRepeater(Player player)
		{
			Point playerTile = player.Center.ToTileCoordinates();
			const int scanRadius = 20;
			int type = ModContent.TileType<PowerPostTile>();
			int step = GetFrameStepPx(type);

			for (int dx = -scanRadius; dx <= scanRadius; dx++)
			{
				for (int dy = -scanRadius; dy <= scanRadius; dy++)
				{
					int i = playerTile.X + dx;
					int j = playerTile.Y + dy;
					if (!WorldGen.InWorld(i, j, 10))
						continue;

					Tile tile = Framing.GetTileSafely(i, j);
					if (!tile.HasTile || tile.TileType != type)
						continue;

					int topLeftX = i - (tile.TileFrameX / step);
					int topLeftY = j - (tile.TileFrameY / step);
					return new Point(topLeftX, topLeftY);
				}
			}

			return null;
		}
	}
}
