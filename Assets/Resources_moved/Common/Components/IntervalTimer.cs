using System;

namespace Assets.Resources_moved.Common.ContainerComponents
{
    [Serializable]
    public class IntervalTimer
    {
        private float _lastTickTime;
        public float Interval { get; set; }

        public IntervalTimer(float currentTime, float interval)
        {
            _lastTickTime = currentTime;
            Interval = interval;
        }

        public bool TryTick(float currentTime)
        {
            if (Interval <= 0f) return false;
            if (currentTime - _lastTickTime >= Interval)
            {
                _lastTickTime += Interval;
                return true;
            }
            return false;
        }

        public void Reset(float currentTime) => _lastTickTime = currentTime;
    }
}