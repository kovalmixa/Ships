using Assets.Common.Interfaces;
using Assets.Resources_moved.UI.Cursor;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using EventType = Assets.Resources_moved.UI.GUI.Prefabs.Slot.EventType;

public class InventorySlotUI : SlotUI
{
    private readonly List<InventorySlotUI> _subSlots = new();
    private InventorySlotUI _hostSlot;

    public Vector2 GridPosition { get; }
    public bool IsSubSlot => _hostSlot != null;
    public bool IsFree => slotItemData == null && _hostSlot == null;
    private InventorySlotUI ResolveHost() => _hostSlot ?? this;
    private InventoryItemData Item => ResolveHost().slotItemData as InventoryItemData;

    #region Setup

    public InventorySlotUI(VisualElement root, Action<SlotUI, ClickType> onClick, Vector2 gridPosition)
        : base(root, onClick)
    {
        GridPosition = gridPosition;
    }

    private void SetColorWithSubs(Color color)
    {
        var host = ResolveHost();
        host.SetBackgroundColor(color);
        foreach (var sub in host._subSlots) sub.SetBackgroundColor(color);
    }

    protected override void OnEnterEvent() => SetColorWithSubs(pointerEventColors[EventType.Enter]);
    protected override void OnLeaveEvent() => SetColorWithSubs(pointerEventColors[EventType.Leave]);
    protected override void OnPointerUpEvent() => SetColorWithSubs(pointerEventColors[EventType.Up]);

    protected override void OnDownEvent()
    {
        SetColorWithSubs(pointerEventColors[EventType.Down]);
        onClick?.Invoke(this, CursorController.Instance.CurrentClickType);
    }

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

    #region Setters (логика данных + визуал счётчика всегда вместе)

    public void Occupy(InventoryItemData data, SlotItemUI view, IEnumerable<InventorySlotUI> subs)
    {
        if (data == null || view == null) return;
        if (!IsFree)
        {
            Debug.LogWarning($"Slot {GridPosition} is already occupied");
            return;
        }

        slotItemData = new InventoryItemData(data);
        slotItemUI = view;
        view.SetItemData(slotItemData);

        foreach (var sub in subs)
        {
            sub.AttachTo(this);
            _subSlots.Add(sub);
        }

        RefreshCounter();
    }

    public int AddQuantity(int amount)
    {
        var host = ResolveHost();
        var item = host.Item;
        if (item == null) return amount;

        int residual = item.AddQuantity(amount);
        host.RefreshCounter();
        return residual;
    }

    public int TakeQuantity(int amount)
    {
        var host = ResolveHost();
        var item = host.Item;
        if (item == null) return 0;

        int taken = item.RemoveQuantity(amount);
        if (item.Quantity <= 0) host.ClearSlot();
        else host.RefreshCounter();
        return taken;
    }

    public void SetQuantity(int quantity)
    {
        var host = ResolveHost();
        var item = host.Item;
        if (item == null) return;

        item.SetQuantity(quantity);
        if (item.Quantity <= 0) host.ClearSlot();
        else host.RefreshCounter();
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

        foreach (var sub in _subSlots) sub._hostSlot = null;
        _subSlots.Clear();

        base.ClearSlot();
    }

    #endregion

    #region Internals

    private void AttachTo(InventorySlotUI host) => _hostSlot = host;

    private void RefreshCounter()
    {
        var item = Item;
        if (item == null || slotItemUI == null) return;

        slotItemUI.SetNumber(item.Quantity);
        slotItemUI.SetNumberVisible(item.Quantity > 1);
    }

    #endregion
}
