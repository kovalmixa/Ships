using Assets.Entity.StatMods;
using Assets.Global.Enums;
using Assets.Resources_moved.Common.ContainerComponents;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data
{
    [Serializable]
    public class InventoryItemData : SlotItemData, IInventorySlotData
    {
        [SerializeField] private InventoryOptions _inventoryOptions;
        [SerializeField] private List<ModUnit> _mods = new();
        [SerializeField] private ItemRarity _rarity;
        [SerializeField] private int _quantity;

        public InventoryOptions InventoryOptions => _inventoryOptions;
        public IReadOnlyList<ModUnit> Mods => _mods;
        public ItemRarity Rarity => _rarity;
        public int Quantity => _quantity;

        public event Action OnQuantityChanged;

        #region Construction

        public InventoryItemData() { }

        public InventoryItemData(GeneralOptions general, InventoryOptions options,
            IEnumerable<ModUnit> mods = null, ItemRarity rarity = ItemRarity.Common, int quantity = 1) : base(general)
        {
            _inventoryOptions = options;
            if (mods != null)
                foreach (var mod in mods) _mods.Add(new ModUnit(mod));
            _quantity = ClampQuantity(quantity);
            _rarity = rarity;
        }

        public InventoryItemData(InventoryItemData other)
            : this(Require(other).General, other._inventoryOptions, other._mods, other._rarity, other._quantity) { }

        private static InventoryItemData Require(InventoryItemData other)
            => other ?? throw new ArgumentNullException(nameof(other));

        #endregion

        public bool CanStackWith(IInventorySlotData other)
        {
            if (other == null) return false;
            if (General.nameId != other.General.nameId) return false;
            if (!_inventoryOptions.Equals(other.InventoryOptions)) return false;
            return AreModsEqual(_mods, other.Mods);
        }

        private static bool AreModsEqual(IReadOnlyList<ModUnit> a, IReadOnlyList<ModUnit> b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null) return false;
            return a.Count == b.Count;
        }

        #region Quantity mutators

        private int ClampQuantity(int value) => Mathf.Clamp(value, 0, _inventoryOptions.MaxStackSize);

        public void SetQuantity(int value)
        {
            _quantity = ClampQuantity(value);
            OnQuantityChanged?.Invoke();
        }

        public int AddQuantity(int amount)
        {
            if (amount <= 0) return 0;
            int space = Mathf.Max(0, _inventoryOptions.MaxStackSize - _quantity);
            int added = Mathf.Min(amount, space);
            _quantity += added;
            OnQuantityChanged?.Invoke();
            return amount - added;
        }

        public int RemoveQuantity(int amount)
        {
            if (amount <= 0) return 0;
            int removed = Mathf.Min(amount, _quantity);
            _quantity -= removed;
            OnQuantityChanged?.Invoke();
            return removed;
        }

        #endregion
    }
}
