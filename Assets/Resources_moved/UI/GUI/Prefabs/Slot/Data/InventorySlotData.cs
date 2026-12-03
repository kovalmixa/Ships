using Assets.Entity.StatMods;
using Assets.Resources_moved.Common.ContainerComponents;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data
{
    [Serializable]
    public class InventoryItemData : SlotItemData, IInventorySlotData
    {
        [SerializeField] private InventoryOptions inventoryOptions;
        [SerializeField] private List<ModUnit> mods = new();
        [SerializeField] private int quantity;

        public InventoryOptions InventoryOptions => inventoryOptions;
        public IReadOnlyList<ModUnit> Mods => mods;
        public int Quantity => quantity;
        public event Action OnQuantityChanged;

        #region Construction

        public InventoryItemData() { }

        public InventoryItemData(GeneralOptions general, InventoryOptions options,
            IEnumerable<ModUnit> mods = null, int quantity = 1) : base(general)
        {
            inventoryOptions = options;
            if (mods != null)
                foreach (var mod in mods) this.mods.Add(new ModUnit(mod));
            this.quantity = ClampQuantity(quantity);
        }

        public InventoryItemData(InventoryItemData other)
            : this(Require(other).General, other.inventoryOptions, other.mods, other.quantity) { }

        private static InventoryItemData Require(InventoryItemData other)
            => other ?? throw new ArgumentNullException(nameof(other));

        #endregion

        public bool CanStackWith(IInventorySlotData other)
        {
            if (other == null) return false;
            if (General.nameId != other.General.nameId) return false;
            if (!inventoryOptions.Equals(other.InventoryOptions)) return false;
            return AreModsEqual(mods, other.Mods);
        }

        private static bool AreModsEqual(IReadOnlyList<ModUnit> a, IReadOnlyList<ModUnit> b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null) return false;
            return a.Count == b.Count;
        }

        #region Quantity mutators

        private int ClampQuantity(int value) => Mathf.Clamp(value, 0, inventoryOptions.MaxStackSize);

        public void SetQuantity(int value)
        {
            quantity = ClampQuantity(value);
            OnQuantityChanged?.Invoke();
        }

        public int AddQuantity(int amount)
        {
            if (amount <= 0) return 0;
            int space = Mathf.Max(0, inventoryOptions.MaxStackSize - quantity);
            int added = Mathf.Min(amount, space);
            quantity += added;
            OnQuantityChanged?.Invoke();
            return amount - added;
        }

        public int RemoveQuantity(int amount)
        {
            if (amount <= 0) return 0;
            int removed = Mathf.Min(amount, quantity);
            quantity -= removed;
            OnQuantityChanged?.Invoke();
            return removed;
        }

        #endregion
    }
}
