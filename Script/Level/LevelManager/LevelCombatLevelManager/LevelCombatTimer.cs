using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

//-----------------------------------
// LevelSimpleTimer  （非 MonoBehaviour）
// - 目的：为关卡提供极简“正/反计时 + 里程碑”能力（结束视为里程碑）
// - 做法：内部用 Stopwatch 记录真实时间；只暴露 Start/Stop/Pause/Reset/Set 五个接口；
//        在“读取时间属性”时做里程碑越界检测并触发回调（无需额外 Tick/Update）。
//-----------------------------------
public class LevelCombatTimer
{
    //-----------------------------------
    // 回调
    //-----------------------------------
    // 里程碑到达（结束也包含在里程碑中）
    // - 正计时：参数为“触发的累计用时（秒）”，若设定了 Duration，结束里程碑值==Duration
    // - 反计时：参数为“触发的剩余秒数（秒）”，结束里程碑值==0
    public Action<float> m_OnMilestone;

    //-----------------------------------
    // 配置
    //-----------------------------------
    public struct Config
    {
        public bool m_CountUp;                 // true=正计时；false=反计时
        public float m_Duration;               // 反计时起始时长；正计时可选“目标时长”（用于结束里程碑）
        public bool m_IncludeEndMilestone;     // 是否自动把“结束”加入里程碑（反计时=0；正计时=Duration>0）
        public float[] m_Milestones;           // 正计时：按“累计用时秒”填；反计时：按“剩余秒”填（如 60,30,10,0）

        public static Config DefaultForward(float duration = 0.0f, params float[] milestones)
        {
            Config c;
            c.m_CountUp = true;
            c.m_Duration = duration;
            c.m_IncludeEndMilestone = duration > 0.0f;
            c.m_Milestones = milestones;
            return c;
        }

        public static Config DefaultBackward(float duration, params float[] milestones)
        {
            Config c;
            c.m_CountUp = false;
            c.m_Duration = duration;
            c.m_IncludeEndMilestone = true; // 反计时默认包含 0 秒
            c.m_Milestones = milestones;
            return c;
        }
    }

    //-----------------------------------
    // 运行态
    //-----------------------------------
    private bool m_CountUp = true;
    private float m_Duration = 0.0f;
    private bool m_IncludeEndMilestone = false;

    private readonly List<float> m_Milestones = new List<float>(); // 已去重+排序
    private bool[] m_Fired = Array.Empty<bool>();

    private bool m_IsRunning = false;
    private bool m_IsPaused = false;

    private readonly Stopwatch m_Watch = new Stopwatch();
    private float m_ElapsedBase = 0.0f;        // 历史累计（暂停/停止后保留）
    private float m_LastSampleElapsed = 0.0f;  // 上次读取属性时的“累计用时”

    private const float EPS = 1e-4f;

    //-----------------------------------
    // 只读（读取时会做里程碑检测）
    //-----------------------------------
    public float ElapsedSec
    {
        get
        {
            float nowElapsed = GetElapsedNow();
            TryFireMilestones(m_LastSampleElapsed, nowElapsed);
            m_LastSampleElapsed = nowElapsed;
            return nowElapsed;
        }
    }

    public float RemainingSec   // 反计时常用；正计时若未设 Duration 则返回 +∞
    {
        get
        {
            float nowElapsed = GetElapsedNow();
            TryFireMilestones(m_LastSampleElapsed, nowElapsed);
            m_LastSampleElapsed = nowElapsed;

            if (m_CountUp)
            {
                if (m_Duration <= 0.0f) return float.PositiveInfinity;
                float rem = m_Duration - nowElapsed;
                return rem < 0.0f ? 0.0f : rem;
            }
            else
            {
                float remRaw = m_Duration - nowElapsed;
                return remRaw < 0.0f ? 0.0f : remRaw;
            }
        }
    }

    public float Normalized     // 0~1（仅当有“总长”概念时有意义）
    {
        get
        {
            float denom = m_Duration;
            if (denom <= EPS) return 0.0f;

            float nowElapsed = GetElapsedNow();
            TryFireMilestones(m_LastSampleElapsed, nowElapsed);
            m_LastSampleElapsed = nowElapsed;

            if (m_CountUp)
            {
                float rem = Mathf.Clamp(m_Duration - nowElapsed, 0.0f, m_Duration);
                return rem / denom;
            }
            else
            {
                float rem = Mathf.Clamp(m_Duration - nowElapsed, 0.0f, m_Duration);
                return rem / denom;
            }
        }
    }

    public bool IsRunning { get { return m_IsRunning; } }
    public bool IsPaused { get { return m_IsPaused; } }

