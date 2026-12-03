using System;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.Cursor
{
    public static class ClickRules
    {
        public const float longClickDelay = 0.3f;
        public const float hoverDelay = 0.5f;
    }

    public class SlotInteractionManipulator : PointerManipulator
    {
        public event Action Entered;
        public event Action Left;
        public event Action HoverStarted;
        public event Action HoverEnded;
        public event Action<int> Pressed;
        public event Action<int> Released;
        public event Action<ClickType> Clicked;

        private readonly long _longClickMs;
        private readonly long _hoverMs;

        private IVisualElementScheduledItem _longClickTimer;
        private IVisualElementScheduledItem _hoverTimer;
        private bool _hoverActive;

        private int _pointerId = -1;
        private int _button = -1;
        private bool _longFired;

        public SlotInteractionManipulator(float longClickDelay = ClickRules.longClickDelay,
            float hoverDelay = ClickRules.hoverDelay)
        {
            _longClickMs = (long)(longClickDelay * 1000f);
            _hoverMs = (long)(hoverDelay * 1000f);
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerEnterEvent>(OnEnter);
            target.RegisterCallback<PointerLeaveEvent>(OnLeave);
            target.RegisterCallback<PointerDownEvent>(OnDown);
            target.RegisterCallback<PointerUpEvent>(OnUp);
            target.RegisterCallback<PointerCancelEvent>(OnCancel);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerEnterEvent>(OnEnter);
            target.UnregisterCallback<PointerLeaveEvent>(OnLeave);
            target.UnregisterCallback<PointerDownEvent>(OnDown);
            target.UnregisterCallback<PointerUpEvent>(OnUp);
            target.UnregisterCallback<PointerCancelEvent>(OnCancel);
            ResetPress();
            StopHoverTimer();
        }

        #region Hover

        private void OnEnter(PointerEnterEvent evt)
        {
            Entered?.Invoke();
            StartHoverTimer();
        }

        private void OnLeave(PointerLeaveEvent evt)
        {
            ResetPress();               // уход курсора отменяет начатое нажатие
            EndHover();
            Left?.Invoke();
        }

        private void StartHoverTimer()
        {
            StopHoverTimer();
            _hoverTimer = target.schedule.Execute(() =>
            {
                _hoverActive = true;
                HoverStarted?.Invoke();
            }).StartingIn(_hoverMs);
        }

        private void StopHoverTimer()
        {
            _hoverTimer?.Pause();
            _hoverTimer = null;
        }

        private void EndHover()
        {
            StopHoverTimer();
            if (!_hoverActive) return;
            _hoverActive = false;
            HoverEnded?.Invoke();
        }

        #endregion

        #region Press / click

        private void OnDown(PointerDownEvent evt)
        {
            if (_pointerId != -1) return;           // уже отслеживаем другое нажатие

            _pointerId = evt.pointerId;
            _button = evt.button;
            _longFired = false;

            EndHover();                             // тултип прячется при нажатии
            Pressed?.Invoke(_button);

            int button = _button;
            _longClickTimer = target.schedule.Execute(() =>
            {
                _longFired = true;
                Clicked?.Invoke(ToLong(button));    // долгий клик срабатывает во время удержания
            }).StartingIn(_longClickMs);
        }

        private void OnUp(PointerUpEvent evt)
        {
            if (evt.pointerId != _pointerId || evt.button != _button) return;

            bool wasLong = _longFired;
            int button = _button;
            ResetPress();

            Released?.Invoke(button);
            if (!wasLong) Clicked?.Invoke(ToShort(button));

            StartHoverTimer();                      // курсор всё ещё над элементом
        }

        private void OnCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId != _pointerId) return;

            int button = _button;
            ResetPress();
            Released?.Invoke(button);
        }

        private void ResetPress()
        {
            _longClickTimer?.Pause();
            _longClickTimer = null;
            _pointerId = -1;
            _button = -1;
            _longFired = false;
        }

        #endregion

        private static ClickType ToShort(int button) => button switch
        {
            0 => ClickType.ShortLmb,
            1 => ClickType.ShortRmb,
            2 => ClickType.ShortWheel,
            _ => ClickType.None
        };

        private static ClickType ToLong(int button) => button switch
        {
            0 => ClickType.LongLmb,
            1 => ClickType.LongRmb,
            2 => ClickType.LongWheel,
            _ => ClickType.None
        };
    }
}
