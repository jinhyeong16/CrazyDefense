using System;
using System.Collections;
using System.Collections.Generic;

public static class Extensions
{
    private const int Prime1 = 668265263;
    private const int Prime2 = 374761393;

    public static int Combine<T1>(T1 t1)
    {
        var hashT1 = t1?.GetHashCode() ?? 0;
        return hashT1;
    }

    public static int Combine<T1, T2>(T1 t1, T2 t2)
    {
        var hashT1 = t1?.GetHashCode() ?? 0;
        var hashT2 = t2?.GetHashCode() ?? 0;

        return HashCombineIntegers(hashT1, hashT2);
    }

    public static int Combine<T1, T2, T3>(T1 t1, T2 t2, T3 t3)
    {
        var hashT1 = t1?.GetHashCode() ?? 0;
        var hashT2 = t2?.GetHashCode() ?? 0;
        var hashT3 = t3?.GetHashCode() ?? 0;

        return HashCombineIntegers(hashT1, hashT2, hashT3);
    }

    public static int Combine<T1, T2, T3, T4>(T1 t1, T2 t2, T3 t3, T4 t4)
    {
        var hashT1 = t1?.GetHashCode() ?? 0;
        var hashT2 = t2?.GetHashCode() ?? 0;
        var hashT3 = t3?.GetHashCode() ?? 0;
        var hashT4 = t4?.GetHashCode() ?? 0;

        return HashCombineIntegers(hashT1, hashT2, hashT3, hashT4);
    }

    public static int Combine<T1, T2, T3, T4, T5>(T1 t1, T2 t2, T3 t3, T4 t4, T5 t5)
    {
        var hashT1 = t1?.GetHashCode() ?? 0;
        var hashT2 = t2?.GetHashCode() ?? 0;
        var hashT3 = t3?.GetHashCode() ?? 0;
        var hashT4 = t4?.GetHashCode() ?? 0;
        var hashT5 = t5?.GetHashCode() ?? 0;

        return HashCombineIntegers(hashT1, hashT2, hashT3, hashT4, hashT5);
    }

    public static int HashCombineIntegers(int hs1)
    {
        return hs1;
    }

    public static int HashCombineIntegers(int hs1, int hs2)
    {
        unchecked
        {
            var hash = Prime1 * Prime2 ^ hs1;
            hash = hash * Prime2 ^ hs2;
            return hash;
        }
    }

    public static int HashCombineIntegers(int hs1, int hs2, int hs3)
    {
        unchecked
        {
            var hash = Prime1 * Prime2 ^ hs1;
            hash = hash * Prime2 ^ hs2;
            hash = hash * Prime2 ^ hs3;
            return hash;
        }
    }

    public static int HashCombineIntegers(int hs1, int hs2, int hs3, int hs4)
    {
        unchecked
        {
            var hash = Prime1 * Prime2 ^ hs1;
            hash = hash * Prime2 ^ hs2;
            hash = hash * Prime2 ^ hs3;
            hash = hash * Prime2 ^ hs4;
            return hash;
        }
    }

    public static int HashCombineIntegers(int hs1, int hs2, int hs3, int hs4, int hs5)
    {
        unchecked
        {
            var hash = Prime1 * Prime2 ^ hs1;
            hash = hash * Prime2 ^ hs2;
            hash = hash * Prime2 ^ hs3;
            hash = hash * Prime2 ^ hs4;
            hash = hash * Prime2 ^ hs5;
            return hash;
        }
    }
    
    public static bool IsNullOrEmpty<T>(this T obj) where T : ICollection
    {
        return obj == null || obj.Count == 0;
    }

    public static bool IsNullOrEmpty<T>(this T[] objs)
    {
        return objs == null || objs.Length == 0;
    }

    public static bool IsValidIndex<T>(this T[] objs,int index) 
    {
        if (index < 0 ||
            index >= objs.COUNT())
            return false;

        return true;
    }

    public static int COUNT<T>(this T obj) where T : ICollection
    {
        if (obj == null)
            return 0;

        return obj.Count;
    }

