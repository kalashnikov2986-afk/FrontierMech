using UnityEngine;

//---------------------------------------
//  ∂Øª≠√˚≥∆”ÎID”≥…‰
//---------------------------------------
public static class AnimatorNameID
{
    public enum ParamName
    {
        SpeedX,
        SpeedY,
        SkillAttack,
        SkillDash,
        SkillEvade,
        SkillBuff,
        HitValue,
        Dead,
        Skill,
        Hit,
        StopSkill,
        TurnValue,
        Turn,
        Move,
        LeftIndex,
        RightIndex,
        LeftGrab,
        RightGrab,
        Fly,
        Walk,
        Index,
        Grab,
        Fire,
        ReloadIn,
        ReloadOut,
        Idle,
        Reload,
        HPRate,
        Open,
        Appear,
        ManualDashStart,
        Downed,
        Revive,
        BaseSpeed,
        Close,
        BreakIn,
        BreakOut,
        JumpStay,
        JumpLand,
        ShieldUp,
        ShieldDown,
        Sprint,
        Tilt,
        Aim,
        MAX,
        
    }

    public enum StateName
    {
        MoveState,
        Move,
        Turn,
        Base,
        GetHit1,
        GetHit2,
        Death,
        MAX
    }

    static public int[] ParamNameIDs = new int[(int)ParamName.MAX];
    static public int[] StateNamesIDs = new int[(int)StateName.MAX];

    public static void Init()
    {
        for (int i = 0; i < (int)ParamName.MAX; ++i)
            ParamNameIDs[i] = Animator.StringToHash(((ParamName)i).ToString());
        for (int i = 0; i < (int)StateName.MAX; ++i)
            StateNamesIDs[i] = Animator.StringToHash(((StateName)i).ToString());
    }
}