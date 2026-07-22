namespace SpresenseDebugger.Models
{
    public sealed class HandshakeTransitionDetector
    {
        private bool? _previous;

        public bool Observe(bool? current)
        {
            if (!current.HasValue) return false;

            var isRisingEdge = _previous == false && current.Value;
            _previous = current.Value;
            return isRisingEdge;
        }

        public void Reset() => _previous = null;
    }
}
