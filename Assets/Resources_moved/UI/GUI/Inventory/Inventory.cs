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

        private VisualElement _containersVe;
        private VisualElement _slotsContainer;
        private VisualElement _itemsContainer;
        private Label _inventoryLabel;
        private VeInteractionManipulator _interactionManipulator;
        private InventorySlotUI _lastHoveredSlot;
        private bool _isPointerInsideInventory;
        private Vector2 _lastPointerPanelPos;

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

                SetupInventoryManipulator();
                await BuildInventoryAsync(_gridWidth, _gridHeight);
            }
        }

        private void SetupInventoryManipulator()
        {
            if (_containersVe == null) return;

            if (_interactionManipulator != null)
            {
                _interactionManipulator.Entered -= OnInventoryEntered;
                _interactionManipulator.Left -= OnInventoryLeft;
                _interactionManipulator.Clicked -= OnInventoryClicked;
                _containersVe.RemoveManipulator(_interactionManipulator);
            }

            _interactionManipulator = new VeInteractionManipulator();
            _interactionManipulator.Entered += OnInventoryEntered;
            _interactionManipulator.Left += OnInventoryLeft;
            _interactionManipulator.Clicked += OnInventoryClicked;

            _containersVe.AddManipulator(_interactionManipulator);
            _containersVe.RegisterCallback<PointerMoveEvent>(OnInventoryPointerMove, TrickleDown.TrickleDown);
            _containersVe.RegisterCallback<PointerDownEvent>(OnInventoryPointerDown, TrickleDown.TrickleDown);
            _containersVe.RegisterCallback<PointerUpEvent>(OnInventoryPointerUp, TrickleDown.TrickleDown);
        }

        public async UniTask BuildInventoryAsync(int columns, int rows, CancellationToken cancellationToken = default)
        {
            _gridWidth = columns;
            _gridHeight = rows;

            slots.Clear();
            _lastHoveredSlot = null;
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

                SlotCallbacks callbacks = new SlotCallbacks();
                callbacks.ApplyMode(SlotCallbackMode.NoOp);
                
                var slot = new InventorySlotUI(slotElement, callbacks, gridPos);
                slots.Add(gridPos, slot);
            }
            await VisualElementHandler.WaitForLayoutAsync(_slotsContainer, cancellationToken);
        }

        #region Mouse events & Pointer -> Slot mapping

        private void OnInventoryPointerMove(PointerMoveEvent evt)
        {
            _lastPointerPanelPos = evt.position;
            if (!_isPointerInsideInventory) return;

            var slot = GetSlotAtPointerPosition(_lastPointerPanelPos);
            UpdateHoveredSlot(slot);
        }

        private void OnInventoryPointerDown(PointerDownEvent evt)
        {
            _lastPointerPanelPos = evt.position;
        }

        private void OnInventoryPointerUp(PointerUpEvent evt)
        {
            _lastPointerPanelPos = evt.position;
        }

        private InventorySlotUI GetSlotAtPointerPosition(Vector2 panelPos)
        {
            if (_slotsContainer == null || slots.Count == 0) return null;

            foreach (var pair in slots)
            {
                var slot = pair.Value;
                var ve = slot.root;
                if (ve == null) continue;

                Rect bounds = ve.worldBound;
                if (bounds.width > 0f && bounds.height > 0f && bounds.Contains(panelPos))
                    return slot;
            }

            Rect containerBounds = _slotsContainer.worldBound;
            if (containerBounds.width <= 0f || containerBounds.height <= 0f)
                return null;

            var style = InventorySlotUI.SlotStyle;
            float cellStep = style.TotalSlotWidth + style.slotMargin;
            if (cellStep <= 0.001f) return null;

            var containerPadding = new PaddingVector(_slotsContainer);
            float localX = panelPos.x - (containerBounds.xMin + containerPadding.Left);
            float localY = panelPos.y - (containerBounds.yMin + containerPadding.Top);

            if (localX < 0f || localY < 0f) return null;

            int x = Mathf.Clamp(Mathf.FloorToInt(localX / cellStep), 0, _gridWidth - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(localY / cellStep), 0, _gridHeight - 1);

            return slots.TryGetValue(new Vector2Int(x, y), out var gridSlot) ? gridSlot : null;
        }

        private void OnInventoryEntered()
        {
            _isPointerInsideInventory = true;
            var slot = GetSlotAtPointerPosition(_lastPointerPanelPos);
            UpdateHoveredSlot(slot);
        }

        private void OnInventoryLeft()
        {
            _isPointerInsideInventory = false;

            if (_lastHoveredSlot != null)
            {
                var prevSlot = _lastHoveredSlot;
                _lastHoveredSlot = null;
                OnSlotLeave(prevSlot);
            }
            else ClearSlotsSelectionColors();
        }

        private void OnInventoryClicked(ClickType clickType)
        {
            var slot = GetSlotAtPointerPosition(_lastPointerPanelPos);
            if (slot == null) return;

            _lastHoveredSlot = slot;
            OnSlotClick(slot, clickType);
        }

        private void UpdateHoveredSlot(InventorySlotUI newSlot)
        {
            if (newSlot == _lastHoveredSlot) return;

            var prevSlot = _lastHoveredSlot;
            _lastHoveredSlot = newSlot;

            if (prevSlot != null) OnSlotLeave(prevSlot);
            if (newSlot != null) OnSlotEnter(newSlot);
        }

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

        protected virtual void OnSlotLeave(SlotUI targetSlot)
        {
            if (_containersVe == null) return;

            Rect containerBounds = _containersVe.worldBound;
            bool exitedBottom = _lastPointerPanelPos.y > containerBounds.yMax;
            bool insideHorizontal = _lastPointerPanelPos.x >= containerBounds.xMin && _lastPointerPanelPos.x <= containerBounds.xMax;

            if (exitedBottom && insideHorizontal) ClearSlotsSelectionColors();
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
            var cis = cursorItem.InventoryOptions.SlotSize;

            HashSet<InventorySlotUI> foreignHosts = new();
            foreach (var id in foreignItemSlotIds)
            {
                if (!slots.TryGetValue(id, out var slot) || slot.IsFree) continue;
                var host = slot.GetHostSlot() ?? slot;
                foreignHosts.Add(host);
            }

            if (foreignHosts.Count != 1)
            {
                // reaction on error to place
                return;
            }

            var targetHost = foreignHosts.First();
            var foreignItemData = targetHost.GetItemData() as InventoryItemData;
            if (foreignItemData == null) return;

            Vector2Int swapPos = Vector2Int.RoundToInt(targetHost.GridPosition);

            HashSet<Vector2Int> freedByTarget = new() { swapPos };
            foreach (var pair in slots)
            {
                if (pair.Value.IsSubSlot && pair.Value.GetHostSlot() == targetHost)
                    freedByTarget.Add(pair.Key);
            }

            for (int y = 0; y < cis.y; y++)
            {
                for (int x = 0; x < cis.x; x++)
                {
                    var checkPos = new Vector2Int(swapPos.x + x, swapPos.y + y);
                    if (!slots.TryGetValue(checkPos, out var cell)) return;
                    if (!cell.IsFree && !freedByTarget.Contains(checkPos)) return;
                }
            }

            TryRemoveInventoryItemWithPosition(swapPos);
            if (!TryPlace(swapPos, cursorItem))
            {
                TryPlace(swapPos, foreignItemData);
                return;
            }

            CursorController.Instance.CarriedInvItem = foreignItemData;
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
                OnSlotEnter(targetSlot);
                return;
            }
            var lastIvOptions = cursorItem.InventoryOptions;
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
                if (inventoryItem != null && inventoryItem.CanStackWith(cursorItem)) stackableSlot = slot;
                else foreignItemSlotIds.Add(id);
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
                    if (!TryPlace(ctsd.cornerSlotPos, addedItem)) return;
                    cursorItem.RemoveQuantity(addQuantity);
                }
            }
            else
            {
                var invItemData = stackableSlot.GetItemData() as InventoryItemData;
                var residualQuantity = invItemData.AddQuantity(addQuantity);
                cursorItem.SetQuantity(residualQuantity);
            }

            if (cursorItem.Quantity <= 0)
            {
                CursorController.Instance.CarriedInvItem = null;
                ClearSlotsSelectionColors();
            }
            else
            {
                var curInvOptions = CursorController.Instance.CarriedInvItem.InventoryOptions;
                if (lastIvOptions != curInvOptions) OnSlotEnter(targetSlot);
            }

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
            var view = new SlotItemUI(slotItemPrefab.CloneTree());

            if (!slots.TryGetValue(start, out var startSlot) || startSlot.root == null || _itemsContainer == null)
                return view;

            Vector2 startSlotPanelPos = startSlot.root.worldBound.position;
            Vector2 itemsContainerPanelPos = _itemsContainer.worldBound.position;

            float scaleX = _itemsContainer.worldTransform.m00;
            float scaleY = _itemsContainer.worldTransform.m11;
            if (Mathf.Approximately(scaleX, 0f)) scaleX = 1f;
            if (Mathf.Approximately(scaleY, 0f)) scaleY = 1f;

            float posX = (startSlotPanelPos.x - itemsContainerPanelPos.x) / scaleX;
            float posY = (startSlotPanelPos.y - itemsContainerPanelPos.y) / scaleY;
            view.SetPosition(posX, posY);

            var endPos = new Vector2Int(start.x + cols - 1, start.y + rows - 1);
            if (slots.TryGetValue(endPos, out var endSlot) && endSlot.root != null)
            {
                float width = ((endSlot.root.worldBound.xMax - startSlotPanelPos.x)) / scaleX;
                float height = ((endSlot.root.worldBound.yMax - startSlotPanelPos.y)) / scaleY;
                view.SetSize(Mathf.Max(0f, width), Mathf.Max(0f, height));
            }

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