using Assets.Common.Interfaces;
using Assets.Global;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using Assets.Resources_moved.UI.UIToolkit;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.GUI.Prefabs.Slot
{
    public class SlotItemUI : VisualElement
    {
        private readonly VisualElement _root;
        private readonly VisualElement _backgroundPanel;
        private readonly VisualElement _highlightPanel;
        private readonly Image _iconImage;
        private readonly Image _subImagePanel;
        private readonly Label _numberLabel;
        private readonly Label _sizeLabel;

        private List<Texture2D> _subImages = new();
        private IGeneralDataContainer _itemData;
        private int _number;
        private bool _hasCustomHighlight;

        public VisualElement Root { get => _root; private set { } }

        public SlotItemUI(VisualElement root)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));

            VisualElementHandler.SetPickingModeRecursive(_root, PickingMode.Ignore);
            _root.style.position = Position.Absolute;

            _backgroundPanel = _root.Q<VisualElement>("BackgroundPanel");
            _highlightPanel = _root.Q<VisualElement>("HighlightPanel");
            _iconImage = _root.Q<Image>("IconImage");
            _subImagePanel = _root.Q<Image>("SubImagePanel");
            _numberLabel = _root.Q<Label>("NumberLabel");
            _sizeLabel = _root.Q<Label>("SizeLabel");

            if (_iconImage == null) Debug.LogWarning("IconImage not found in SlotItem!");
            if (_numberLabel == null) Debug.LogWarning("NumberLabel not found in SlotItem!");
            if (_highlightPanel == null) Debug.LogWarning("HighlightPanel not found in SlotItem!");
        }

        #region Item data

        public IGeneralDataContainer GetItemData() => _itemData;

        public void SetItemData(IGeneralDataContainer data)
        {
            _itemData = data;
            var invData = _itemData as IInventorySlotData;

            _backgroundPanel.visible = data != null;
            if (invData != null)
            {
                var color = ItemRarityHandler.GetColor(invData.Rarity);
                //var color = ItemRarityHandler.GetColor(ItemRarityHandler.GetRarity(invData));
                color.a = 0.5f;
                _backgroundPanel.style.backgroundColor = color;
            }

            if (_iconImage != null) _iconImage.image = data?.General.icon;
        }

        #endregion

        #region Counter label

        public int GetNumber() => _number;

        public void SetNumber(int number)
        {
            _number = Mathf.Max(0, number);
            if (_numberLabel == null) return;
            _numberLabel.text = _number.ToString();
        }

        public void SetNumberVisible(bool visible)
        {
            if (_numberLabel == null) return;
            _numberLabel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public bool IsNumberVisible()
            => _numberLabel != null && _numberLabel.style.display.value != DisplayStyle.None;

        #endregion

        #region Images / highlight

        public void SetBackgroundVisibility(bool isVisible) => _backgroundPanel.visible = isVisible;

        public void SetHighlightColor(Color color)
        {
            if (_highlightPanel == null) return;
            _hasCustomHighlight = true;
            _highlightPanel.style.backgroundColor = color;
        }

        public void UnsetHighlightColor()
        {
            if (_highlightPanel == null) return;
            _hasCustomHighlight = false;
            _highlightPanel.style.backgroundColor = Color.clear;
        }

        public bool HasCustomHighlight() => _hasCustomHighlight;

        public void SetHighlightRatio(float ratio)
        {
            if (_highlightPanel == null) return;
            var color = _highlightPanel.resolvedStyle.backgroundColor;
            color.a = Mathf.Clamp01(ratio);
            _highlightPanel.style.backgroundColor = color;
        }

        public void SetSubImage(Texture2D texture)
        {
            if (texture == null || _subImagePanel == null) return;
            _subImages.Add(texture);
        }

        #endregion

        #region Layout

        public void SetPosition(float x, float y)
        {
            _root.style.left = x;
            _root.style.top = y;
        }

        public void SetSize(float width, float height)
        {
            _root.style.width = width;
            _root.style.height = height;
        }

        public Vector2 GetSize()
        {
            float width = float.IsNaN(_root.resolvedStyle.width) ? 0f : _root.resolvedStyle.width;
            float height = float.IsNaN(_root.resolvedStyle.height) ? 0f : _root.resolvedStyle.height;

            if (width == 0f && _root.style.width.value.unit == LengthUnit.Pixel)
                width = _root.style.width.value.value;
            if (height == 0f && _root.style.height.value.unit == LengthUnit.Pixel)
                height = _root.style.height.value.value;

            return new Vector2(width, height);
        }

        public void AttachTo(VisualElement parent) => parent?.Add(_root);

        public void Detach() => _root.RemoveFromHierarchy();

        #endregion
    }
}