    //-----------------------------------
    // 设置（正反、时长、里程碑）
    //-----------------------------------
    public void Set(Config config)
    {
        m_CountUp = config.m_CountUp;
        m_Duration = Mathf.Max(0.0f, config.m_Duration);
        m_IncludeEndMilestone = config.m_IncludeEndMilestone;

        // 收集里程碑
        m_Milestones.Clear();
        if (config.m_Milestones != null)
        {
            for (int i = 0; i < config.m_Milestones.Length; ++i)
                m_Milestones.Add(Mathf.Max(0.0f, config.m_Milestones[i]));
        }

        // 自动加入“结束”里程碑
        if (m_IncludeEndMilestone)
        {
            if (m_CountUp && m_Duration > 0.0f) m_Milestones.Add(m_Duration);
            if (!m_CountUp) m_Milestones.Add(0.0f);
        }

        // 去重 + 排序（正计时升序；反计时用“剩余秒”语义，亦升序存储即可）
        m_Milestones.Sort();
        DedupInPlace(m_Milestones);

        // 重置触发标记（不改动时间流逝）
        m_Fired = new bool[m_Milestones.Count];
    }

    //-----------------------------------
    // 开始 / 停止 / 暂停 / 重置
    //-----------------------------------
    public void Start()
    {
        if (m_IsRunning && !m_IsPaused) return;     // 已在跑
        if (m_IsPaused) { ResumeInternal(); return; }

        m_IsRunning = true;
        m_IsPaused = false;
        m_Watch.Reset();
        m_Watch.Start();

        // 读取时才会触发里程碑；这里同步一下采样基线
        m_LastSampleElapsed = GetElapsedNow();
    }

    public void Stop()
    {
        if (!m_IsRunning) return;

        // 累加到基数
        m_ElapsedBase += (float)m_Watch.Elapsed.TotalSeconds;
        m_Watch.Reset();

        m_IsRunning = false;
        m_IsPaused = false;

        // 停止后再次读取属性仍会按最终时间做一次里程碑检测（基于 m_LastSampleElapsed）
    }

    public void Pause() // 再次调用可通过 Start() 恢复
    {
        if (!m_IsRunning || m_IsPaused) return;

        m_ElapsedBase += (float)m_Watch.Elapsed.TotalSeconds;
        m_Watch.Reset();
        m_IsPaused = true;
    }

    public void Reset()
    {
        m_Watch.Reset();
        m_IsRunning = false;
        m_IsPaused = false;
        m_ElapsedBase = 0.0f;
        m_LastSampleElapsed = 0.0f;

        for (int i = 0; i < m_Fired.Length; ++i) m_Fired[i] = false;
    }

    //-----------------------------------
    // 私有：时间/里程碑
    //-----------------------------------
    private float GetElapsedNow()
    {
        float e = m_ElapsedBase;
        if (m_IsRunning && !m_IsPaused) e += (float)m_Watch.Elapsed.TotalSeconds;
        return e < 0.0f ? 0.0f : e;
    }

    private void ResumeInternal()
    {
        // 继续
        m_IsPaused = false;
        m_Watch.Reset();
        m_Watch.Start();
        m_LastSampleElapsed = GetElapsedNow();
    }

    private void TryFireMilestones(float lastElapsed, float curElapsed)
    {
        if (m_Milestones.Count == 0 || m_OnMilestone == null) return;

        if (m_CountUp)
        {
            // 正计时：last < mark <= cur 触发
            for (int i = 0; i < m_Milestones.Count; ++i)
            {
                if (m_Fired[i]) continue;
                float markElapsed = m_Milestones[i]; // 以“累计用时秒”表达
                if (lastElapsed + EPS < markElapsed && markElapsed <= curElapsed + EPS)
                {
                    m_Fired[i] = true;
                    m_OnMilestone.Invoke(markElapsed);
                }
            }
        }
        else
        {
            // 反计时：剩余从 lastRem → curRem（下降），当 lastRem > mark >= curRem 触发
            float lastRem = m_Duration - lastElapsed;
            float curRem = m_Duration - curElapsed;

            for (int i = 0; i < m_Milestones.Count; ++i)
            {
                if (m_Fired[i]) continue;
                float markRem = m_Milestones[i]; // 以“剩余秒”表达
                if (lastRem > markRem + EPS && markRem >= curRem - EPS)
                {
                    m_Fired[i] = true;
                    m_OnMilestone.Invoke(markRem);
                }
            }
        }
    }

    private static void DedupInPlace(List<float> arr)
    {
        if (arr.Count <= 1) return;
        int w = 1;
        for (int r = 1; r < arr.Count; ++r)
        {
            if (Mathf.Abs(arr[r] - arr[w - 1]) > EPS)
            {
                arr[w++] = arr[r];
            }
        }
        if (w < arr.Count) arr.RemoveRange(w, arr.Count - w);
    }

    //-----------------------------------
    // 工具：格式化
    //-----------------------------------
    public static string FormatMMSS(float seconds)
    {
        if (seconds < 0.0f) seconds = -seconds;
        int total = Mathf.RoundToInt(seconds);
        int s = total % 60;
        int m = total / 60;
        return string.Format("{0:00}:{1:00}", m, s);
    }
}
