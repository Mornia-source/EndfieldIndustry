using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;
using EndfieldIndustry.TileEntities;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.UI
{
	public class CloseButton : UIElement
	{
		private static Asset<Texture2D> _tex;
		private readonly System.Action _onClose;
		public CloseButton(System.Action onClose)
		{
			_onClose = onClose;
			// 必须在构造函数里订阅：子元素 Append 后不一定会再走 UIElement.OnInitialize，会导致配方一览等界面关闭无效
			OnLeftClick += (_, _) => _onClose?.Invoke();
		}
		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			_tex ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/关闭");
			if (_tex?.Value == null) return;
			CalculatedStyle dim = GetDimensions();
			bool hov = ContainsPoint(new Vector2(Main.mouseX, Main.mouseY));
			spriteBatch.Draw(_tex.Value, new Rectangle((int)dim.X, (int)dim.Y, (int)dim.Width, (int)dim.Height), hov ? Color.White : new Color(200, 200, 200));
			if (hov) Main.instance.MouseText("关闭");
		}
	}

	public enum MachineKind : byte
	{
		SeedHarvester = 1,
		Planter = 2,
		Refinery = 3,
		Shaper = 4,
		Bottler = 5,
	}

	internal class MachineUIState : UIState
	{
		private UIPanel _panel;
		private UIText _title;
		private VanillaItemSlotWrapper _slotA;
		private VanillaItemSlotWrapper _slotB;
		private VanillaItemSlotWrapper _slotC;
		private ProgressBarElement _progressBar;
		private UIText _progressText;
		private RecipeBookButton _recipeBtn;
		private HydroModeButton _hydroModeBtn;

		private MachineKind _kind;
		private SeedHarvesterTE _seed;
		private PlanterTE _planter;
		private RefineryTE _refinery;
		private ShaperTE _shaper;
		private BottlerTE _bottler;

		public void SetTarget(MachineKind kind, ModTileEntity te)
		{
			_kind = kind;
			_seed = te as SeedHarvesterTE;
			_planter = te as PlanterTE;
			_refinery = te as RefineryTE;
			_shaper = te as ShaperTE;
			_bottler = te as BottlerTE;
			UpdateLayout();
		}

		public override void OnInitialize()
		{
			_panel = new UIPanel();
			_panel.SetPadding(12);
			_panel.Width.Set(340, 0f);
			_panel.Height.Set(180, 0f);
			_panel.HAlign = 0.5f;
			_panel.VAlign = 0.5f;
			Append(_panel);

			_title = new UIText("Machine");
			_title.Top.Set(0, 0f);
			_title.Left.Set(0, 0f);
			// 为右侧「配方一览」「关闭」留出空间，避免与标题文字重叠
			_title.Width.Set(-100, 1f);
			_panel.Append(_title);

			_recipeBtn = new RecipeBookButton();
			_recipeBtn.Width.Set(22, 0f);
			_recipeBtn.Height.Set(22, 0f);
			_recipeBtn.Left.Set(-82, 1f);
			_recipeBtn.Top.Set(0f, 0f);
			_recipeBtn.OnLeftClick += (_, _) => MachineUISystem.OpenRecipeList(_kind);
			_panel.Append(_recipeBtn);

			_hydroModeBtn = new HydroModeButton(() => IsHydroModeEnabled(), () => ToggleHydroMode());
			_hydroModeBtn.Width.Set(22, 0f);
			_hydroModeBtn.Height.Set(22, 0f);
			_hydroModeBtn.Left.Set(-54, 1f);
			_hydroModeBtn.Top.Set(0f, 0f);
			_panel.Append(_hydroModeBtn);

			_slotA = new VanillaItemSlotWrapper(GetItemA, SetItemA, context: ItemSlot.Context.BankItem, scale: 0.85f);
			_slotB = new VanillaItemSlotWrapper(GetItemB, SetItemB, context: ItemSlot.Context.BankItem, scale: 0.85f);
			_slotC = new VanillaItemSlotWrapper(GetItemC, SetItemC, context: ItemSlot.Context.BankItem, scale: 0.85f);
			_panel.Append(_slotA);
			_panel.Append(_slotB);
			_panel.Append(_slotC);

			_progressBar = new ProgressBarElement();
			_progressBar.Width.Set(-24f, 1f);
			_progressBar.Height.Set(16f, 0f);
			_progressBar.Left.Set(12f, 0f);
			_progressBar.Top.Set(-28f, 1f);
			_panel.Append(_progressBar);

			_progressText = new UIText(string.Empty);
			_progressText.Left.Set(12f, 0f);
			_progressText.Top.Set(-14f, 1f);
			_panel.Append(_progressText);

			var closeBtn = new CloseButton(() => MachineUISystem.Close());
			closeBtn.Width.Set(22, 0f); closeBtn.Height.Set(22, 0f);
			closeBtn.Left.Set(-24, 1f); closeBtn.Top.Set(0, 0f);
			_panel.Append(closeBtn);

			UpdateLayout();
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (_panel != null && _panel.ContainsPoint(new Vector2(Main.mouseX, Main.mouseY)))
				Main.LocalPlayer.mouseInterface = true;
			UpdateProgress();
		}

		private void UpdateProgress()
		{
			int ticksPerCycle = _kind switch
			{
				MachineKind.SeedHarvester => SeedHarvesterTE.TicksPerCycle,
				MachineKind.Planter => PlanterTE.TicksPerCycle,
				MachineKind.Refinery => RefineryTE.TicksPerCycle,
				MachineKind.Shaper => ShaperTE.TicksPerCycle,
				MachineKind.Bottler => BottlerTE.TicksPerCycle,
				_ => 0,
			};
			int progress = _kind switch
			{
				MachineKind.SeedHarvester => _seed?.Progress ?? 0,
				MachineKind.Planter => _planter?.Progress ?? 0,
				MachineKind.Refinery => _refinery?.Progress ?? 0,
				MachineKind.Shaper => _shaper?.Progress ?? 0,
				MachineKind.Bottler => _bottler?.Progress ?? 0,
				_ => 0,
			};
			progress = Utils.Clamp(progress, 0, ticksPerCycle);
			float percent = ticksPerCycle <= 0 ? 0f : (progress / (float)ticksPerCycle);

			bool powered = _kind switch
			{
				MachineKind.SeedHarvester when _seed != null => EndfieldPowerSystem.IsMachinePoweredHorizontal(_seed.Position.X, _seed.Position.X + SeedHarvesterTE.WidthTiles - 1),
				MachineKind.Planter when _planter != null => EndfieldPowerSystem.IsMachinePoweredHorizontal(_planter.Position.X, _planter.Position.X + PlanterTE.WidthTiles - 1),
				MachineKind.Refinery when _refinery != null => EndfieldPowerSystem.IsMachinePoweredHorizontal(_refinery.Position.X, _refinery.Position.X + RefineryTE.WidthTiles - 1),
				MachineKind.Shaper when _shaper != null => EndfieldPowerSystem.IsMachinePoweredHorizontal(_shaper.Position.X, _shaper.Position.X + ShaperTE.WidthTiles - 1),
				MachineKind.Bottler when _bottler != null => EndfieldPowerSystem.IsMachinePoweredHorizontal(_bottler.Position.X, _bottler.Position.X + BottlerTE.WidthTiles - 1),
				_ => false,
			};

			string text;
			if (!powered)
			{
				percent = 0f;
				text = "未通电";
			}
			else if (_kind == MachineKind.Bottler && (_bottler == null || (IsHydroModeEnabled() && !PipeLayerSystem.IsBottlerConnected(_bottler))))
			{
				percent = 0f;
				text = "未接入水管";
			}
			else if (_kind == MachineKind.Planter && (_planter == null || (IsHydroModeEnabled() && !PipeLayerSystem.IsPlanterConnected(_planter))))
			{
				percent = 0f;
				text = "未接入水管";
			}
			else
			{
				Item input = GetPrimaryInput();
				if (input.IsAir || input.stack <= 0)
				{
					percent = 0f;
					text = "缺少材料";
				}
				else
				{
					int remainingTicks = ticksPerCycle - progress;
					int remainingSeconds = (int)System.Math.Ceiling(remainingTicks / 60f);
					text = remainingSeconds <= 0 ? "即将完成" : ("剩余 " + remainingSeconds + " 秒");
				}
			}

			_progressBar?.SetProgress(percent);
			_progressText?.SetText(text);
		}

		private Item GetPrimaryInput() => _kind switch
		{
			MachineKind.SeedHarvester => _seed?.Input ?? new Item(),
			MachineKind.Planter => _planter?.SeedInput ?? new Item(),
			MachineKind.Refinery => _refinery?.Input ?? new Item(),
			MachineKind.Shaper => _shaper?.Input ?? new Item(),
			MachineKind.Bottler => _bottler?.Input ?? new Item(),
			_ => new Item(),
		};

		private Item GetItemA() => _kind switch
		{
			MachineKind.SeedHarvester => _seed?.Input ?? new Item(),
			MachineKind.Planter => IsHydroModeEnabled() ? (_planter?.InputTop ?? new Item()) : (_planter?.SeedInput ?? new Item()),
			MachineKind.Refinery => _refinery?.Input ?? new Item(),
			MachineKind.Shaper => _shaper?.Input ?? new Item(),
			MachineKind.Bottler => _bottler?.AdditiveInput ?? new Item(),
			_ => new Item(),
		};
		private Item GetItemB() => _kind switch
		{
			MachineKind.SeedHarvester => _seed?.Output ?? new Item(),
			MachineKind.Planter => IsHydroModeEnabled() ? (_planter?.SeedInput ?? new Item()) : (_planter?.Output ?? new Item()),
			MachineKind.Refinery => _refinery?.Output ?? new Item(),
			MachineKind.Shaper => _shaper?.Output ?? new Item(),
			MachineKind.Bottler => _bottler?.Input ?? new Item(),
			_ => new Item(),
		};
		private Item GetItemC() => _kind switch
		{
			MachineKind.Planter => _planter?.Output ?? new Item(),
			MachineKind.Bottler => _bottler?.Output ?? new Item(),
			_ => new Item(),
		};

		private void SetItemA(Item item)
		{
			switch (_kind)
			{
				case MachineKind.SeedHarvester: if (_seed != null) _seed.Input = item.Clone(); break;
				case MachineKind.Planter:
					if (_planter != null)
					{
						if (IsHydroModeEnabled()) _planter.InputTop = item.Clone();
						else _planter.SeedInput = item.Clone();
					}
					break;
				case MachineKind.Refinery: if (_refinery != null) _refinery.Input = item.Clone(); break;
				case MachineKind.Shaper: if (_shaper != null) _shaper.Input = item.Clone(); break;
				case MachineKind.Bottler: if (_bottler != null) _bottler.AdditiveInput = item.Clone(); break;
			}
			MachineUISystem.NotifySlotChanged(_kind, 0, item);
		}

		private void SetItemB(Item item)
		{
			switch (_kind)
			{
				case MachineKind.SeedHarvester: if (_seed != null) _seed.Output = item.Clone(); break;
				case MachineKind.Planter:
					if (_planter != null)
					{
						if (IsHydroModeEnabled()) _planter.SeedInput = item.Clone();
						else _planter.Output = item.Clone();
					}
					break;
				case MachineKind.Refinery: if (_refinery != null) _refinery.Output = item.Clone(); break;
				case MachineKind.Shaper: if (_shaper != null) _shaper.Output = item.Clone(); break;
				case MachineKind.Bottler: if (_bottler != null) _bottler.Input = item.Clone(); break;
			}
			MachineUISystem.NotifySlotChanged(_kind, 1, item);
		}

		private void SetItemC(Item item)
		{
			if (_kind == MachineKind.Planter && _planter != null)
				_planter.Output = item.Clone();
			else if (_kind == MachineKind.Bottler && _bottler != null)
				_bottler.Output = item.Clone();
			MachineUISystem.NotifySlotChanged(_kind, 2, item);
		}

		private void ToggleHydroMode()
		{
			if (_kind == MachineKind.Planter && _planter != null)
			{
				_planter.HydroModeEnabled = !_planter.HydroModeEnabled;
				MachineUISystem.NotifyHydroModeChanged(_kind, _planter.HydroModeEnabled);
			}
			else if (_kind == MachineKind.Bottler && _bottler != null)
			{
				_bottler.HydroModeEnabled = !_bottler.HydroModeEnabled;
				MachineUISystem.NotifyHydroModeChanged(_kind, _bottler.HydroModeEnabled);
			}
			UpdateLayout();
		}

		private bool IsHydroModeEnabled()
		{
			return _kind switch
			{
				MachineKind.Planter => _planter?.HydroModeEnabled ?? true,
				MachineKind.Bottler => _bottler?.HydroModeEnabled ?? true,
				_ => true,
			};
		}

		private void UpdateLayout()
		{
			if (_title == null) return;
			_title.SetText(_kind switch
			{
				MachineKind.SeedHarvester => "采种机",
				MachineKind.Planter => "种植机",
				MachineKind.Refinery => "精炼炉",
				MachineKind.Shaper => "塑形机",
				MachineKind.Bottler => "灌装机",
				_ => "Machine",
			});

			float baseTop = 42f;
			float leftCol = 40f;
			float rightCol = 200f;

			_slotA.IconItemTypeFunc = () => 0;
			_slotB.IconItemTypeFunc = () => 0;
			_slotC.IconItemTypeFunc = () => 0;
			_slotA.CanInteractFunc = null;
			_slotB.CanInteractFunc = null;
			_slotC.CanInteractFunc = null;

			_hydroModeBtn?.SetVisible(_kind == MachineKind.Planter || _kind == MachineKind.Bottler);

			if (_kind == MachineKind.SeedHarvester)
			{
				_panel.Height.Set(170, 0f);
				_slotA.Left.Set(leftCol, 0f); _slotA.Top.Set(baseTop, 0f);
				_slotB.Left.Set(rightCol, 0f); _slotB.Top.Set(baseTop, 0f);
				_slotC.Left.Set(-9999f, 0f); _slotC.Top.Set(-9999f, 0f);
				_slotA.ValidItemFunc = item => item.IsAir || SeedHarvesterTE.FindRecipe(item.type) != null;
				_slotB.ValidItemFunc = item => item.IsAir;
			}
			else if (_kind == MachineKind.Planter)
			{
				bool hydroOn = IsHydroModeEnabled();
				if (hydroOn)
				{
					_panel.Height.Set(210, 0f);
					_slotA.Left.Set(leftCol, 0f); _slotA.Top.Set(baseTop, 0f);
					_slotB.Left.Set(leftCol, 0f); _slotB.Top.Set(baseTop + 56f, 0f);
					_slotC.Left.Set(rightCol, 0f); _slotC.Top.Set(baseTop + 28f, 0f);
					_slotA.ValidItemFunc = item => item.IsAir;
					_slotA.CanInteractFunc = () => false;
					_slotA.IconItemTypeFunc = () => (_planter != null && PipeLayerSystem.IsPlanterConnected(_planter)) ? ModContent.ItemType<Items.WaterStationIconItem>() : 0;
					_slotB.ValidItemFunc = item => item.IsAir || PlanterTE.FindRecipe(item.type) != null;
					_slotC.ValidItemFunc = item => item.IsAir;
				}
				else
				{
					_panel.Height.Set(170, 0f);
					_slotA.Left.Set(leftCol, 0f); _slotA.Top.Set(baseTop, 0f);
					_slotB.Left.Set(rightCol, 0f); _slotB.Top.Set(baseTop, 0f);
					_slotC.Left.Set(-9999f, 0f); _slotC.Top.Set(-9999f, 0f);
					_slotA.ValidItemFunc = item => item.IsAir || PlanterTE.FindRecipe(item.type) != null;
					_slotB.ValidItemFunc = item => item.IsAir;
				}
			}
			else if (_kind == MachineKind.Bottler)
			{
				_panel.Height.Set(210, 0f);
				_slotA.Left.Set(leftCol, 0f); _slotA.Top.Set(baseTop, 0f);
				_slotB.Left.Set(leftCol, 0f); _slotB.Top.Set(baseTop + 56f, 0f);
				_slotC.Left.Set(rightCol, 0f); _slotC.Top.Set(baseTop + 28f, 0f);
				_slotA.ValidItemFunc = item => item.IsAir || item.type == ModContent.ItemType<Items.ArtificialLensItem>();
				_slotA.IconItemTypeFunc = () => 0;
				_slotB.ValidItemFunc = item => item.IsAir || item.type == ItemID.Bottle || item.type == ItemID.BottledWater;
				_slotC.ValidItemFunc = item => item.IsAir;
			}
			else
			{
				_panel.Height.Set(170, 0f);
				_slotA.Left.Set(leftCol, 0f); _slotA.Top.Set(baseTop, 0f);
				_slotB.Left.Set(rightCol, 0f); _slotB.Top.Set(baseTop, 0f);
				_slotC.Left.Set(-9999f, 0f); _slotC.Top.Set(-9999f, 0f);
				_slotA.ValidItemFunc = item => item.IsAir || (_kind == MachineKind.Refinery ? RefineryTE.FindRecipe(item.type) != null : ShaperTE.FindRecipe(item.type) != null);
				_slotB.ValidItemFunc = item => item.IsAir;
			}
			Recalculate();
		}

		private class HydroModeButton : UIElement
		{
			private static Asset<Texture2D> _tex;
			private readonly System.Func<bool> _isOn;
			private readonly System.Action _onToggle;
			private bool _visible = true;

			public HydroModeButton(System.Func<bool> isOn, System.Action onToggle)
			{
				_isOn = isOn;
				_onToggle = onToggle;
				OnLeftClick += (_, _) => _onToggle?.Invoke();
			}

			public void SetVisible(bool visible)
			{
				_visible = visible;
				IgnoresMouseInteraction = !visible;
			}

			protected override void DrawSelf(SpriteBatch spriteBatch)
			{
				if (!_visible)
					return;
				_tex ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/水培模式");
				if (_tex?.Value == null) return;
				CalculatedStyle dim = GetDimensions();
				bool hov = ContainsPoint(new Vector2(Main.mouseX, Main.mouseY));
				bool on = _isOn?.Invoke() ?? true;
				Color col = on ? Color.White : new Color(145, 145, 145);
				if (hov) col = Color.White;
				spriteBatch.Draw(_tex.Value, new Rectangle((int)dim.X, (int)dim.Y, (int)dim.Width, (int)dim.Height), col);
				if (hov) Main.instance.MouseText(on ? "水培模式：开" : "水培模式：关");
			}
		}

		private class RecipeBookButton : UIElement
		{
			private static Asset<Texture2D> _tex;
			protected override void DrawSelf(SpriteBatch spriteBatch)
			{
				_tex ??= ModContent.Request<Texture2D>("EndfieldIndustry/Content/Images/Item/配方一览");
				if (_tex?.Value == null) return;
				CalculatedStyle dim = GetDimensions();
				bool hov = ContainsPoint(new Vector2(Main.mouseX, Main.mouseY));
				Color col = hov ? Color.White : new Color(180, 180, 180);
				spriteBatch.Draw(_tex.Value, new Rectangle((int)dim.X, (int)dim.Y, (int)dim.Width, (int)dim.Height), col);
				if (hov) Main.instance.MouseText("配方一览");
			}
		}
	}
}
