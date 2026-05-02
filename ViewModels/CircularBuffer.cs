using System;

namespace SmartDeployTool.ViewModels
{
    internal sealed class CircularBuffer
    {
        private readonly double[] _buffer;
        private int _head;
        private int _count;

        public CircularBuffer(int capacity)
        {
            _buffer = new double[capacity];
            _head = 0;
            _count = 0;
        }

        public int Count => _count;

        public void Push(double value)
        {
            _buffer[_head] = value;
            _head = (_head + 1) % _buffer.Length;
            if (_count < _buffer.Length)
                _count++;
        }

        public double[] ToArray()
        {
            if (_count == 0) return Array.Empty<double>();

            var result = new double[_count];
            var start = (_count < _buffer.Length) ? 0 : _head;
            for (int i = 0; i < _count; i++)
            {
                result[i] = _buffer[(start + i) % _buffer.Length];
            }
            return result;
        }
    }
}
