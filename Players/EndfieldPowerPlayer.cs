using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameInput;
using EndfieldIndustry.Systems;
using Microsoft.Xna.Framework.Input;
using Terraria.DataStructures;

namespace EndfieldIndustry.Players
{
	public class EndfieldPowerPlayer : ModPlayer
	{
		public bool Powering;
		public Point? ActiveCoreTile;
		public readonly List<Vector2> WirePoints = new();
		private Vector2 _lastSafeCenter;

		public override void Initialize()
		{
			Powering = false;
			ActiveCoreTile = null;
			WirePoints.Clear();
			_lastSafeCenter = Vector2.Zero;
		}

		public override void UpdateDead()
		{
			Powering = false;
			ActiveCoreTile = null;
			WirePoints.Clear();
			_lastSafeCenter = Vector2.Zero;
		}

		public override void PreUpdateMovement()
		{
			TryPreventStandingOnConveyorJunctions();
		}

		private void TryPreventStandingOnConveyorJunctions()
		{
			if (Player == null)
				return;
			if (Player.dead)
				return;
			if (Player.wet)
				return;
			// 只在“看起来处于站立状态”时处理，避免影响跳跃/下落。
			if (Player.velocity.Y != 0f)
				return;
			if (!Player.controlDown && Player.gravDir == 1f)
			{
				// ok
			}

			// 检测脚下两个落脚点的 tile。
			int leftI = (int)((Player.position.X + 2f) / 16f);
			int rightI = (int)((Player.position.X + Player.width - 2f) / 16f);
			int j = (int)((Player.position.Y + Player.height + 1f) / 16f);

			if (IsConveyorJunction(leftI, j) || IsConveyorJunction(rightI, j))
			{
				// 让玩家“站不住”而是掉下去。
				Player.position.Y += 1f;
				Player.velocity.Y = 0.1f;
				Player.fallStart = (int)(Player.position.Y / 16f);
			}
		}

		private static bool IsConveyorJunction(int i, int j)
		{
			if (!WorldGen.InWorld(i, j, 2))
				return false;
			if (!ConveyorLayerSystem.Has(i, j))
				return false;

			int mask = ConveyorLayerSystem.GetConnectionMask(i, j);

			// 允许站立：孤立/端点/直线。
			if (mask == 0)
				return false;
			if (mask == 10 || mask == 5)
				return false;
			if (mask == 1 || mask == 2 || mask == 4 || mask == 8)
				return false;

			// 其余为拐角/三通/十字。
			return true;
		}

		public override void PostUpdate()
		{
			if (!Powering)
				return;

			TryTrimWireToPlayer(Player.Center);

			float wireTiles = GetCurrentWireLengthTiles(Player.Center);
			if (wireTiles > 280f)
			{
				StopPower();
				if (Main.netMode != NetmodeID.Server)
					Main.NewText("电线已断开", Microsoft.Xna.Framework.Color.OrangeRed);
				return;
			}

			Vector2 pos = Player.Center;
			if (WirePoints.Count == 0)
			{
				WirePoints.Add(pos);
				return;
			}

			if (Vector2.DistanceSquared(WirePoints[^1], pos) >= 16f * 16f)
				WirePoints.Add(pos);
		}

		private void TryTrimWireToPlayer(Vector2 playerCenter)
		{
			if (WirePoints.Count < 3)
				return;

			const float snapDist = 8f;
			float snapDistSq = snapDist * snapDist;

			for (int segEnd = WirePoints.Count - 2; segEnd >= 1; segEnd--)
			{
				Vector2 a = WirePoints[segEnd - 1];
				Vector2 b = WirePoints[segEnd];
				Vector2 closest = ClosestPointOnSegment(playerCenter, a, b);
				if (Vector2.DistanceSquared(playerCenter, closest) <= snapDistSq)
				{
					WirePoints[segEnd] = closest;
					if (WirePoints.Count - 1 > segEnd)
						WirePoints.RemoveRange(segEnd + 1, WirePoints.Count - (segEnd + 1));
					return;
				}
			}
		}

		private static Vector2 ClosestPointOnSegment(Vector2 p, Vector2 a, Vector2 b)
		{
			Vector2 ab = b - a;
			float abLenSq = ab.LengthSquared();
			if (abLenSq <= 0.0001f)
				return a;

			float t = Vector2.Dot(p - a, ab) / abLenSq;
			if (t < 0f)
				t = 0f;
			else if (t > 1f)
				t = 1f;

			return a + ab * t;
		}

		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (Player.whoAmI != Main.myPlayer)
				return;

			static bool JustPressed(Keys k) => Main.keyState.IsKeyDown(k) && Main.oldKeyState.IsKeyUp(k);
			bool pressed1 = JustPressed(Keys.D1) || JustPressed(Keys.NumPad1);
			bool pressed2 = JustPressed(Keys.D2) || JustPressed(Keys.NumPad2);
			bool pressed3 = JustPressed(Keys.D3) || JustPressed(Keys.NumPad3);
			bool pressedF = (EndfieldKeybinds.StartPower != null && EndfieldKeybinds.StartPower.JustPressed)
				|| JustPressed(Keys.F);

