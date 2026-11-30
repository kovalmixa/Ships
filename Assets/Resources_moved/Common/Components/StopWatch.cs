namespace Assets.Resources_moved.Common.ContainerComponents
{
    [System.Serializable]
    public class StopWatch
    {
        private float _startTime;
        private float _totalValue = 0;
        private readonly bool _tickOnce = false;
      
        public float TotalValue => _totalValue;
        public float TickValue;

        public float Elapsed => _totalValue;

        public StopWatch(float startTime, float tickValue = 0f, bool tickOnce = false)
        {
            _startTime = startTime;
            TickValue = tickValue;
            _tickOnce = tickOnce;
        }

        public StopWatch(StopWatch other)
        {
            _startTime = other._startTime;
            _totalValue = other._totalValue;
            TickValue = other.TickValue;
        }

        public void RefreshTime(float time)
        {
            _startTime = time;
            _totalValue = 0f;
        }

        public void UpdateTime(float globalTime) => _totalValue = globalTime - _startTime;

        public bool IsTick() => _tickOnce ? _totalValue < TickValue : _totalValue % TickValue == 0;
    }
}