using System.Collections.Generic;
using System.Text;

namespace Game.Utility
{
    public static class StringBuilderPool
    {
        private const int InitialCapacity = 256;
        private const int MaxRetainCapacity = 8192;
        private const int MaxPoolCount = 8;

        private static readonly Stack<StringBuilder> _poolStack = new Stack<StringBuilder>(MaxPoolCount);

        public static StringBuilder Get()
        {
            if (_poolStack.Count == 0)
                return new StringBuilder(InitialCapacity);

            var builder = _poolStack.Pop();
            builder.Clear();
            return builder;
        }

        public static string Restore(StringBuilder builder)
        {
            if (builder == null)
                return string.Empty;

            var result = builder.ToString();
            Release(builder);
            return result;
        }

        public static void Release(StringBuilder builder)
        {
            if (builder == null)
                return;

            if (builder.Capacity > MaxRetainCapacity)
                return;

            if (_poolStack.Count >= MaxPoolCount)
                return;

            builder.Clear();
            _poolStack.Push(builder);
        }
    }
}
