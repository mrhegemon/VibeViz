using System;

namespace XrMusicViz.Core
{
    /// <summary>Delay analysis windows and their matching playhead, never the sound or the input path.</summary>
    public sealed class VisualDelay
    {
        // At 240 frames/s, 300 ms needs 72 history slots plus the current sample.
        const int Capacity = 80;
        readonly double[] _times = new double[Capacity];
        readonly int[] _steps = new int[Capacity];
        readonly float[] _windows;
        readonly int _size;
        int _first, _count;

        public VisualDelay(int size)
        {
            _size = size;
            _windows = new float[Capacity * size];
        }

        public void Reset()
        {
            _first = _count = 0;
        }

        public int Process(float[] window, int step, double now, int delayMs)
        {
            if (delayMs <= 0) { Reset(); return step; }
            if (_count == Capacity) Drop();
            int slot = (_first + _count++) % Capacity;
            _times[slot] = now;
            _steps[slot] = step;
            Array.Copy(window, 0, _windows, slot * _size, _size);
            double cutoff = now - delayMs * 0.001;
            while (_count > 1 && _times[(_first + 1) % Capacity] <= cutoff) Drop();
            if (_times[_first] > cutoff)
            {
                Array.Clear(window, 0, window.Length);
                return -1;
            }
            Array.Copy(_windows, _first * _size, window, 0, _size);
            return _steps[_first];
        }

        void Drop()
        {
            _first = (_first + 1) % Capacity;
            _count--;
        }
    }
}
