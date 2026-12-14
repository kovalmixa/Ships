using Assets.Resources_moved.UI.GUI.Prefabs.Slot;
using Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data;
using Assets.Resources_moved.UI.UIToolkit;
using Entity.Controllers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.Cursor
{
    public enum CursorType { Common, Attack }
    public enum ClickType { None, ShortLmb, ShortRmb, LongLmb, LongRmb, ShortWheel, LongWheel }
    public enum MouseButton { None, Left, Right, Middle }

    [Serializable]
    public class CursorTypeTexture
    {
        public CursorType type;
        public Texture2D texture;
        public Vector2 offset;

        public CursorTypeTexture(Texture2D texture, Vector2 offset, CursorType type = CursorType.Common)
        {
            this.type = type;
            this.texture = texture;
            this.offset = offset;
        }
    }

    public class CursorFollowingObject
    {
        public GameObject gameObject;
        public float speed;
        public float delay;

        public CursorFollowingObject(GameObject gameobject, float speed, float delay = 0)
        {
            this.gameObject = gameobject;
            this.speed = speed;
            this.delay = delay;
        }
    }

    public class CursorController : SingletonMonoBehaviour<CursorController>
    {
        [SerializeField] private List<CursorTypeTexture> _cursorTextures;
        [SerializeField] private UIDocument _itemDocument;
        private SlotItemUI _slotItemUI;

        private List<CursorFollowingObject> _followingObjects = new List<CursorFollowingObject>();
        private Dictionary<float, Vector2> _followingObjectsPositions = new Dictionary<float, Vector2>();

        private class CursorClickController
        {
            private const float _longClickDelay = 0.3f;
            private float _pressStartTime;
            private MouseButton _currentButton;

            public ClickType type;

            public CursorClickController()
            {
                type = ClickType.None;
                _currentButton = MouseButton.None;
            }

            public void Update(MouseButton inputButton)
            {
                float time = Time.time;

                if (inputButton == MouseButton.None)
                {
                    type = ClickType.None;
                    _currentButton = MouseButton.None;
                    return;
                }

                if (_currentButton != inputButton)
                {
                    _currentButton = inputButton;
                    _pressStartTime = time;
                }

                float holdDuration = time - _pressStartTime;
                bool isLong = holdDuration >= _longClickDelay;

                switch (inputButton)
                {
                    case MouseButton.Left:
                        type = isLong ? ClickType.LongLmb : ClickType.ShortLmb;
                        break;
                    case MouseButton.Right:
                        type = isLong ? ClickType.LongRmb : ClickType.ShortRmb;
                        break;
                    case MouseButton.Middle:
                        type = isLong ? ClickType.LongWheel : ClickType.ShortWheel;
                        break;
                }
            }
        }
        private readonly CursorClickController _cursorClickController = new();
        public ClickType CurrentClickType => _cursorClickController.type;
        public bool IsLmbPressed => CurrentClickType == ClickType.ShortLmb || CurrentClickType == ClickType.LongLmb;
        public bool IsRmbPressed => CurrentClickType == ClickType.ShortRmb || CurrentClickType == ClickType.LongRmb;
        public bool IsWheelPressed => CurrentClickType == ClickType.ShortWheel || CurrentClickType == ClickType.LongWheel;

        private struct CursorSnapshot
        {
            public float time;
            public Vector2 position;
        }
        private Queue<CursorSnapshot> _cursorHistory = new Queue<CursorSnapshot>();
        private const float _maxHistoryDuration = 5f;

        public InventoryItemData CarriedInvItem
        {
            get => _slotItemUI.GetItemData() as InventoryItemData;
            set
            {
                var oldItem = _slotItemUI.GetItemData() as InventoryItemData;
                if (oldItem != null) oldItem.OnQuantityChanged -= UpdateCursorQuantityUI;

                _slotItemUI.SetItemData(value);
                _slotItemUI.SetBackgroundVisibility(false);

                if (value != null)
                {
                    value.OnQuantityChanged += UpdateCursorQuantityUI;

                    var style = _itemDocument.rootVisualElement.style;
                    var slotSize = SlotUI.SlotStyle.slotSize;
                    Vector2 invDims = value.InventoryOptions.SlotSize;

                    style.width = slotSize * invDims.x;
                    style.height = slotSize * invDims.y;

                    if (value.General != null && value.General.icon != null)
                    {
                        var texture = (Texture2D)value.General.icon;
                        var offset = new Vector2((slotSize * invDims.x) / 2f, (slotSize * invDims.y) / 2f);
                        style.translate = new StyleTranslate(new Translate(-offset.x, -offset.y));
                    }
                    else style.translate = Translate.None();
                    _itemDocument.rootVisualElement.style.display = DisplayStyle.Flex;

                    UpdateCursorQuantityUI();
                    SwitchCursorVisibility(false);
                }
                else
                {
                    if (_itemDocument != null && _itemDocument.rootVisualElement != null)
                        _itemDocument.rootVisualElement.style.display = DisplayStyle.None;

                    SetCursorByType(CursorType.Common);
                    SwitchCursorVisibility(true);
                }
            }
        }

        private void UpdateCursorQuantityUI()
        {
            var item = CarriedInvItem;
            if (item == null || _slotItemUI == null) return;

            var quantity = item.Quantity;
            _slotItemUI.SetNumber(quantity);
            _slotItemUI.SetNumberVisible(quantity > 1);
        }
        #region Unity lifecycle

        protected override void Awake()
        {
            base.Awake();
            _followingObjects = new List<CursorFollowingObject>();
            _followingObjectsPositions = new Dictionary<float, Vector2>();
        }

        private void Start()
        {
            SetCursorByType(CursorType.Common);

            var itemRoot = _itemDocument.rootVisualElement;
            _slotItemUI = new SlotItemUI(itemRoot);

            itemRoot.style.display = DisplayStyle.None;
            itemRoot.style.position = Position.Absolute;
            itemRoot.style.left = 0;
            itemRoot.style.top = 0;

            var item_cfo = new CursorFollowingObject(_itemDocument.gameObject, 0);
            AddFollowingObject(item_cfo);
        }

        #region Update

        private void UpdateCursorFollow()
        {
            Vector2 currentMousePos = Input.mousePosition;
            _cursorHistory.Enqueue(new CursorSnapshot { time = Time.time, position = currentMousePos });

            float oldestAllowedTime = Time.time - _maxHistoryDuration;
            while (_cursorHistory.Count > 0 && _cursorHistory.Peek().time < oldestAllowedTime) _cursorHistory.Dequeue();

            foreach (var obj in _followingObjects)
            {
                if (obj == null || obj.gameObject == null) continue;
                if (!_followingObjectsPositions.ContainsKey(obj.delay)) SetupObjectsPositions(obj);

                Vector2 targetScreenPos = GetPositionAtTime(Time.time - obj.delay);
                _followingObjectsPositions[obj.delay] = targetScreenPos;

                var uiDoc = obj.gameObject.GetComponent<UIDocument>();
                if (uiDoc != null && uiDoc.rootVisualElement.panel != null)
                {
                    Vector2 screenPosForPanel = new Vector2(targetScreenPos.x, Screen.height - targetScreenPos.y);
                    Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(uiDoc.rootVisualElement.panel, screenPosForPanel);

                    var rootStyle = uiDoc.rootVisualElement.style;
                    rootStyle.left = panelPosition.x;
                    rootStyle.top = panelPosition.y;
                }
                else
                {
                    Camera cam = Camera.main;
                    Vector3 worldTargetPos;
                    if (cam != null && obj.gameObject.GetComponent<RectTransform>() == null)
                    {
                        Vector3 screenPosWithZ = new Vector3(targetScreenPos.x, targetScreenPos.y, Mathf.Abs(cam.transform.position.z));
                        worldTargetPos = cam.ScreenToWorldPoint(screenPosWithZ);
                    }
                    else worldTargetPos = targetScreenPos;

                    if (obj.speed <= 0) obj.gameObject.transform.position = worldTargetPos;
                    else
                    {
                        obj.gameObject.transform.position = Vector3.MoveTowards(
                            obj.gameObject.transform.position,
                            worldTargetPos,
                            obj.speed * Time.deltaTime
                        );
                    }
                }
            }
        }

        #region Mouse buttons

        private MouseButton GetInputType()
        {
            if (Input.GetMouseButton(0) || Input.GetMouseButtonDown(0))
                return MouseButton.Left;
            if (Input.GetMouseButton(1) || Input.GetMouseButtonDown(1))
                return MouseButton.Right;
            if (Input.GetMouseButton(2) || Input.GetMouseButtonDown(2))
                return MouseButton.Middle;
            return MouseButton.None;
        }

        private void UpdateClickType()
        {
            MouseButton buttonEvent = GetInputType();
            _cursorClickController.Update(buttonEvent);
        }

        #endregion

        private void Update()
        {
            UpdateCursorFollow();
            UpdateClickType();
        }

        #endregion

        #endregion

        #region API

        public static ClickType ClickTypeFromButton(int button) => button switch
        {
            0 => ClickType.ShortLmb,
            1 => ClickType.ShortRmb,
            2 => ClickType.ShortWheel,
            _ => ClickType.None
        };

        #region Cursor texture

        public void SwitchCursorVisibility(bool isShowing) => UnityEngine.Cursor.visible = isShowing;

        public void SetCursorByType(CursorType type) => SetCursorTexture(_cursorTextures?.FirstOrDefault(x => x.type == type));

        protected void SetCursorTexture(CursorTypeTexture typeTexture)
        {
            if (typeTexture != null) UnityEngine.Cursor.SetCursor(typeTexture.texture, typeTexture.offset, CursorMode.Auto);
            else UnityEngine.Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        #endregion

        #region Cursor following object

        public void AddFollowingObject(CursorFollowingObject cursorFollowingObject)
        {
            if (cursorFollowingObject == null) return;

            if (!_followingObjects.Contains(cursorFollowingObject))
            {
                var uiDoc = cursorFollowingObject.gameObject.GetComponent<UIDocument>();
                if (uiDoc != null) VisualElementHandler.SetPickingModeRecursive(uiDoc.rootVisualElement, PickingMode.Ignore);

                _followingObjects.Add(cursorFollowingObject);
                SetupObjectsPositions(cursorFollowingObject);
            }
        }

        public void RemoveFollowingObject(CursorFollowingObject cursorFollowingObject)
        {
            if (cursorFollowingObject != null)
            {
                _followingObjects.Remove(cursorFollowingObject);
                CleanupUnusedDelays();
            }
        }

        private void SetupObjectsPositions(CursorFollowingObject cursorFollowingObject)
        {
            if (cursorFollowingObject == null) return;

            if (!_followingObjectsPositions.ContainsKey(cursorFollowingObject.delay))
            {
                Vector2 initialPos = GetPositionAtTime(Time.time - cursorFollowingObject.delay);
                _followingObjectsPositions[cursorFollowingObject.delay] = initialPos;

                if (cursorFollowingObject.gameObject != null)
                {
                    var uiDoc = cursorFollowingObject.gameObject.GetComponent<UIDocument>();
                    if (uiDoc != null)
                    {
                        uiDoc.rootVisualElement.style.left = initialPos.x;
                        uiDoc.rootVisualElement.style.top = Screen.height - initialPos.y;
                    }
                    else cursorFollowingObject.gameObject.transform.position = initialPos;
                }
            }
        }

        private Vector2 GetPositionAtTime(float targetTime)
        {
            if (_cursorHistory.Count == 0) return Input.mousePosition;
            CursorSnapshot[] snapshots = _cursorHistory.ToArray();
            if (targetTime <= snapshots[0].time) return snapshots[0].position;
            if (targetTime >= snapshots[snapshots.Length - 1].time) return snapshots[snapshots.Length - 1].position;

            for (int i = 0; i < snapshots.Length - 1; i++)
            {
                if (snapshots[i].time <= targetTime && snapshots[i + 1].time >= targetTime)
                {
                    float t = (targetTime - snapshots[i].time) / (snapshots[i + 1].time - snapshots[i].time);
                    return Vector2.Lerp(snapshots[i].position, snapshots[i + 1].position, t);
                }
            }

            return Input.mousePosition;
        }

        private void CleanupUnusedDelays()
        {
            var activeDelays = new HashSet<float>(_followingObjects.Select(o => o.delay));
            var keysToRemove = _followingObjectsPositions.Keys.Where(k => !activeDelays.Contains(k)).ToList();
            foreach (var key in keysToRemove) _followingObjectsPositions.Remove(key);
        }

        #endregion

        #endregion
    }
}