    public static int COUNT<T>(this T[] objs)
    {
        if (objs == null)
            return 0;

        return objs.Length;
    }

    public static void Fire(this Action This)
    {
        if (This == null)
        {
            return;
        }

        This.Invoke();
    }

    public static void Fire<T1>(this Action<T1> This, T1 t1) 
    {
        if (This == null)
        {
            return;
        }

        This.Invoke(t1);
    }

    public static void Fire<T1, T2>(this Action<T1,T2> This, T1 t1, T2 t2) 
    {
        if (This == null)
        {
            return;
        }

        This.Invoke(t1, t2);
    }

    public static void Fire<T1, T2, T3>(this Action<T1, T2, T3> This, T1 t1, T2 t2,T3 t3)
    {
        if (This == null)
        {
            return;
        }

        This.Invoke(t1, t2, t3);
    }

    public static void Fire<T1, T2, T3, T4>(this Action<T1, T2, T3, T4> This, T1 t1, T2 t2, T3 t3, T4 t4)
    {
        if (This == null)
        {
            return;
        }

        This.Invoke(t1, t2, t3, t4);
    }

    public static void Fire<T1, T2, T3, T4, T5>(this Action<T1, T2, T3, T4, T5> This, T1 t1, T2 t2, T3 t3, T4 t4, T5 t5)
    {
        if (This == null)
        {
            return;
        }

        This.Invoke(t1, t2, t3, t4, t5);
    }

    public static TReturn Fire<TReturn>(this Func<TReturn> This) 
    {
        if (This == null)
            return default;

        return This.Invoke();
    }

    public static TReturn Fire<T1,TReturn>(this Func<T1,TReturn> This, T1 t1)
    {
        if (This == null)
            return default;

        return This.Invoke(t1);
    }

    public static TReturn Fire<T1, T2, TReturn>(this Func<T1,T2, TReturn> This, T1 t1,T2 t2)
    {
        if (This == null)
            return default;

        return This.Invoke(t1,t2);
    }

    public static TReturn Fire<T1, T2,T3, TReturn>(this Func<T1, T2, T3, TReturn> This, T1 t1, T2 t2, T3 t3)
    {
        if (This == null)
            return default;

        return This.Invoke(t1, t2, t3);
    }

    public static TReturn Fire<T1, T2, T3, T4, TReturn>(this Func<T1, T2, T3, T4, TReturn> This, T1 t1, T2 t2, T3 t3, T4 t4)
    {
        if (This == null)
            return default;

        return This.Invoke(t1, t2, t3, t4);
    }

    public static TReturn Fire<T1, T2, T3, T4,T5, TReturn>(this Func<T1, T2, T3, T4, T5, TReturn> This, T1 t1, T2 t2, T3 t3, T4 t4, T5 t5)
    {
        if (This == null)
            return default;

        return This.Invoke(t1, t2, t3, t4, t5);
    }

}

public static class NumberExtension 
{
    static string[] _numberTextArray;
    static string[] _intStrTimeArray;

    static int _intStrLength = 10000;

    static NumberExtension()
    {
        _numberTextArray = new string[_intStrLength];
        for(int i = 0; i < _intStrLength; ++i)
        {
            _numberTextArray[i] = i.ToString();
        }

        _intStrTimeArray = new string[10];
        for(int i = 0; i < _intStrTimeArray.Length; ++i)
        {
            _intStrTimeArray[i] = i.ToString("D2");
        }
    }

}

public static class StringExtension 
{

    public static bool IsNullOrEmpty(this string str) 
    {
        return string.IsNullOrEmpty(str);
    }

}

public static class IReadOnlyCollectionExtension
{
    public static bool IsNullOrEmptyReadOnly<T>(this IReadOnlyCollection<T> i_this)
    {
        if (i_this == null)
        {
            return true;
        }

        return (i_this.Count == 0);
    }
    
    public static int COUNTREADONLY<T>(this IReadOnlyCollection<T> obj)
    {
        if (obj == null)
            return 0;

        return obj.Count;
    }
}
