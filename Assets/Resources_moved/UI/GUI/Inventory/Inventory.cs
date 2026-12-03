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

        protected Dictionary<Vector2, InventorySlotUI> slots = new();

        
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

        public async UniTask BuildInventoryAsync(int columns, int rows, 
            CancellationToken cancellationToken = default)
        {
            slots.Clear();
            _slotsContainer.Clear();
            _itemsContainer.Clear();

            var style = InventorySlotUI.SlotStyle;
            float totalSlotWidth = style.TotalSlotWidth;
            PaddingVector inventroyVePadding = new PaddingVector(_containersVe);
            float gridWidth = (totalSlotWidth * columns) + (style.slotMargin * (columns - 1));
            float gridHeight = (totalSlotWidth * rows) + (style.slotMargin * (rows - 1));

            var slotContainerWidth = gridWidth + inventroyVePadding.Left + inventroyVePadding.Right;
            var slotContainerHeight = gridHeight + inventroyVePadding.Top + inventroyVePadding.Bottom;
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
                var slot = new InventorySlotUI(slotElement, OnSlotClick, new Vector2(x, y));

                slots.Add(slot.GridPosition, slot);
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);

            var slotPaddingX = slotContainerWidth / columns - totalSlotWidth;
            var slotPaddingY = slotContainerHeight / rows - totalSlotWidth;

            _slotPadding = new PaddingVector(slotPaddingX, 0, slotPaddingY, 0);
            _slotPadding += new PaddingVector(_slotsContainer) + new MarginVector(_slotsContainer);
        }

        #region OnSlotClick

        protected virtual int GetAddQuantity(InventoryItemData cursorItem, ClickType clickType)
        {
            int addQuantity = 0;
            switch (clickType)
            {
                case ClickType.ShortLmb:
                    {
                        addQuantity = cursorItem.Quantity;
                        break;
                    }
                case ClickType.ShortRmb:
                    {
                        addQuantity = 1;
                        break;
                    }
                case ClickType.LongRmb:
                    {
                        break;
                    }
            }
            return addQuantity;
        }

        protected virtual void OnForeignSlotsClick(InventoryItemData cursorItem, IEnumerable<Vector2> foreignItemSlotIds)
        {
            bool canPlaceChange = false;
            Vector2 placeableSlotId = -Vector2.one;
            var cis = cursorItem.InventoryOptions.SlotSize;
            foreach (var id in foreignItemSlotIds)
            {
                var slot = slots[id];
                var invItemData = slot.GetItemData() as InventoryItemData;
                if (invItemData != null) continue;
                var sis = invItemData.InventoryOptions.SlotSize;
                if (sis.x >= cis.x && sis.y >= cis.y)
                {
                    if (placeableSlotId == -Vector2.one)
                    {
                        placeableSlotId = id;
                        canPlaceChange = true;
                    }
                    else canPlaceChange = false;
                }
            }

            if (!canPlaceChange)
            {
                //reaction on error to place
                return;
            }

            var tmpItemData = slots[placeableSlotId].GetItemData();
            TryPlace(placeableSlotId, cursorItem);
            cursorItem = tmpItemData as InventoryItemData;
        }

        protected virtual void OnSlotClick(SlotUI targetSlot, ClickType clickType)
        {
            var cursorItem = CursorController.Instance.CarriedInvItem;
            if (cursorItem == null)
            {
                if (targetSlot.GetItemData() == null) return;
                Vector2 targetSlotId = -Vector2.zero;
                foreach (var id in slots.Keys)
                {
                    if (slots[id] == targetSlot)
                    { targetSlotId = id; break; }
                }
                if (targetSlotId == -Vector2.zero) return;
                
                var invTargetSlot = (targetSlot as InventorySlotUI);
                int takeQuantity = 0, slotItemQuantity = invTargetSlot.GetQuantity();
                if (clickType == ClickType.ShortLmb || clickType == ClickType.LongLmb) 
                    takeQuantity = slotItemQuantity;
                else if (clickType == ClickType.ShortRmb || clickType == ClickType.LongRmb) 
                    takeQuantity = (slotItemQuantity + 1) / 2;

                CursorController.Instance.CarriedInvItem = 
                    new InventoryItemData(targetSlot.GetItemData() as InventoryItemData);
                CursorController.Instance.CarriedInvItem.SetQuantity(takeQuantity);

                invTargetSlot.SetQuantity(slotItemQuantity - takeQuantity);
                if (invTargetSlot.GetQuantity() <= 0) TryRemoveInventoryItemWithPosition(targetSlotId);
                return;
            }

            var cursorItemSize = cursorItem.InventoryOptions.SlotSize;
            var inventorySlot = targetSlot as InventorySlotUI;
            var targetSlotPos = inventorySlot.GridPosition;
            var slotOffset = new Vector2((int)(cursorItemSize.x / 2), (int)(cursorItemSize.y / 2));
            var cornenSlotPos = targetSlotPos - slotOffset;

            if (cornenSlotPos.x < 0) cornenSlotPos.x = 0;
            if (cornenSlotPos.y < 0) cornenSlotPos.y = 0;

            List<Vector2> slotIdsInSector = new();
            for (int i = 0; i < cursorItemSize.y; i++)
            {
                for (int j = 0; j < cursorItemSize.x; j++)
                {
                    var tmpSlotIdx = new Vector2(cornenSlotPos.x + j, cornenSlotPos.y + i);
                    if (slots.TryGetValue(tmpSlotIdx, out var slot) && slot.GetItemData() != null)
                        slotIdsInSector.Add(tmpSlotIdx);
                }
            }

            InventorySlotUI stackableSlot = null;
            List<Vector2> foreignItemSlotIds = new();
            foreach (var id in slotIdsInSector)
            {
                var slot = slots[id];
                var inventoryItem = slot.GetItemData() as InventoryItemData;
                if (inventoryItem != null && inventoryItem.CanStackWith(cursorItem))
                    stackableSlot = slot;
                else foreignItemSlotIds.Add(id);
            }

            int addQuantity = GetAddQuantity(cursorItem, clickType);
            if (stackableSlot == null)
            {
                if (foreignItemSlotIds.Count() > 0 && clickType == ClickType.ShortLmb)
                    OnForeignSlotsClick(cursorItem, foreignItemSlotIds);
                else
                {
                    var addedItem = new InventoryItemData(cursorItem);
                    // here can be an over filling, like stack is 16 and you are placing 17
                    addedItem.SetQuantity(addQuantity);
                    if (!TryPlace(targetSlotPos, addedItem)) return;
                    cursorItem.RemoveQuantity(addQuantity);
                }
            }
            else
            {
                var invStackableSlot = stackableSlot as InventorySlotUI;
                var invItemData = invStackableSlot.GetItemData() as InventoryItemData;
                var residualQuantity = invItemData.AddQuantity(addQuantity);
                cursorItem.SetQuantity(residualQuantity);
            }

            if (cursorItem.Quantity <= 0) CursorController.Instance.CarriedInvItem = null;
            //Debug.Log($"Target slot quantity: {(targetSlot as InventorySlotUI).GetQuantity()}");
            //Debug.Log($"Cursor item quantity: {cursorItem.Quantity}");
        }

        #endregion

        public void SetupInventoryItems(Dictionary<Vector2, InventoryItemData> itemsDict)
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

        public Dictionary<Vector2, InventoryItemData> GetInventoryItemsData()
        {
            Dictionary<Vector2, InventoryItemData> items = new();
            foreach (var slot in slots)
            {
                var slotUI = slot.Value;
                if (slotUI.GetItemData() != null && slotUI.GetHostSlot() == null)
                    items[slot.Key] = slotUI.GetItemData() as InventoryItemData;
            }
            return items;
        }

        #region Add item object

        public bool TryAddInventoryItem(Vector2 position, InventoryItemData data)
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

            //logic for placing item in a world
            return false;
        }

        #region Slot item logic

        private int AddQuantityWithResidual(InventorySlotUI host, InventoryItemData data)
        {
            if (!(host.GetItemData() as InventoryItemData).CanStackWith(data)) return data.Quantity;
            return (host.GetItemData() as InventoryItemData).AddQuantity(data.Quantity);
        }

        private bool TryPlace(Vector2 start, InventoryItemData data)
        {
            if (!TryGetFootprint(start, data, out var cells)) return false;

            var size = data.InventoryOptions.SlotSize;
            var view = CreateItemView(start, (int)size.x, (int)size.y);
            _itemsContainer.Add(view.Root);
            cells[0].Occupy(data, view, cells.Skip(1));
            return true;
        }

        private bool TryGetFootprint(Vector2 start, InventoryItemData data, out List<InventorySlotUI> cells)
        {
            cells = new List<InventorySlotUI>();
            int cols = (int)data.InventoryOptions.SlotSize.x;
            int rows = (int)data.InventoryOptions.SlotSize.y;

            if (cols <= 0 || rows <= 0)
            {
                Debug.LogError($"Slot size is 0 for {data.General.nameId}");
                return false;
            }

            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    var pos = new Vector2(start.x + x, start.y + y);
                    if (!slots.TryGetValue(pos, out var s) || !s.IsFree) return false;
                    cells.Add(s);
                }
            return true;
        }

        private SlotItemUI CreateItemView(Vector2 start, int cols, int rows)
        {
            var style = InventorySlotUI.SlotStyle;

            float total = style.TotalSlotWidth;
            float margin = style.slotMargin;
            var view = new SlotItemUI(slotItemPrefab.CloneTree());
            Vector2 localPos = _slotsContainer.WorldToLocal(slots[start].root.localBound.position);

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
                if (invItemData.CanStackWith(data))
                {
                    slot.Value.SetItem(null);
                    return true;
                }
            }
            return false;
        }

        public bool TryRemoveInventoryItemWithPosition(Vector2 position)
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