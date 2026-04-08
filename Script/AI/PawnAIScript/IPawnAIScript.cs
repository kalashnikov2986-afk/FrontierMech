using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IPawnAIScript
{
    SkillRuntime DetermineSkillToUse(PawnAISystem aI, int skillTypeMask, out UnitCore skillTarget, out DamageTarget dt);
    public void InitScript(PawnAISystem pawnAI);
    public void OnSkillEnd(SkillRuntime skill, UnitCore target);
    public void OnSkillStart(SkillRuntime skill, UnitCore target);
    public void UpdateAIScript(PawnAISystem pawnAISystem);
    public void UpdateScript(PawnAISystem pawnAISystem);
}
