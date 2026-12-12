using Assets.Common.Interfaces;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class InventorySlotUI : SlotUI
{
    private readonly List<InventorySlotUI> _subSlots = new();
    private InventorySlotUI _hostSlot;

    private SlotItemUI _itemView;

    public Vector2 GridPosition { get; }
    public bool IsSubSlot => _hostSlot != null;
    public bool IsFree => slotItemData == null && _hostSlot == null;

    private InventorySlotUI ResolveHost() => _hostSlot ?? this;
    private InventoryItemData Item => ResolveHost().slotItemData as InventoryItemData;

    #region Setup

    public InventorySlotUI(VisualElement root, SlotCallbacks callbacks, Vector2 gridPosition) : base(root, callbacks)
    {
        GridPosition = gridPosition;
    }

    protected override SlotItemUI GetActiveView() => ResolveHost()._itemView ?? slotItemUI;

    #endregion

    #region Getters

    public IInventorySlotData GetInventoryItem() => Item;
    public override IGeneralDataContainer GetItemData() => Item;

    public int GetQuantity() => Item?.Quantity ?? 0;

    public int GetFreeSpace()
    {
        var item = Item;
        return item == null ? 0 : Mathf.Max(0, item.InventoryOptions.MaxStackSize - item.Quantity);
    }

    public bool CanStackWith(IInventorySlotData other) => Item != null && Item.CanStackWith(other);

    public InventorySlotUI GetHostSlot() => _hostSlot;
    public IReadOnlyList<InventorySlotUI> GetSubSlots() => _subSlots;

    #endregion

    #region Setters

    public void Occupy(InventoryItemData data, SlotItemUI view, IEnumerable<InventorySlotUI> subs)
    {
        if (data == null || view == null) return;
        if (!IsFree)
        {
            Debug.LogWarning($"Slot {GridPosition} is already occupied");
            return;
        }

        slotItemData = new InventoryItemData(data);
        _itemView = view;
        view.SetItemData(slotItemData);
        view.UnsetHighlightColor();

        slotItemUI?.UnsetHighlightColor();
        foreach (var sub in subs)
        {
            sub.AttachTo(this);
            sub.slotItemUI?.UnsetHighlightColor();
            _subSlots.Add(sub);
        }

        Item.OnQuantityChanged += RefreshCounter;
        RefreshCounter();
    }

    public int AddQuantity(int amount)
    {
        var host = ResolveHost();
        var item = host.Item;
        if (item == null) return amount;
        return item.AddQuantity(amount);
    }

    public int TakeQuantity(int amount)
    {
        var host = ResolveHost();
        var item = host.Item;
        if (item == null) return 0;
        int taken = item.RemoveQuantity(amount);
        if (item.Quantity <= 0) host.ClearSlot();
        return taken;
    }

    public void SetQuantity(int quantity)
    {
        var host = ResolveHost();
        var item = host.Item;
        if (item == null) return;

        item.SetQuantity(quantity);
        if (item.Quantity <= 0) host.ClearSlot();
    }

    public override void SetItem(SlotItemData data)
    {
        if (data == null) ClearSlot();
        else Debug.LogWarning("Inventory slots are filled via Inventory.TryAddInventoryItem");
    }

    public override void ClearSlot()
    {
        var host = ResolveHost();
        if (host != this) { host.ClearSlot(); return; }

        if (Item != null) Item.OnQuantityChanged -= RefreshCounter;

        foreach (var sub in _subSlots)
        {
            sub._hostSlot = null;
            sub.slotItemUI?.UnsetHighlightColor();
        }
        _subSlots.Clear();
        _itemView?.Detach();
        _itemView = null;

        slotItemUI?.UnsetHighlightColor();
        base.ClearSlot();
    }

    #endregion

    #region Internals

    private void AttachTo(InventorySlotUI host) => _hostSlot = host;

    private void RefreshCounter()
    {
        var item = Item;
        if (item == null || _itemView == null) return;

        _itemView.SetNumber(item.Quantity);
        _itemView.SetNumberVisible(item.Quantity > 1);
    }

    #endregion
}
