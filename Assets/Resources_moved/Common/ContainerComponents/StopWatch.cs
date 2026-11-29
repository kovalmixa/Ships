using UnityEngine;

namespace Assets.Resources_moved.Common.ContainerComponents
{
    [System.Serializable]
    public class StopWatch
    {
        private float _startTime;
        private float _totalValue = 0;
        private float _tickValue;
        private bool _tickOnce = false;

        public float Elapsed => _totalValue;

        public StopWatch(float startTime, float tickValue = 0f, bool tickOnce = false)
        {
            _startTime = startTime;
            _tickValue = tickValue;
            _tickOnce = tickOnce;
        }

        public StopWatch(StopWatch other)
        {
            _startTime = other._startTime;
            _totalValue = other._totalValue;
            _tickValue = other._tickValue;
        }

        public void RefreshTime(float time)
        {
            _startTime = time;
            _totalValue = 0f;
            Debug.Log("Refresh");
        }

        //public void UpdateTime(float globalTime) => _totalValue = globalTime - _startTime;
        public void UpdateTime(float globalTime)
        {
            _totalValue = globalTime - _startTime;
            Debug.Log($"{globalTime}, {_startTime}");
        }

        public bool IsTick() => _tickOnce ? _totalValue < _tickValue : _totalValue % _tickValue == 0;
    }
}