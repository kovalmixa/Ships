using System;
using System.Collections.Generic;
using Assets.Common.Interfaces;
using Assets.Global.FileGlobal;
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

    public enum SlotCallbackMode { Default, NoOp, Clear }

    public struct SlotCallbacks
    {
        public Action<SlotUI, ClickType> OnClick { get; set; }
        public Action<SlotUI> OnEnter { get; set; }
        public Action<SlotUI> OnLeave { get; set; }
        public Action<SlotUI> OnDown { get; set; }
        public Action<SlotUI> OnUp { get; set; }
        public Action<SlotUI> OnHoverStart { get; set; }
        public Action<SlotUI> OnHoverEnd { get; set; }

        private bool _disableDefaultHighlight;

        public bool UseDefaultHighlight
        {
            get => !_disableDefaultHighlight;
            set => _disableDefaultHighlight = !value;
        }

        public SlotCallbackMode CallbackMode
        {
            set => ApplyMode(value);
        }

        public void ApplyMode(SlotCallbackMode mode)
        {
            switch (mode)
            {
                case SlotCallbackMode.Default:
                    break;

                case SlotCallbackMode.NoOp:
                    OnClick = static (_, _) => { };
                    OnEnter = static _ => { };
                    OnLeave = static _ => { };
                    OnDown = static _ => { };
                    OnUp = static _ => { };
                    OnHoverStart = static _ => { };
                    OnHoverEnd = static _ => { };
                    break;

                case SlotCallbackMode.Clear:
                    OnClick = null;
                    OnEnter = null;
                    OnLeave = null;
                    OnDown = null;
                    OnUp = null;
                    OnHoverStart = null;
                    OnHoverEnd = null;
                    break;
            }
        }
    }

    public class SlotUI
    {
        private const float DefaultHighlightStrength = 0.3f;

        protected Image backgroundImage;
        protected VisualTreeAsset slotItemPrefab;
        protected SlotItemData slotItemData;
        protected SlotItemUI slotItemUI;
        protected Dictionary<EventType, float> pointerEventLightenAmounts = new();
        protected SlotCallbacks callbacks;

        private VeInteractionManipulator _interaction;

        public readonly VisualElement root;

        public static SlotStyle SlotStyle => new SlotStyle();

        #region Setup

        public SlotUI(VisualElement root, SlotCallbacks callbacks = default)
        {
            this.root = root;
            this.callbacks = callbacks;

            backgroundImage = this.root.Q<Image>("BackgroundImage");
            SpawnSlotItemUI();
            ResetSlotItemVisual();

            if (backgroundImage == null) return;

            SetupFillColors();
            SetupInteraction();
        }

        private void SetupInteraction()
        {
            _interaction = new VeInteractionManipulator();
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
            const float enterLighten = 0.7f;
            const float downLighten = 1f;
            const float leaveLighten = 0f;
            const float upLighten = enterLighten;

            SetupEventLighten(EventType.Enter, enterLighten);
            SetupEventLighten(EventType.Leave, leaveLighten);
            SetupEventLighten(EventType.Down, downLighten);
            SetupEventLighten(EventType.Up, upLighten);
        }

        private void SetupEventLighten(EventType type, float lightenAmount) =>
            pointerEventLightenAmounts[type] = lightenAmount;

        protected virtual void OnEnterEvent()
        {
            callbacks.OnEnter?.Invoke(this);
            ApplyDefaultHighlight(EventType.Enter);
        }

        protected virtual void OnLeaveEvent()
        {
            callbacks.OnLeave?.Invoke(this);
            ApplyDefaultHighlight(EventType.Leave);
        }

        protected virtual void OnDownEvent()
        {
            callbacks.OnDown?.Invoke(this);
            ApplyDefaultHighlight(EventType.Down);
        }

        protected virtual void OnPointerUpEvent()
        {
            callbacks.OnUp?.Invoke(this);
            ApplyDefaultHighlight(EventType.Up);
        }

        protected virtual void OnClickEvent(ClickType click) => callbacks.OnClick?.Invoke(this, click);

        protected virtual void OnHoverStartEvent() => callbacks.OnHoverStart?.Invoke(this);

        protected virtual void OnHoverEndEvent() => callbacks.OnHoverEnd?.Invoke(this);

        #endregion

        #region API — Data

        public virtual IGeneralDataContainer GetItemData() => slotItemData;

        public bool HasItem() => GetItemData() != null;

        public virtual void SetItem(SlotItemData newItemData)
        {
            if (newItemData == null)
            {
                ClearSlot();
                return;
            }

            slotItemData = newItemData;
            if (slotItemUI == null) SpawnSlotItemUI();
            slotItemUI?.SetItemData(newItemData);
        }

        public virtual void ClearSlot()
        {
            slotItemData = null;
            ResetSlotItemVisual();
        }

        #endregion

        #region API — Highlight

        public void SetHighlightColor(Color color) => GetActiveView()?.SetHighlightColor(color);

        public void UnsetHighlightColor() => GetActiveView()?.UnsetHighlightColor();

        public void SetHighlightRatio(float ratio) => GetActiveView()?.SetHighlightRatio(ratio);

        #endregion

        #region API — Visual

        public void SetItemBackgroundVisibility(bool isVisible) =>
            GetActiveView()?.SetBackgroundVisibility(isVisible);

        public void RefreshHover() => OnEnterEvent();

        #endregion

        #region Internals

        protected virtual SlotItemUI GetActiveView() => slotItemUI;

        private void ApplyDefaultHighlight(EventType type)
        {
            if (!callbacks.UseDefaultHighlight) return;

            var view = GetActiveView();
            if (view == null || view.HasCustomHighlight()) return;

            view.SetHighlightRatio(pointerEventLightenAmounts[type] * DefaultHighlightStrength);
        }

        private void ResetSlotItemVisual()
        {
            slotItemUI?.SetItemData(null);
            slotItemUI?.SetNumberVisible(false);
        }

        private void SpawnSlotItemUI()
        {
            if (slotItemUI != null) return;

            if (slotItemPrefab == null) slotItemPrefab = PrefabLoader.Instance.LoadAssetSync<VisualTreeAsset>("SlotItem");
            if (slotItemPrefab == null)
            {
                Debug.LogWarning("Unable to find slot item prefab");
                return;
            }

            slotItemUI = new SlotItemUI(slotItemPrefab.CloneTree());
            slotItemUI.AttachTo(root);

            ApplyResolvedSize();

            if (root == null) return;

            EventCallback<GeometryChangedEvent> onGeometryChanged = null;
            onGeometryChanged = _ => ApplyResolvedSize();

            root.UnregisterCallback(onGeometryChanged);
            root.RegisterCallback(onGeometryChanged);

            void ApplyResolvedSize()
            {
                if (slotItemUI == null) return;
                if (TryGetResolvedSize(out float width, out float height)) slotItemUI.SetSize(width, height);
                else slotItemUI.SetSize(SlotStyle.slotSize, SlotStyle.slotSize);
            }

            bool TryGetResolvedSize(out float width, out float height)
            {
                width = 0f;
                height = 0f;

                VisualElement target = backgroundImage ?? root;
                if (target == null) return false;

                var resolved = target.resolvedStyle;
                float w = resolved.width;
                float h = resolved.height;

                if (float.IsNaN(w) || float.IsNaN(h) || w <= 0.5f || h <= 0.5f)
                {
                    Rect rect = target.worldBound;
                    w = rect.width;
                    h = rect.height;
                }

                if (float.IsNaN(w) || float.IsNaN(h) || w <= 0.5f || h <= 0.5f)
                    return false;

                width = w;
                height = h;
                return true;
            }
        }

        #endregion
    }
}