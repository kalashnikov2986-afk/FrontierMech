using System;
using UnityEngine;

[Serializable]
public struct FlagSet256
{
    // 用四个 ulong（64 位 × 4 = 256 位）
    [SerializeField] private ulong m_Block0;   // bits 0-63
    [SerializeField] private ulong m_Block1;   // bits 64-127
    [SerializeField] private ulong m_Block2;   // bits 128-191
    [SerializeField] private ulong m_Block3;   // bits 192-255

    public FlagSet256(ulong block0, ulong block1, ulong block2, ulong block3)
    {
        m_Block0 = block0;
        m_Block1 = block1;
        m_Block2 = block2;
        m_Block3 = block3;
    }

    public static FlagSet256 None => new FlagSet256(0UL, 0UL, 0UL, 0UL);

    public void Set(int bitIndex)
    {
        if (bitIndex < 0 || bitIndex >= 256) throw new ArgumentOutOfRangeException(nameof(bitIndex));
        if (bitIndex < 64)
        {
            m_Block0 |= (1UL << bitIndex);
        }
        else if (bitIndex < 128)
        {
            m_Block1 |= (1UL << (bitIndex - 64));
        }
        else if (bitIndex < 192)
        {
            m_Block2 |= (1UL << (bitIndex - 128));
        }
        else // bitIndex < 256
        {
            m_Block3 |= (1UL << (bitIndex - 192));
        }
    }

    public void Unset(int bitIndex)
    {
        if (bitIndex < 0 || bitIndex >= 256) throw new ArgumentOutOfRangeException(nameof(bitIndex));
        if (bitIndex < 64)
        {
            m_Block0 &= ~(1UL << bitIndex);
        }
        else if (bitIndex < 128)
        {
            m_Block1 &= ~(1UL << (bitIndex - 64));
        }
        else if (bitIndex < 192)
        {
            m_Block2 &= ~(1UL << (bitIndex - 128));
        }
        else
        {
            m_Block3 &= ~(1UL << (bitIndex - 192));
        }
    }

    public bool IsSet(int bitIndex)
    {
        if (bitIndex < 0 || bitIndex >= 256) throw new ArgumentOutOfRangeException(nameof(bitIndex));
        if (bitIndex < 64)
        {
            return (m_Block0 & (1UL << bitIndex)) != 0UL;
        }
        else if (bitIndex < 128)
        {
            return (m_Block1 & (1UL << (bitIndex - 64))) != 0UL;
        }
        else if (bitIndex < 192)
        {
            return (m_Block2 & (1UL << (bitIndex - 128))) != 0UL;
        }
        else
        {
            return (m_Block3 & (1UL << (bitIndex - 192))) != 0UL;
        }
    }

    public static FlagSet256 operator |(FlagSet256 a, FlagSet256 b)
    {
        return new FlagSet256(
            a.m_Block0 | b.m_Block0,
            a.m_Block1 | b.m_Block1,
            a.m_Block2 | b.m_Block2,
            a.m_Block3 | b.m_Block3
        );
    }

    public static FlagSet256 operator &(FlagSet256 a, FlagSet256 b)
    {
        return new FlagSet256(
            a.m_Block0 & b.m_Block0,
            a.m_Block1 & b.m_Block1,
            a.m_Block2 & b.m_Block2,
            a.m_Block3 & b.m_Block3
        );
    }

    public static FlagSet256 operator ^(FlagSet256 a, FlagSet256 b)
    {
        return new FlagSet256(
            a.m_Block0 ^ b.m_Block0,
            a.m_Block1 ^ b.m_Block1,
            a.m_Block2 ^ b.m_Block2,
            a.m_Block3 ^ b.m_Block3
        );
    }

    public static FlagSet256 operator ~(FlagSet256 a)
    {
        return new FlagSet256(
            ~a.m_Block0,
            ~a.m_Block1,
            ~a.m_Block2,
            ~a.m_Block3
        );
    }

    public bool Contains(FlagSet256 other)
    {
        return ((m_Block0 & other.m_Block0) == other.m_Block0)
            && ((m_Block1 & other.m_Block1) == other.m_Block1)
            && ((m_Block2 & other.m_Block2) == other.m_Block2)
            && ((m_Block3 & other.m_Block3) == other.m_Block3);
    }

    public (ulong Block0, ulong Block1, ulong Block2, ulong Block3) Raw
    {
        get { return (m_Block0, m_Block1, m_Block2, m_Block3); }
    }

    public override string ToString()
    {
        return $"FlagSet256(B0=0x{m_Block0:X16}, B1=0x{m_Block1:X16}, B2=0x{m_Block2:X16}, B3=0x{m_Block3:X16})";
    }
}