			// 数字键仅在“提示出现时”用于选择；F 键确认执行。
			if (EndfieldPowerSystem.CurrentPrompt != EndfieldPowerSystem.PromptContext.None)
			{
				if (pressed1 && (EndfieldPowerSystem.CurrentPromptOptionsMask & (1 << 1)) != 0)
					EndfieldPowerSystem.SelectedPromptOption = 1;
				else if (pressed2 && (EndfieldPowerSystem.CurrentPromptOptionsMask & (1 << 2)) != 0)
					EndfieldPowerSystem.SelectedPromptOption = 2;
				else if (pressed3 && (EndfieldPowerSystem.CurrentPromptOptionsMask & (1 << 3)) != 0)
					EndfieldPowerSystem.SelectedPromptOption = 3;

				int scroll = PlayerInput.ScrollWheelDeltaForUI / 120;
				if (scroll != 0)
				{
					EndfieldPowerSystem.SelectedPromptOption = EndfieldPowerSystem.CycleOption(
						EndfieldPowerSystem.SelectedPromptOption,
						scroll,
						EndfieldPowerSystem.CurrentPromptOptionsMask);
				}

				if (pressedF)
				{
					if (EndfieldPowerSystem.CurrentPrompt == EndfieldPowerSystem.PromptContext.Core)
					{
						if (EndfieldPowerSystem.SelectedPromptOption == 1)
						{
							Point coreTopLeft = EndfieldPowerSystem.CurrentPromptTopLeft;
							Vector2 corePos = EndfieldPowerSystem.GetIntegratedCoreInteractWorld(coreTopLeft);
							if (Vector2.Distance(Player.Center, corePos) <= 80f)
							{
								StartPower(coreTopLeft);
								if (Main.netMode != NetmodeID.Server)
									Main.NewText("开始供电", Microsoft.Xna.Framework.Color.LightGreen);
							}
						}
						else if (EndfieldPowerSystem.SelectedPromptOption == 2)
						{
							Point coreTopLeft = EndfieldPowerSystem.CurrentPromptTopLeft;
							Vector2 corePos = EndfieldPowerSystem.GetIntegratedCoreInteractWorld(coreTopLeft);
							if (Vector2.Distance(Player.Center, corePos) <= 80f)
							{
								CoreStorageUISystem.Open(new Point16(coreTopLeft.X, coreTopLeft.Y));
							}
						}
					}
					else if (EndfieldPowerSystem.CurrentPrompt == EndfieldPowerSystem.PromptContext.Repeater)
					{
						if (EndfieldPowerSystem.SelectedPromptOption == 1 && EndfieldPowerSystem.CurrentPromptCanComplete && ActiveCoreTile.HasValue)
						{
							Point repTopLeft = EndfieldPowerSystem.CurrentPromptTopLeft;
							Vector2 repPos = EndfieldPowerSystem.GetRepeaterInteractWorld(repTopLeft);
							if (Vector2.Distance(Player.Center, repPos) <= 80f)
							{
								bool added = EndfieldPowerSystem.TryAddPoweredLink(ActiveCoreTile.Value, repTopLeft);
								if (!added)
								{
									if (Main.netMode != NetmodeID.Server)
										Main.NewText("已与此设备连接！", Microsoft.Xna.Framework.Color.Orange);
									return;
								}
								StopPower();
								if (Main.netMode != NetmodeID.Server)
									Main.NewText("电力传输完成", Microsoft.Xna.Framework.Color.LightGreen);
							}
						}
					}
				}
			}

			// O 键取消电力传输
			if (Powering)
			{
				bool pressedCancel = JustPressed(Keys.O);
				if (pressedCancel)
				{
					StopPower();
					if (Main.netMode != NetmodeID.Server)
						Main.NewText("已取消电力传输", Microsoft.Xna.Framework.Color.Orange);
					return;
				}
			}
		}

		public void StartPower(Point coreTile)
		{
			Powering = true;
			ActiveCoreTile = coreTile;
			WirePoints.Clear();
			_lastSafeCenter = Player.Center;
			WirePoints.Add(Player.Center);
		}

		public void StopPower()
		{
			Powering = false;
			ActiveCoreTile = null;
			WirePoints.Clear();
			_lastSafeCenter = Vector2.Zero;
		}

		public static Vector2 GetCoreAnchorWorld(Point coreTile)
		{
			return new Vector2((coreTile.X + 8.5f) * 16f, (coreTile.Y + 23f) * 16f);
		}

		public float GetCurrentWireLengthTiles(Vector2 currentPlayerCenter)
		{
			if (WirePoints.Count == 0)
				return 0f;

			float len = 0f;
			for (int i = 1; i < WirePoints.Count; i++)
				len += Vector2.Distance(WirePoints[i - 1], WirePoints[i]);

			len += Vector2.Distance(WirePoints[^1], currentPlayerCenter);
			return len / 16f;
		}
	}
}
