using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using EndfieldIndustry.Items.Equipment;

namespace EndfieldIndustry.Players
{
	public class EquipmentGroupPlayer : ModPlayer
	{
		public Item[] EquipmentGroupSlots;
		internal bool StardustGuardianDamageBoost;
		private int _stardustEquipmentGroupCount;

		public override void Initialize()
		{
			EquipmentGroupSlots = new Item[4];
			for (int i = 0; i < EquipmentGroupSlots.Length; i++)
			{
				EquipmentGroupSlots[i] = new Item();
				EquipmentGroupSlots[i].SetDefaults(0);
			}
		}

		public override void SaveData(TagCompound tag)
		{
			TagCompound slots = new TagCompound();
			for (int i = 0; i < EquipmentGroupSlots.Length; i++)
				slots[$"S{i}"] = ItemIO.Save(EquipmentGroupSlots[i]);
			tag["EquipmentGroupSlots"] = slots;
		}

		public override void LoadData(TagCompound tag)
		{
			if (!tag.ContainsKey("EquipmentGroupSlots"))
				return;
			TagCompound slots = tag.GetCompound("EquipmentGroupSlots");
			EquipmentGroupSlots ??= new Item[4];
			for (int i = 0; i < EquipmentGroupSlots.Length; i++)
			{
				EquipmentGroupSlots[i] = slots.ContainsKey($"S{i}") ? ItemIO.Load(slots.GetCompound($"S{i}")) : new Item();
				if (EquipmentGroupSlots[i] != null && EquipmentGroupSlots[i].type == 0)
					EquipmentGroupSlots[i].SetDefaults(0);
			}
		}

		public override void ResetEffects()
		{
			StardustGuardianDamageBoost = false;
			_stardustEquipmentGroupCount = 0;
		}

		public override void UpdateEquips()
		{
			if (EquipmentGroupSlots == null)
				return;

			int stardustCount = 0;
			for (int i = 0; i < EquipmentGroupSlots.Length; i++)
			{
				Item item = EquipmentGroupSlots[i];
				if (item == null || item.IsAir)
					continue;

				Player.GrantPrefixBenefits(item);
				Player.ApplyEquipFunctional(item, hideVisual: false);

				if (IsStardustEquipmentGroupItem(item))
					stardustCount++;
			}
			_stardustEquipmentGroupCount = stardustCount;

			if (stardustCount >= 1)
				Player.GetDamage(DamageClass.Summon) += 0.05f;

			if (stardustCount >= 3)
			{
				Player.maxMinions += 1;
				Player.GetDamage(DamageClass.Summon) += 0.10f;
				Player.whipRangeMultiplier += 0.10f;
				StardustGuardianDamageBoost = true;
			}
		}

		private static bool IsStardustEquipmentGroupItem(Item item)
		{
			if (item == null || item.IsAir)
				return false;
			int t = item.type;
			return t == ModContent.ItemType<StardustWaistguard>()
				|| t == ModContent.ItemType<StardustLightArmor>()
				|| t == ModContent.ItemType<StardustGauntlet>();
		}
	}
}
