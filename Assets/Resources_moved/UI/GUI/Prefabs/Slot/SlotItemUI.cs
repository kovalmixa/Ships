using Assets.Common.Interfaces;
using Assets.Resources_moved.UI.UIToolkit;
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.GUI.Prefabs.Slot
{
    public class SlotItemUI : VisualElement
    {
        private readonly VisualElement _root;
        private readonly Image _iconImage;
        private readonly Image _subImage;
        private readonly Label _numberLabel;

        private IGeneralDataContainer _itemData;
        private int _number;

        public VisualElement Root { get => _root; private set { } }

        public SlotItemUI(VisualElement root)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));

            VisualElementHandler.SetPickingModeRecursive(_root, PickingMode.Ignore);
            _root.style.position = Position.Absolute;

            _iconImage = _root.Q<Image>("IconImage");
            _subImage = _root.Q<Image>("SubImage");
            _numberLabel = _root.Q<Label>("NumberLabel");

            if (_iconImage == null) Debug.LogWarning("IconImage not found in SlotItem!");
            if (_numberLabel == null) Debug.LogWarning("NumberLabel not found in SlotItem!");
        }

        #region Item data

        public IGeneralDataContainer GetItemData() => _itemData;

        public void SetItemData(IGeneralDataContainer data)
        {
            _itemData = data;
            if (_iconImage == null) return;
            _iconImage.image = data?.General.icon;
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

        #region Sub image

        public Texture2D GetSubImage() => _subImage?.image as Texture2D;

        public void SetSubImage(Texture2D texture)
        {
            if (_subImage != null) _subImage.image = texture;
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
