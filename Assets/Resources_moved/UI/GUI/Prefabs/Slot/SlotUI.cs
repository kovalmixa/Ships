using System;
using System.Collections.Generic;
using Assets.Common.Interfaces;
using Assets.Global.FileGlobal;
using Assets.Global.Math;
using Assets.Resources_moved.UI.Cursor;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.GUI.Prefabs.Slot
{
    public class SlotStyle
    {
        public Color slotBackgroundColor = new(0f, 0f, 0f, 0.4f);
        public float slotSize = 64;
        public float slotMargin = 2f;

        public float TotalSlotWidth => slotSize + slotMargin * 2;
    }

    public enum EventType { Enter, Leave, Down, Up }

    public class SlotUI
    {
        protected Image backgroundImage;
        protected VisualTreeAsset slotItemPrefab;
        protected SlotItemData slotItemData;
        protected SlotItemUI slotItemUI;
        protected Dictionary<EventType, Color> pointerEventColors = new();
        protected Action<SlotUI, ClickType> onClick;

        private SlotInteractionManipulator _interaction;

        public readonly VisualElement root;

        public static SlotStyle SlotStyle => new SlotStyle();

        #region Setup

        public SlotUI(VisualElement root, Action<SlotUI, ClickType> onClick)
        {
            this.root = root;
            this.onClick = onClick;

            backgroundImage = this.root.Q<Image>("BackgroundImage");
            if (backgroundImage == null) return;

            SetupFillColors();
            SetupInteraction();
        }

        private void SetupInteraction()
        {
            _interaction = new SlotInteractionManipulator();
            _interaction.Entered += OnEnterEvent;
            _interaction.Left += OnLeaveEvent;
            _interaction.Pressed += _ => OnDownEvent();
            _interaction.Released += _ => OnPointerUpEvent();
            _interaction.Clicked += OnClickEvent;
            _interaction.HoverStarted += OnHoverStartEvent;
            _interaction.HoverEnded += OnHoverEndEvent;
            backgroundImage.AddManipulator(_interaction);
        }

        protected virtual void SetupFillColors()
        {
            var enterColor = ColorHandler.LightUpColor(SlotStyle.slotBackgroundColor, 0.7f);
            var downColor = ColorHandler.LightUpColor(SlotStyle.slotBackgroundColor, 1f);
            var leaveColor = SlotStyle.slotBackgroundColor;
            var upColor = enterColor;

            SetupEventCollorFill(EventType.Enter, enterColor);
            SetupEventCollorFill(EventType.Leave, leaveColor);
            SetupEventCollorFill(EventType.Down, downColor);
            SetupEventCollorFill(EventType.Up, upColor);
        }

        private void SetupEventCollorFill(EventType type, Color color) => pointerEventColors[type] = color;

        protected virtual void SetBackgroundColor(Color newColor)
        {
            if (backgroundImage == null) return;
            backgroundImage.style.backgroundColor = newColor;
        }

        protected virtual void OnEnterEvent() => SetBackgroundColor(pointerEventColors[EventType.Enter]);
        protected virtual void OnLeaveEvent() => SetBackgroundColor(pointerEventColors[EventType.Leave]);
        protected virtual void OnDownEvent() => SetBackgroundColor(pointerEventColors[EventType.Down]);
        protected virtual void OnPointerUpEvent() => SetBackgroundColor(pointerEventColors[EventType.Up]);

        protected virtual void OnClickEvent(ClickType click) => onClick?.Invoke(this, click);
        protected virtual void OnHoverStartEvent() { }
        protected virtual void OnHoverEndEvent() { }

        #endregion

        #region API

        public virtual IGeneralDataContainer GetItemData() => slotItemData;

        public bool HasItem() => GetItemData() != null;

        public virtual void SetItem(SlotItemData newItemData)
        {
            if (newItemData == null) { ClearSlot(); return; }

            slotItemData = newItemData;
            if (slotItemUI == null) SpawnSlotItemUI();
            slotItemUI?.SetItemData(newItemData);
        }

        public virtual void ClearSlot()
        {
            slotItemUI?.Detach();
            slotItemUI = null;
            slotItemData = null;
        }

        private void SpawnSlotItemUI()
        {
            if (slotItemPrefab == null)
                slotItemPrefab = PrefabLoader.Instance.LoadAssetSync<VisualTreeAsset>("SlotItem");

            if (slotItemPrefab == null)
            {
                Debug.LogWarning("Unable to find slot item prefab");
                return;
            }

            slotItemUI = new SlotItemUI(slotItemPrefab.CloneTree());
            slotItemUI.AttachTo(root);
        }

        #endregion
    }
}
