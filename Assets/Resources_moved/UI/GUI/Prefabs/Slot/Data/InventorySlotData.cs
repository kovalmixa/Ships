using Assets.Entity.StatMods;
using Assets.Resources_moved.Common.ContainerComponents;
using System;
using System.Collections.Generic;

namespace Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data
{
    [Serializable]
    public class InventoryItemData : SlotItemData, IInventorySlotData
    {
        public InventoryOptions inventoryOptions;
        public List<ModUnit> mods = new List<ModUnit>();
        public int quantity;

        InventoryOptions IInventorySlotData.InventoryOptions => inventoryOptions;
        List<ModUnit> IInventorySlotData.Mods => mods;

        public InventoryItemData() { }

        public InventoryItemData(InventoryItemData other) : base(other.general)
        {
            if (other == null) return;
            inventoryOptions = other.inventoryOptions;
            inventoryOptions.SetupMaxStackSize();
            quantity = other.quantity;
            if (other.mods != null)
            {
                foreach (var mod in other.mods)
                    mods.Add(new ModUnit(mod));
            }
        }

        public bool CanStackWith(InventoryItemData other)
        {
            if (other == null) return false;
            if (!base.IsSameType(other)) return false;
            if (!inventoryOptions.Equals(other.inventoryOptions)) return false;
            if (!AreModsEqual(this.mods, other.mods)) return false;
            return true;
        }

        private bool AreModsEqual(List<ModUnit> listA, List<ModUnit> listB)
        {
            if (ReferenceEquals(listA, listB)) return true;
            if (listA == null || listB == null) return false;
            if (listA.Count != listB.Count) return false;
            return listA.Count == listB.Count;
        }

        public int AddQuantityWithResidual(int amount)
        {
            quantity = Math.Min(quantity + amount, inventoryOptions.MaxStackSize);
            return amount - quantity;
        }

    }
}