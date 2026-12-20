using Assets.Global.FileGlobal;
using Assets.Global.SceneHandlers.GameSession;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Resources_moved.UI.GUI.Inventory.Player
{
    public class PlayerInventoryController : SingletonMonoBehaviour<PlayerInventoryController>
    {
        private Dictionary<Vector2Int, InventoryItemData> _inventoryItems = new();
        private Dictionary<Vector2Int, InventoryItemData> _equipmentItems = new();

        public IReadOnlyDictionary<Vector2Int, InventoryItemData> InventoryItems => _inventoryItems;
        public IReadOnlyDictionary<Vector2Int, InventoryItemData> EquipmentItems => _equipmentItems;

        public event Action<IReadOnlyDictionary<Vector2Int, InventoryItemData>> InventoryChanged;
        public event Action<IReadOnlyDictionary<Vector2Int, InventoryItemData>> EquipmentChanged;

        private PlayerInventoryUI _playerInventoryUI;

        #region Setup

        public void SetPlayerInventoryUI(PlayerInventoryUI playerInventoryUI)
        {
            _playerInventoryUI = playerInventoryUI;
        }

        public void ClearPlayerInventoryUI(PlayerInventoryUI playerInventoryUI)
        {
            if (_playerInventoryUI == playerInventoryUI) _playerInventoryUI = null;
        }

        public async UniTask SetupInventoryData(List<InventorySlotDataSer> datas)
        {
            if (datas == null) return;

            foreach (var data in datas)
            {
                string assetKey = data.itemId + "_data";
                ScriptableObject rawAsset = await PrefabLoader.Instance.LoadAssetAsync<ScriptableObject>(assetKey);

                if (rawAsset == null)
                {
                    Debug.LogWarning($"[InitInventory] Не удалось загрузить ассет по ключу: {assetKey}");
                    continue;
                }

                if (rawAsset is not IInventorySlotData slotData)
                {
                    Debug.LogWarning($"[InitInventory] Ассет '{assetKey}' (тип: {rawAsset.GetType().Name}) не реализует IInventorySlotData!");
                    continue;
                }

                var slotItem = BuildInventorySlotData(slotData, data.quantity);
                _inventoryItems[data.position] = slotItem;
            }

            InventoryChanged?.Invoke(_inventoryItems);
        }

        public async UniTask SetupPlayerEquipmentData(List<InventorySlotDataSer> datas)
        {
            if (datas == null) return;

            foreach (var data in datas)
            {
                string assetKey = data.itemId + "_data";
                ScriptableObject rawAsset = await PrefabLoader.Instance.LoadAssetAsync<ScriptableObject>(assetKey);

                if (rawAsset == null)
                {
                    Debug.LogWarning($"[InitEquipment] Не удалось загрузить ассет по ключу: {assetKey}");
                    continue;
                }

                if (rawAsset is not IInventorySlotData slotData)
                {
                    Debug.LogWarning($"[InitEquipment] Ассет '{assetKey}' (тип: {rawAsset.GetType().Name}) не реализует IInventorySlotData!");
                    continue;
                }

                var slotItem = BuildInventorySlotData(slotData, data.quantity);
                _equipmentItems[data.position] = slotItem;
            }

            EquipmentChanged?.Invoke(_equipmentItems);
        }

        private InventoryItemData BuildInventorySlotData(IInventorySlotData isd, int quantity)
        {
            return isd == null ? null : new InventoryItemData(isd.General, isd.InventoryOptions, isd.Mods, isd.Rarity, quantity);
        }

        #endregion

        #region Sync

        public void SyncInventoryFromUI()
        {
            if (_playerInventoryUI == null) return;

            var uiItems = _playerInventoryUI.GetInventoryItemDatas();
            _inventoryItems = uiItems != null
                ? new Dictionary<Vector2Int, InventoryItemData>(uiItems)
                : new Dictionary<Vector2Int, InventoryItemData>();

            InventoryChanged?.Invoke(_inventoryItems);
        }

        public void SyncEquipmentFromUI()
        {
            if (_playerInventoryUI == null) return;

            var uiEquipment = _playerInventoryUI.GetEquipmentItemDatas();
            _equipmentItems = uiEquipment != null
                ? new Dictionary<Vector2Int, InventoryItemData>(uiEquipment)
                : new Dictionary<Vector2Int, InventoryItemData>();

            EquipmentChanged?.Invoke(_equipmentItems);
        }

        #endregion

        #region API

        public bool TryAddItem(InventoryItemData itemData)
        {
            if (_playerInventoryUI == null || !_playerInventoryUI.TryAddItem(itemData))
                return false;

            SyncInventoryFromUI();
            return true;
        }

        public bool TryRemoveItem(InventoryItemData itemData)
        {
            if (_playerInventoryUI == null || !_playerInventoryUI.TryRemoveItem(itemData))
                return false;

            SyncInventoryFromUI();
            return true;
        }

        #endregion
    }
}