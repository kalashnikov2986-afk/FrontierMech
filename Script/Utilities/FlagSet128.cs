using System;
using UnityEngine;

[Serializable]
public struct FlagSet128
{
    // 我们用两条 ulong（64 位）来凑 128 位
    [SerializeField]
    private ulong m_Low;   // 低 64 位 (bits 0-63)
    [SerializeField]
    private ulong m_High;  // 高 64 位 (bits 64-127)

    public FlagSet128(ulong low, ulong high)
    {
        m_Low = low;
        m_High = high;
    }

    public static FlagSet128 None => new FlagSet128(0UL, 0UL);

    // 设置某个 bit（bitIndex 从 0 到 127）
    public void Set(int bitIndex)
    {
        if (bitIndex < 0 || bitIndex >= 128) throw new ArgumentOutOfRangeException(nameof(bitIndex));
        if (bitIndex < 64)
        {
            m_Low |= (1UL << bitIndex);
        }
        else
        {
            m_High |= (1UL << (bitIndex - 64));
        }
    }

    // 清除某个 bit
    public void Unset(int bitIndex)
    {
        if (bitIndex < 0 || bitIndex >= 128) throw new ArgumentOutOfRangeException(nameof(bitIndex));
        if (bitIndex < 64)
        {
            m_Low &= ~(1UL << bitIndex);
        }
        else
        {
            m_High &= ~(1UL << (bitIndex - 64));
        }
    }

    // 判断某个 bit 是否被设置
    public bool IsSet(int bitIndex)
    {
        if (bitIndex < 0 || bitIndex >= 128) throw new ArgumentOutOfRangeException(nameof(bitIndex));
        if (bitIndex < 64)
        {
            return (m_Low & (1UL << bitIndex)) != 0UL;
        }
        else
        {
            return (m_High & (1UL << (bitIndex - 64))) != 0UL;
        }
    }

    // 支持 “或” 运算（合并标志）
    public static FlagSet128 operator |(FlagSet128 a, FlagSet128 b)
    {
        return new FlagSet128(a.m_Low | b.m_Low, a.m_High | b.m_High);
    }

    // 支持 “与” 运算
    public static FlagSet128 operator &(FlagSet128 a, FlagSet128 b)
    {
        return new FlagSet128(a.m_Low & b.m_Low, a.m_High & b.m_High);
    }

    // 支持 “异或” 运算
    public static FlagSet128 operator ^(FlagSet128 a, FlagSet128 b)
    {
        return new FlagSet128(a.m_Low ^ b.m_Low, a.m_High ^ b.m_High);
    }

    // 支持 “取反” 运算（所有位翻转）
    public static FlagSet128 operator ~(FlagSet128 a)
    {
        return new FlagSet128(~a.m_Low, ~a.m_High);
    }

    // 判断“是否包含” — a 包含 b 意味 a & b == b
    public bool Contains(FlagSet128 other)
    {
        return ((m_Low & other.m_Low) == other.m_Low)
               && ((m_High & other.m_High) == other.m_High);
    }

    // 返回原始数据，方便序列化或存储
    public (ulong Low, ulong High) Raw => (m_Low, m_High);

    public override string ToString()
    {
        return $"FlagSet128(Low=0x{m_Low:X16}, High=0x{m_High:X16})";
    }
}
