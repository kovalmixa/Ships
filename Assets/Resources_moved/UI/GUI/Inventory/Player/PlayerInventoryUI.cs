using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.GUI.Inventory.Player
{
    public class PlayerInventoryUI : UIWindow
    {
        [SerializeField] private Inventory _inventory;
        [SerializeField] private EquipmentSetterUI _equipmentSetterUI;
        [SerializeField] private StatPanelUI _statPanelUI;

        private PlayerInventoryController _inventoryController;
        private bool _isInventorySubscribed;
        private bool _isEquipmentSubscribed;

        #region Setup

        protected override void Awake()
        {
            base.Awake();

            _inventoryController = PlayerInventoryController.Instance;
            if (_inventoryController == null)
            {
                Debug.LogError($"{nameof(PlayerInventoryUI)}: PlayerInventoryController.Instance is null.", this);
                return;
            }

            _inventoryController.SetPlayerInventoryUI(this);

            var root = RootVisualElement;
            if (root == null)
            {
                Debug.LogError($"{nameof(PlayerInventoryUI)}: RootVisualElement is null.", this);
                return;
            }

            var inventoryVe = root.Q<VisualElement>("Inventory");
            var equipmentSetterVe = root.Q<VisualElement>("EquipmentSetter");
            var statPanelVe = root.Q<VisualElement>("StatPanel");

            if (inventoryVe != null) InitInventoryAsync(inventoryVe).Forget();
            if (equipmentSetterVe != null) InitEquipmentSetterAsync(equipmentSetterVe).Forget();
            if (statPanelVe != null) InitStatPanelAsync(statPanelVe).Forget();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (_inventoryController != null) _inventoryController.ClearPlayerInventoryUI(this);
        }

        private async UniTaskVoid InitInventoryAsync(VisualElement inventoryVe)
        {
            await _inventory.SetupAsync(inventoryVe);
            RegisterPointerCollisionForSingleElement(inventoryVe);

            SubscribeInventoryEvents();

            var savedItems = new Dictionary<Vector2Int, InventoryItemData>(_inventoryController.InventoryItems);
            _inventory.SetupInventoryItems(savedItems);
        }

        private async UniTaskVoid InitEquipmentSetterAsync(VisualElement equipmentSetterVe)
        {
            await _equipmentSetterUI.SetupAsync(equipmentSetterVe);
            RegisterPointerCollisionForSingleElement(equipmentSetterVe);
            SubscribeEquipmentEvents();
            var savedEquipment = new Dictionary<Vector2Int, InventoryItemData>(_inventoryController.EquipmentItems);
            //_equipmentSetterUI.SetupEquipmentItems(savedEquipment);
        }

        private async UniTaskVoid InitStatPanelAsync(VisualElement statPanelVe)
        {
            await _statPanelUI.SetupAsync(statPanelVe);
            RegisterPointerCollisionForSingleElement(statPanelVe);
        }

        private void SubscribeInventoryEvents()
        {
            if (_isInventorySubscribed) return;
            _inventory.StateChanged += HandleInventoryUiChanged;
            _isInventorySubscribed = true;
        }

        private void SubscribeEquipmentEvents()
        {
            if (_isEquipmentSubscribed) return;
            _equipmentSetterUI.StateChanged += HandleEquipmentUiChanged;
            _isEquipmentSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (_isInventorySubscribed)
            {
                _inventory.StateChanged -= HandleInventoryUiChanged;
                _isInventorySubscribed = false;
            }

            if (_isEquipmentSubscribed)
            {
                _equipmentSetterUI.StateChanged -= HandleEquipmentUiChanged;
                _isEquipmentSubscribed = false;
            }
        }

        private void HandleInventoryUiChanged() => _inventoryController?.SyncInventoryFromUI();
        private void HandleEquipmentUiChanged() => _inventoryController?.SyncEquipmentFromUI();

        #endregion

        #region API

        public Dictionary<Vector2Int, InventoryItemData> GetInventoryItemDatas() => _inventory.GetInventoryItemDatas();

        public Dictionary<Vector2Int, InventoryItemData> GetEquipmentItemDatas() => _equipmentSetterUI.GetEquipmentItemDatas();

        public bool TryAddItem(InventoryItemData itemData) => _inventory.TryAddInventoryItem(itemData);

        public bool TryRemoveItem(InventoryItemData itemData) => _inventory.TryRemoveItemWithData(itemData);

        #endregion
    }
}