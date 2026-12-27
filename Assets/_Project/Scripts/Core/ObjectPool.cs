using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    /// <summary>
    /// Lightweight pure C# generic object pool to minimize mobile GC allocations during combat, VFX, and looting.
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> _available;
        private readonly Func<T> _factory;
        private readonly Action<T> _onRent;
        private readonly Action<T> _onReturn;
        private readonly int _maxCapacity;

        public int AvailableCount => _available.Count;
        public int TotalCreated { get; private set; }

        public ObjectPool(Func<T> factory, int maxCapacity = 64, Action<T> onRent = null, Action<T> onReturn = null)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _maxCapacity = Math.Max(1, maxCapacity);
            _onRent = onRent;
            _onReturn = onReturn;
            _available = new Stack<T>(Math.Min(16, _maxCapacity));
        }

        public T Rent()
        {
            T item;
            if (_available.Count > 0)
            {
                item = _available.Pop();
            }
            else
            {
                item = _factory();
                TotalCreated++;
            }
            _onRent?.Invoke(item);
            return item;
        }

        public void Return(T item)
        {
            if (item == null) return;
            _onReturn?.Invoke(item);
            if (_available.Count < _maxCapacity)
            {
                _available.Push(item);
            }
        }
    }
}
