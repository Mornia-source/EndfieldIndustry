using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.Enums;
using EndfieldIndustry.TileEntities;
using EndfieldIndustry.UI;
using EndfieldIndustry.Systems;

namespace EndfieldIndustry.Tiles
{
	public class SeedHarvesterTile : ModTile
	{
		public override string Texture => "EndfieldIndustry/Content/Images/Item/采种机_P_gap1";

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = true;
			
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.Width = 7;
			TileObjectData.newTile.Height = 4;
			TileObjectData.newTile.Origin = new Point16(3, 3);
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinatePadding = 1;
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16, 16 };
			TileObjectData.newTile.StyleHorizontal = true;
			TileObjectData.newTile.Direction = TileObjectDirection.PlaceRight;
			
			// 核心修复：先设置钩子，再复制给 Alternate
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<SeedHarvesterTE>().Generic_HookPostPlaceMyPlayer;
			
			TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
			TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceLeft;
			TileObjectData.addAlternate(1);
			
			TileObjectData.addTile(Type);
			
			RegisterItemDrop(ModContent.ItemType<Items.SeedHarvesterItem>());
			AddMapEntry(new Color(220, 220, 220), CreateMapEntryName());
			DustType = DustID.Stone;
			HitSound = SoundID.Tink;
		}

		public override bool RightClick(int i, int j)
		{
			Tile tile = Framing.GetTileSafely(i, j);
			MachinePlacementHelper.GetTopLeftFromTileFrame(i, j, tile, 7, out int topLeftX, out int topLeftY, out _);
			MachineUISystem.Open(MachineKind.SeedHarvester, new Point16(topLeftX, topLeftY));
			return true;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient) return;
			Point16 pos = new Point16(i, j);
			if (TileEntity.ByPosition.TryGetValue(pos, out var te) && te is SeedHarvesterTE m)
			{
				var source = new EntitySource_TileBreak(i, j);
				if (m.Input != null && !m.Input.IsAir) Item.NewItem(source, i * 16, j * 16, 7 * 16, 4 * 16, m.Input.type, m.Input.stack);
				if (m.Output != null && !m.Output.IsAir) Item.NewItem(source, i * 16, j * 16, 7 * 16, 4 * 16, m.Output.type, m.Output.stack);
				m.Kill(pos.X, pos.Y);
			}
		}

		public override void NearbyEffects(int i, int j, bool closer)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient) return;
			Tile tile = Framing.GetTileSafely(i, j);
			MachinePlacementHelper.GetTopLeftFromTileFrame(i, j, tile, 7, out int topLeftX, out int topLeftY, out _);
			if (i != topLeftX || j != topLeftY) return;
			Point16 pos = new Point16(topLeftX, topLeftY);
			if (!TileEntity.ByPosition.ContainsKey(pos))
				ModContent.GetInstance<SeedHarvesterTE>().Place(pos.X, pos.Y);
		}

		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch) => GapTileDrawHelper.Draw(Type, i, j, spriteBatch, 7, 4);
		public override bool PreDrawPlacementPreview(int i, int j, SpriteBatch spriteBatch, ref Rectangle frame, ref Vector2 position, ref Color color, bool validPlacement, ref SpriteEffects spriteEffects)
			=> GapTileDrawHelper.DrawPreview(Type, i, j, spriteBatch, frame, color, spriteEffects, 7, 4);
	}
}
