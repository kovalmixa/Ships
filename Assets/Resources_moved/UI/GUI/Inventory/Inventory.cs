using Assets.Resources_moved.UI.Cursor;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using Assets.Resources_moved.UI.UIToolkit;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.GUI.Inventory
{
    [Serializable]
    public class Inventory
    {
        protected readonly struct CursorTargetSlotData
        {
            public readonly Vector2Int cursorItemSize;
            public readonly InventorySlotUI inventorySlot;
            public readonly Vector2Int targetSlotPos;
            public readonly Vector2Int slotOffset;
            public readonly Vector2Int cornerSlotPos;

            public CursorTargetSlotData(InventoryItemData cursorItem, object targetSlot)
            {
                cursorItemSize = cursorItem == null ? Vector2Int.one : cursorItem.InventoryOptions.SlotSize;
                inventorySlot = targetSlot as InventorySlotUI;
                targetSlotPos = inventorySlot != null ? Vector2Int.RoundToInt(inventorySlot.GridPosition) : Vector2Int.zero;
                slotOffset = new Vector2Int(cursorItemSize.x / 2, cursorItemSize.y / 2);
                cornerSlotPos = new Vector2Int(
                    Mathf.Max(0, targetSlotPos.x - slotOffset.x),
                    Mathf.Max(0, targetSlotPos.y - slotOffset.y)
                );
            }
        }

        [Header("Slot options")]
        [SerializeField] private int _gridWidth = 5;
        [SerializeField] private int _gridHeight = 4;
        [SerializeField] protected VisualTreeAsset slotPrefab;
        [SerializeField] protected VisualTreeAsset slotItemPrefab;
        private PaddingVector _slotPadding;
        private VisualElement _containersVe;
        private VisualElement _slotsContainer;
        private VisualElement _itemsContainer;
        private Label _inventoryLabel;

        protected Dictionary<Vector2Int, InventorySlotUI> slots = new();

        #region Setup

        public async UniTask SetupAsync(VisualElement root)
        {
            if (root != null)
            {
                _containersVe = root.Q<VisualElement>("Containers");
                _inventoryLabel = root.Q<Label>("Label");
            }

            if (_containersVe != null)
            {
                _slotsContainer = _containersVe.Q<VisualElement>("SlotsContainer");
                _itemsContainer = _containersVe.Q<VisualElement>("ItemsContainer");

                if (_itemsContainer == null)
                {
                    _itemsContainer = new VisualElement();
                    _itemsContainer.name = "ItemsContainer";
                    _itemsContainer.style.position = Position.Absolute;
                    _itemsContainer.style.left = 0;
                    _itemsContainer.style.top = 0;
                    _itemsContainer.style.right = 0;
                    _itemsContainer.style.bottom = 0;
                    _containersVe.Add(_itemsContainer);
                }

                await BuildInventoryAsync(_gridWidth, _gridHeight);
            }
        }

        public async UniTask BuildInventoryAsync(int columns, int rows, CancellationToken cancellationToken = default)
        {
            slots.Clear();
            _slotsContainer.Clear();
            _itemsContainer.Clear();

            var style = InventorySlotUI.SlotStyle;
            float totalSlotWidth = style.TotalSlotWidth;
            PaddingVector inventoryVePadding = new PaddingVector(_containersVe);
            float gridWidth = (totalSlotWidth * columns) + (style.slotMargin * (columns - 1));
            float gridHeight = (totalSlotWidth * rows) + (style.slotMargin * (rows - 1));

            var slotContainerWidth = gridWidth + inventoryVePadding.Left + inventoryVePadding.Right;
            var slotContainerHeight = gridHeight + inventoryVePadding.Top + inventoryVePadding.Bottom;
            _containersVe.style.width = slotContainerWidth;
            _containersVe.style.height = slotContainerHeight;

            int totalSlots = columns * rows;
            for (int i = 0; i < totalSlots; i++)
            {
                var slotVe = slotPrefab.CloneTree();
                slotVe.AddToClassList("inventory-slot");
                int x = i % columns;
                int y = i / columns;
                slotVe.name = $"Slot_{x}_{y}";
                _slotsContainer.Add(slotVe);

                var slotElement = slotVe.Q<VisualElement>("SlotRoot") ?? slotVe.Q<VisualElement>();
                var gridPos = new Vector2Int(x, y);

                SlotCallbacks callbacks = new SlotCallbacks()
                {
                    OnEnter = OnSlotEnter,
                    OnClick = OnSlotClick,
                    UseDefaultHighlight = false
                };
                
                var slot = new InventorySlotUI(slotElement, callbacks, gridPos);
                slots.Add(gridPos, slot);
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);

            var slotPaddingX = slotContainerWidth / columns - totalSlotWidth;
            var slotPaddingY = slotContainerHeight / rows - totalSlotWidth;

            _slotPadding = new PaddingVector(slotPaddingX, 0, slotPaddingY, 0);
            _slotPadding += new PaddingVector(_slotsContainer) + new MarginVector(_slotsContainer);
        }

        #region Mouse events

        protected virtual void ClearSlotsSelectionColors()
        {
            foreach (var slot in slots) slot.Value.UnsetHighlightColor();
        }

        protected virtual void OnSlotEnter(SlotUI targetSlot)
        {
            var cursorItem = CursorController.Instance.CarriedInvItem;

            ClearSlotsSelectionColors();
            var ctsd = new CursorTargetSlotData(cursorItem, targetSlot);

            List<Vector2Int> slotIdsInSector = new();
            for (int y = 0; y < ctsd.cursorItemSize.y; y++)
            {
                for (int x = 0; x < ctsd.cursorItemSize.x; x++)
                {
                    var tmpSlotIdx = new Vector2Int(ctsd.cornerSlotPos.x + x, ctsd.cornerSlotPos.y + y);
                    if (slots.TryGetValue(tmpSlotIdx, out var slot)) slotIdsInSector.Add(tmpSlotIdx);
                }
            }

            List<Vector2Int> itemSlotIdsInSector = new();
            foreach (var slotId in slotIdsInSector)
                if (!slots[slotId].IsFree) itemSlotIdsInSector.Add(slotId);

            var selectionColor = CursorController.Instance.CarriedInvItem == null ? Color.white 
                : itemSlotIdsInSector.Count == 0 ? Color.green
                : itemSlotIdsInSector.Count == 1 ? Color.blue : Color.red;

            foreach (var slotId in slotIdsInSector)
            {
                var slot = slots[slotId];
                if (slot.IsSubSlot) slot = slot.GetHostSlot();
                slot.SetHighlightColor(selectionColor);
                slot.SetHighlightRatio(0.3f);
            }
        }

        #region On click

        protected virtual int GetAddQuantity(InventoryItemData cursorItem, ClickType clickType)
        {
            int addQuantity = 0;
            switch (clickType)
            {
                case ClickType.ShortLmb:
                    addQuantity = cursorItem.Quantity;
                    break;
                case ClickType.ShortRmb:
                    addQuantity = 1;
                    break;
                case ClickType.LongRmb:
                    break;
            }
            return addQuantity;
        }

        protected virtual void OnForeignSlotsClick(InventoryItemData cursorItem, IEnumerable<Vector2Int> foreignItemSlotIds)
        {
            bool canPlaceChange = false;
            Vector2Int placeableSlotId = -Vector2Int.one;
            var cis = cursorItem.InventoryOptions.SlotSize;

            foreach (var id in foreignItemSlotIds)
            {
                if (!slots.TryGetValue(id, out var slot)) continue;
                var invItemData = slot.GetItemData() as InventoryItemData;
                if (invItemData == null) continue;

                var sis = invItemData.InventoryOptions.SlotSize;
                if (sis.x >= cis.x && sis.y >= cis.y)
                {
                    if (placeableSlotId == -Vector2Int.one)
                    {
                        placeableSlotId = id;
                        canPlaceChange = true;
                    }
                    else
                    {
                        canPlaceChange = false;
                    }
                }
            }

            if (!canPlaceChange)
            {
                // reaction on error to place
                return;
            }

            var tmpItemData = slots[placeableSlotId].GetItemData() as InventoryItemData;
            TryRemoveInventoryItemWithPosition(placeableSlotId);
            TryPlace(placeableSlotId, cursorItem);
            CursorController.Instance.CarriedInvItem = tmpItemData;
        }

        protected virtual void OnSlotClick(SlotUI targetSlot, ClickType clickType)
        {
            var cursorItem = CursorController.Instance.CarriedInvItem;
            if (cursorItem == null)
            {
                if (targetSlot.GetItemData() == null) return;

                Vector2Int targetSlotId = -Vector2Int.one;
                foreach (var pair in slots)
                {
                    if (pair.Value == targetSlot)
                    {
                        targetSlotId = pair.Key;
                        break;
                    }
                }
                if (targetSlotId == -Vector2Int.one) return;

                var invTargetSlot = targetSlot as InventorySlotUI;
                if (invTargetSlot == null) return;

                int takeQuantity = 0;
                int slotItemQuantity = invTargetSlot.GetQuantity();
                if (clickType == ClickType.ShortLmb || clickType == ClickType.LongLmb)
                    takeQuantity = slotItemQuantity;
                else if (clickType == ClickType.ShortRmb || clickType == ClickType.LongRmb)
                    takeQuantity = (slotItemQuantity + 1) / 2;

                CursorController.Instance.CarriedInvItem =
                    new InventoryItemData(targetSlot.GetItemData() as InventoryItemData);
                CursorController.Instance.CarriedInvItem.SetQuantity(takeQuantity);

                invTargetSlot.SetQuantity(slotItemQuantity - takeQuantity);
                if (invTargetSlot.GetQuantity() <= 0)
                    TryRemoveInventoryItemWithPosition(targetSlotId);
                return;
            }

            var ctsd = new CursorTargetSlotData(cursorItem, targetSlot);
            List<Vector2Int> itemSlotsIdsInSector = new();
            for (int y = 0; y < ctsd.cursorItemSize.y; y++)
            {
                for (int x = 0; x < ctsd.cursorItemSize.x; x++)
                {
                    var tmpSlotIdx = new Vector2Int(ctsd.cornerSlotPos.x + x, ctsd.cornerSlotPos.y + y);
                    if (slots.TryGetValue(tmpSlotIdx, out var slot) && !slot.IsFree) itemSlotsIdsInSector.Add(tmpSlotIdx);
                }
            }

            InventorySlotUI stackableSlot = null;
            List<Vector2Int> foreignItemSlotIds = new();
            foreach (var id in itemSlotsIdsInSector)
            {
                var slot = slots[id];
                var inventoryItem = slot.GetItemData() as InventoryItemData;
                if (inventoryItem != null && inventoryItem.CanStackWith(cursorItem))
                    stackableSlot = slot;
                else
                    foreignItemSlotIds.Add(id);
            }

            int addQuantity = GetAddQuantity(cursorItem, clickType);
            if (stackableSlot == null)
            {
                if (foreignItemSlotIds.Count > 0 && clickType == ClickType.ShortLmb)
                    OnForeignSlotsClick(cursorItem, foreignItemSlotIds);
                else
                {
                    var addedItem = new InventoryItemData(cursorItem);
                    addedItem.SetQuantity(addQuantity);
                    if (!TryPlace(ctsd.targetSlotPos, addedItem)) return;
                    cursorItem.RemoveQuantity(addQuantity);
                }
            }
            else
            {
                var invItemData = stackableSlot.GetItemData() as InventoryItemData;
                var residualQuantity = invItemData.AddQuantity(addQuantity);
                cursorItem.SetQuantity(residualQuantity);
            }

            if (cursorItem.Quantity <= 0) CursorController.Instance.CarriedInvItem = null;
        }

        #endregion

        #endregion

        public void SetupInventoryItems(Dictionary<Vector2Int, InventoryItemData> itemsDict)
        {
            RemoveAllItems();
            foreach (var kpv in itemsDict)
            {
                if (!TryAddInventoryItem(kpv.Key, kpv.Value))
                    Debug.LogWarning($"Unable to add item: {kpv.Value.General.nameId} at Position: {kpv.Key}");
            }
        }

        #endregion

        #region API

        public void SetName(string name) => _inventoryLabel.text = name;

        public Dictionary<Vector2Int, InventoryItemData> GetInventoryItemsData()
        {
            Dictionary<Vector2Int, InventoryItemData> items = new();
            foreach (var slot in slots)
            {
                var slotUI = slot.Value;
                if (slotUI.GetItemData() != null && slotUI.GetHostSlot() == null)
                    items[slot.Key] = slotUI.GetItemData() as InventoryItemData;
            }
            return items;
        }

        #region Add item object

        public bool TryAddInventoryItem(Vector2Int position, InventoryItemData data)
        {
            if (data == null || !slots.TryGetValue(position, out var slot)) return false;

            var host = slot.GetHostSlot() ?? slot;
            if (!host.IsFree) return data.Quantity != AddQuantityWithResidual(host, data);
            return TryPlace(position, data);
        }

        public bool TryAddInventoryItem(InventoryItemData data)
        {
            foreach (var pos in slots.Keys)
                if (slots[pos].IsFree && TryPlace(pos, data)) return true;

            var amount = data.Quantity;
            foreach (var slot in slots.Values)
            {
                if (!slot.IsSubSlot && !slot.IsFree)
                {
                    amount -= AddQuantityWithResidual(slot, data);
                    if (amount <= 0) return true;
                }
            }

            // logic for placing item in a world
            return false;
        }

        #region Slot item logic

        private int AddQuantityWithResidual(InventorySlotUI host, InventoryItemData data)
        {
            if (!(host.GetItemData() as InventoryItemData).CanStackWith(data)) return data.Quantity;
            return (host.GetItemData() as InventoryItemData).AddQuantity(data.Quantity);
        }

        private bool TryPlace(Vector2Int start, InventoryItemData data)
        {
            if (!TryGetFootprint(start, data, out var cells)) return false;

            var size = data.InventoryOptions.SlotSize;
            var view = CreateItemView(start, size.x, size.y);
            _itemsContainer.Add(view.Root);
            cells[0].Occupy(data, view, cells.Skip(1));
            return true;
        }

        private bool TryGetFootprint(Vector2Int start, InventoryItemData data, out List<InventorySlotUI> cells)
        {
            cells = new List<InventorySlotUI>();
            int cols = data.InventoryOptions.SlotSize.x;
            int rows = data.InventoryOptions.SlotSize.y;

            if (cols <= 0 || rows <= 0)
            {
                Debug.LogError($"Slot size is 0 for {data.General.nameId}");
                return false;
            }

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    var pos = new Vector2Int(start.x + x, start.y + y);
                    if (!slots.TryGetValue(pos, out var s) || !s.IsFree) return false;
                    cells.Add(s);
                }
            }
            return true;
        }

        private SlotItemUI CreateItemView(Vector2Int start, int cols, int rows)
        {
            var style = InventorySlotUI.SlotStyle;

            float total = style.TotalSlotWidth;
            float margin = style.slotMargin;
            var view = new SlotItemUI(slotItemPrefab.CloneTree());

            float posX = (start.x * total) + _slotPadding.Left;
            float posY = (start.y * total) + _slotPadding.Top;
            view.SetPosition(posX, posY);
            view.SetSize(cols * total - margin * 2, rows * total - margin * 2);
            return view;
        }

        #endregion

        #endregion

        #region Remove item

        public bool TryRemoveItemWithData(InventoryItemData data)
        {
            foreach (var slot in slots)
            {
                var invItemData = slot.Value.GetItemData() as InventoryItemData;
                if (invItemData != null && invItemData.CanStackWith(data))
                {
                    slot.Value.SetItem(null);
                    return true;
                }
            }
            return false;
        }

        public bool TryRemoveInventoryItemWithPosition(Vector2Int position)
        {
            if (!slots.TryGetValue(position, out var slot) || slot.IsFree) return false;
            slot.ClearSlot();
            return true;
        }

        public void RemoveAllItems()
        {
            foreach (var slot in slots) TryRemoveInventoryItemWithPosition(slot.Key);
        }

        #endregion

        #endregion
    }
}