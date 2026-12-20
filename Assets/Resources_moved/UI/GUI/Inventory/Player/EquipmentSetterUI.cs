using Assets.Resources_moved.UI.Cursor;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using Assets.Resources_moved.UI.UIToolkit;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.GUI.Inventory.Player
{
    public enum VehicleSlotType
    {
        Hull,
        Artifact,
        Accessory,
        Engine,
        Armor,
        Radar,
    }

    [Serializable]
    public class EquipmentSetterUI
    {
        #region Fields & Properties

        private VisualElement _rootVe;
        private VisualElement _hullSlotsVe;
        private VisualElement _hullSlotVe;

        private VisualElement _equipmentsVe;

        private VisualElement _bottomPanelVe;

        private VisualElement _artifactPanelVe;
        private VisualElement _artifactSlotVe;

        private VisualElement _accessoriesVe;
        private VisualElement _accessoriesSlotsVe;
        private readonly List<VisualElement> _accessorySlotVes = new();

        private VisualElement _mainPartsVe;
        private VisualElement _mainPartsSlotsVe;
        private readonly List<VisualElement> _mainPartSlotVes = new();

        private readonly Dictionary<VehicleSlotType, VisualElement> _fixedSlotVes = new();
        private readonly Dictionary<Vector2Int, InventorySlotUI> _slots = new();

        private VeInteractionManipulator _interactionManipulator;
        private InventorySlotUI _lastHoveredSlot;
        private bool _isPointerInside;
        private Vector2 _lastPointerPanelPos;

        public IReadOnlyList<VisualElement> AccessorySlotVes => _accessorySlotVes;
        public IReadOnlyList<VisualElement> MainPartSlotVes => _mainPartSlotVes;

        public Action StateChanged { get; internal set; }

        #endregion

        #region Setup & Binding

        public async Task SetupAsync(VisualElement equipmentSetterVe) => await SetupUniTaskAsync(equipmentSetterVe);

        public async UniTask SetupUniTaskAsync(VisualElement equipmentSetterVe, CancellationToken cancellationToken = default)
        {
            _rootVe = equipmentSetterVe;
            ClearBindings();

            if (_rootVe == null)
            {
                Debug.LogError($"{nameof(EquipmentSetterUI)}: equipmentSetterVe is null.");
                return;
            }

            BindVisualElements(_rootVe);
            RegisterSlots();
            SetupManipulator();

            await VisualElementHandler.WaitForLayoutAsync(_rootVe, cancellationToken);
        }

        public void SetupEquipmentItems(Dictionary<Vector2Int, IInventorySlotData> equipmentItems)
        {
            if (equipmentItems == null) return;
            foreach (var pair in equipmentItems)
            {
                if (_slots.TryGetValue(pair.Key, out var slotUi))
                {
                    _ = slotUi;
                }
            }
        }

        private void ClearBindings()
        {
            _hullSlotsVe = null;
            _hullSlotVe = null;
            _equipmentsVe = null;
            _bottomPanelVe = null;
            _artifactPanelVe = null;
            _artifactSlotVe = null;
            _accessoriesVe = null;
            _accessoriesSlotsVe = null;
            _accessorySlotVes.Clear();
            _mainPartsVe = null;
            _mainPartsSlotsVe = null;
            _mainPartSlotVes.Clear();
            _fixedSlotVes.Clear();
            _slots.Clear();
            _lastHoveredSlot = null;
        }

        private void BindVisualElements(VisualElement root)
        {
            _hullSlotsVe = root.Q<VisualElement>("HullSlots");
            if (_hullSlotsVe != null)
            {
                _hullSlotVe = ResolveSlotRoot(_hullSlotsVe.Q<VisualElement>("TemplateContainer"));
                _equipmentsVe = _hullSlotsVe.Q<VisualElement>("Equipments");
            }

            _bottomPanelVe = root.Q<VisualElement>("BottomPanel");
            if (_bottomPanelVe == null) return;

            _artifactPanelVe = _bottomPanelVe.Q<VisualElement>("ArtifactPanel");
            if (_artifactPanelVe != null)
                _artifactSlotVe = ResolveSlotRoot(_artifactPanelVe.Q<VisualElement>("TemplateContainer"));

            _accessoriesVe = _bottomPanelVe.Q<VisualElement>("Accessories");
            if (_accessoriesVe != null)
            {
                _accessoriesSlotsVe = _accessoriesVe.Q<VisualElement>("Slots");
                if (_accessoriesSlotsVe != null)
                    foreach (var instance in _accessoriesSlotsVe.Query<VisualElement>("TemplateContainer").ToList())
                        _accessorySlotVes.Add(ResolveSlotRoot(instance));
            }

            _mainPartsVe = _bottomPanelVe.Q<VisualElement>("MainParts");
            if (_mainPartsVe != null)
            {
                _mainPartsSlotsVe = _mainPartsVe.Q<VisualElement>("Slots");
                if (_mainPartsSlotsVe != null)
                    foreach (var instance in _mainPartsSlotsVe.Query<VisualElement>("TemplateContainer").ToList())
                        _mainPartSlotVes.Add(ResolveSlotRoot(instance));
            }
        }

        private static VisualElement ResolveSlotRoot(VisualElement templateInstance)
        {
            if (templateInstance == null) return null;
            return templateInstance.Q<VisualElement>("SlotRoot") ?? templateInstance;
        }

        private void RegisterSlots()
        {
            if (_hullSlotVe != null) _fixedSlotVes[VehicleSlotType.Hull] = _hullSlotVe;
            if (_artifactSlotVe != null) _fixedSlotVes[VehicleSlotType.Artifact] = _artifactSlotVe;

            if (_mainPartSlotVes.Count > 0) _fixedSlotVes[VehicleSlotType.Engine] = _mainPartSlotVes[0];
            if (_mainPartSlotVes.Count > 1) _fixedSlotVes[VehicleSlotType.Armor] = _mainPartSlotVes[1];
            if (_mainPartSlotVes.Count > 2) _fixedSlotVes[VehicleSlotType.Radar] = _mainPartSlotVes[2];

            SlotCallbacks callbacks = new SlotCallbacks();
            callbacks.ApplyMode(SlotCallbackMode.NoOp);

            int index = 0;
            foreach (var pair in _fixedSlotVes)
            {
                var gridPos = new Vector2Int(index++, 0);
                pair.Value.name = $"EquipSlot_{pair.Key}";
                _slots[gridPos] = new InventorySlotUI(pair.Value, callbacks, gridPos);
            }

            for (int i = 0; i < _accessorySlotVes.Count; i++)
            {
                var ve = _accessorySlotVes[i];
                if (ve == null) continue;
                var gridPos = new Vector2Int(i, 1);
                ve.name = $"AccessorySlot_{i}";
                _slots[gridPos] = new InventorySlotUI(ve, callbacks, gridPos);
            }
        }


        #region Manipulator & Pointer Mapping

        private void SetupManipulator()
        {
            if (_rootVe == null) return;

            if (_interactionManipulator != null)
            {
                _interactionManipulator.Entered -= OnEquipmentEntered;
                _interactionManipulator.Left -= OnEquipmentLeft;
                _interactionManipulator.Clicked -= OnEquipmentClicked;
                _rootVe.RemoveManipulator(_interactionManipulator);
                _rootVe.UnregisterCallback<PointerMoveEvent>(OnEquipmentPointerMove, TrickleDown.TrickleDown);
                _rootVe.UnregisterCallback<PointerDownEvent>(OnEquipmentPointerDown, TrickleDown.TrickleDown);
                _rootVe.UnregisterCallback<PointerUpEvent>(OnEquipmentPointerUp, TrickleDown.TrickleDown);
            }

            _interactionManipulator = new VeInteractionManipulator();
            _interactionManipulator.Entered += OnEquipmentEntered;
            _interactionManipulator.Left += OnEquipmentLeft;
            _interactionManipulator.Clicked += OnEquipmentClicked;

            _rootVe.AddManipulator(_interactionManipulator);
            _rootVe.RegisterCallback<PointerMoveEvent>(OnEquipmentPointerMove, TrickleDown.TrickleDown);
            _rootVe.RegisterCallback<PointerDownEvent>(OnEquipmentPointerDown, TrickleDown.TrickleDown);
            _rootVe.RegisterCallback<PointerUpEvent>(OnEquipmentPointerUp, TrickleDown.TrickleDown);
        }

        private void OnEquipmentPointerMove(PointerMoveEvent evt)
        {
            _lastPointerPanelPos = evt.position;
            if (!_isPointerInside) return;

            var slot = GetSlotAtPointerPosition(_lastPointerPanelPos);
            UpdateHoveredSlot(slot);
        }

        private void OnEquipmentPointerDown(PointerDownEvent evt) => _lastPointerPanelPos = evt.position;
        private void OnEquipmentPointerUp(PointerUpEvent evt) => _lastPointerPanelPos = evt.position;

        private InventorySlotUI GetSlotAtPointerPosition(Vector2 panelPos)
        {
            foreach (var slot in _slots.Values)
            {
                var ve = slot.root;
                if (ve == null) continue;

                Rect bounds = ve.worldBound;
                if (bounds.width > 0f && bounds.height > 0f && bounds.Contains(panelPos))
                    return slot;
            }
            return null;
        }

        private void OnEquipmentEntered()
        {
            _isPointerInside = true;
            UpdateHoveredSlot(GetSlotAtPointerPosition(_lastPointerPanelPos));
        }

        private void OnEquipmentLeft()
        {
            _isPointerInside = false;

            if (_lastHoveredSlot != null)
            {
                var prev = _lastHoveredSlot;
                _lastHoveredSlot = null;
                OnSlotLeave(prev);
            }
        }

        private void OnEquipmentClicked(ClickType clickType)
        {
            var slot = GetSlotAtPointerPosition(_lastPointerPanelPos);
            if (slot == null) return;

            _lastHoveredSlot = slot;
            OnSlotClick(slot, clickType);
        }

        private void UpdateHoveredSlot(InventorySlotUI newSlot)
        {
            if (newSlot == _lastHoveredSlot) return;

            var prev = _lastHoveredSlot;
            _lastHoveredSlot = newSlot;

            if (prev != null) OnSlotLeave(prev);
            if (newSlot != null) OnSlotEnter(newSlot);
        }

        #endregion

        #region Slot Callbacks

        protected virtual void OnSlotEnter(SlotUI targetSlot) { }
        protected virtual void OnSlotLeave(SlotUI targetSlot) { }
        protected virtual void OnSlotClick(SlotUI targetSlot, ClickType clickType) { }

        internal Dictionary<Vector2Int, InventoryItemData> GetEquipmentItemDatas()
        {
            throw new NotImplementedException();
        }

        #endregion

        #endregion
    }
}