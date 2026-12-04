using System;
using System.Collections.Generic;

namespace Game.Utility
{
    public static class RandomUtil
    {
        private static global::System.Random _random;

        public static int Seed { get; private set; }

        public static double Value => _random.NextDouble();

        static RandomUtil()
        {
            SetSeed(Environment.TickCount);
        }

        public static void SetSeed(int seed)
        {
            Seed = seed;
            _random = new global::System.Random(seed);
        }

        public static bool Chance(double probability)
        {
            if (probability <= 0d)
            {
                return false;
            }
            if (probability >= 1d)
            {
                return true;
            }
            return _random.NextDouble() < probability;
        }

        public static int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }
            return _random.Next(minInclusive, maxExclusive);
        }

        public static int RangeInclusive(int minInclusive, int maxInclusive)
        {
            return Range(minInclusive, maxInclusive + 1);
        }

        public static double Range(double minInclusive, double maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }
            return minInclusive + _random.NextDouble() * (maxExclusive - minInclusive);
        }

        public static int Index(int count)
        {
            if (count <= 0)
            {
                return -1;
            }
            return _random.Next(0, count);
        }

        public static T Pick<T>(IReadOnlyList<T> list)
        {
            if (list == null || list.Count == 0)
            {
                return default;
            }
            return list[_random.Next(0, list.Count)];
        }

        public static int WeightedIndex<T>(IReadOnlyList<T> list, Func<T, double> weight)
        {
            if (list == null || list.Count == 0 || weight == null)
            {
                return -1;
            }

            var total = 0d;
            for(int i = 0; i < list.Count; ++i)
            {
                var w = weight(list[i]);
                if (w > 0d)
                {
                    total += w;
                }
            }
            if (total <= 0d)
            {
                return -1;
            }

            var roll = _random.NextDouble() * total;
            var acc = 0d;
            for(int i = 0; i < list.Count; ++i)
            {
                var w = weight(list[i]);
                if (w <= 0d)
                {
                    continue;
                }
                acc += w;
                if (roll < acc)
                {
                    return i;
                }
            }
            return list.Count - 1;
        }

        public static T PickWeighted<T>(IReadOnlyList<T> list, Func<T, double> weight)
        {
            var index = WeightedIndex(list, weight);
            return index < 0 ? default : list[index];
        }

        public static void Shuffle<T>(IList<T> list)
        {
            if (list == null)
            {
                return;
            }
            for(int i = list.Count - 1; i > 0; --i)
            {
                var j = _random.Next(0, i + 1);
                var temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}
