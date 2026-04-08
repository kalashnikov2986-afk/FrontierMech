using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using FluffyUnderware.Curvy;
//----------------------------------------------------
//飞机空降仓（运输机）可被击毁
//--------------------------------------------------
public class DropPodUnitCore : DropPodBase
{
    [Header("运输机队伍")]
    [SerializeField]
    protected DataAssetTeam m_TeamData;
    [Header("运输创建信息")]
    //[SerializeField]
    //protected TeamSpawnInfo m_SpawnInfo;
    [Header("运输创建信息")]
    [SerializeField]
    public CurvySpline m_SplineIn;
    [SerializeField]
    AnimationCurve m_SplineInCurve;
    [SerializeField]
    protected FeedbackPlayer m_SplineInStartFeedback;
    [SerializeField]
    protected FeedbackPlayer m_SplineInEndFeedback;
    [SerializeField]
    public CurvySpline m_SplineOut;
    [SerializeField]
    AnimationCurve m_SplineOutCurve;
    [SerializeField]
    protected FeedbackPlayer m_SplineOutStartFeedback;
    [SerializeField]
    protected FeedbackPlayer m_SplineOutEndFeedback;
    [SerializeField]
    protected float m_StayDuration = 2.0f;

    [Header("降落后生成单位延迟")]
    public float m_MinWaitTime = 0.5f;
    public float m_MaxWaitTime = 1.0f;
    private IEnumerator HandleSplineSequence(SplineMovementSystem splineMove, CurvySpline firstSpline, CurvySpline secondSpline, float delaySeconds, System.Action endCallback)
    {
        yield return new WaitForEndOfFrame();
        m_OnCreateFeedbackPlayer?.PlayFeedback(new FeedbackParam());
        splineMove.StartSplineMovement(firstSpline, 0, splineMove.GetUnitCore().GetBasicSystem().GetMoveSpeed(), null, null, m_SplineInCurve);
        if(m_SplineInStartFeedback != null)
        {
            m_SplineInStartFeedback.transform.position = splineMove.GetUnitCore().transform.position;
            m_SplineInStartFeedback.transform.rotation = splineMove.GetUnitCore().transform.rotation;
            m_SplineInStartFeedback.PlayFeedback(new FeedbackParam());
        }

        yield return new WaitUntil(() => !splineMove.IsMoving);
        m_OnLandFeedbackPlayer?.PlayFeedback(new FeedbackParam());
        if (m_SplineInEndFeedback != null)
        {
            m_SplineInEndFeedback.transform.position = splineMove.GetUnitCore().transform.position;
            m_SplineInEndFeedback.transform.rotation = splineMove.GetUnitCore().transform.rotation;
            m_SplineInEndFeedback.PlayFeedback(new FeedbackParam());
        }

        float callbackDelay = Random.Range(m_MinWaitTime, m_MaxWaitTime);
        yield return new WaitForSeconds(callbackDelay);
        m_OnLandCallback?.Invoke();
        yield return new WaitForSeconds(delaySeconds - callbackDelay);
        
        splineMove.StartSplineMovement(secondSpline, 0, splineMove.GetUnitCore().GetBasicSystem().GetMoveSpeed(), null, null, m_SplineOutCurve);

        if (m_SplineOutStartFeedback != null)
        {
            m_SplineOutStartFeedback.transform.position = splineMove.GetUnitCore().transform.position;
            m_SplineOutStartFeedback.transform.rotation = splineMove.GetUnitCore().transform.rotation;
            m_SplineOutStartFeedback.PlayFeedback(new FeedbackParam());
        }
        yield return new WaitUntil(() => !splineMove.IsMoving);
        //m_OnDestroyFeedbackPlayer?.PlayFeedback(new FeedbackParam());
        if (m_SplineOutEndFeedback != null)
        {
            m_SplineOutEndFeedback.transform.position = splineMove.GetUnitCore().transform.position;
            m_SplineOutEndFeedback.transform.rotation = splineMove.GetUnitCore().transform.rotation;
            m_SplineOutEndFeedback.PlayFeedback(new FeedbackParam());
        }

        endCallback.Invoke();
        if (m_OnDestroyFeedbackPlayer != null)
        {
            if (m_DestroyDelayAfterLand > 0)
            {
                GameMain.Instance.StartDelayedTimeCall(m_DestroyDelayAfterLand, () =>
                {
                    m_OnDestroyFeedbackPlayer?.PlayFeedback(new FeedbackParam(), () =>
                    {
                        Destroy(gameObject, 0.1f);
                    });
                });
            }
            else
            {
                m_OnDestroyFeedbackPlayer?.PlayFeedback(new FeedbackParam(), () =>
                {
                    Destroy(gameObject, 0.1f);
                });
            }
        }
        else
        {
            Destroy(gameObject, m_DestroyDelayAfterLand);
        }
        
    }
    override public void StartDrop(Vector3 targetPosition, Vector3 dropDir, System.Action onLand, out float duration)
    {
        m_OnLandCallback = onLand;
        duration = m_StayDuration;
        LevelTeamManager.Instance.SpawnTeamInst(m_TeamData, targetPosition, dropDir, new List<Vector3> { targetPosition }, (aiTeam) => 
        {
            TeamLongTermTaskBase.CreateTeamLongTermTaskParam task = null;
            if (aiTeam != null)
            {
                task = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(
                        targetPosition, Vector3.forward, 300.0f);
                if (task != null)
                    aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(task));

                aiTeam.GetAllMembers().ForEach(member =>
                {
                    UnitPawn unitPawn = member.GetUnitCore().GetComponent<UnitPawn>();
                    SplineMovementSystem splineMove = unitPawn.GetSplineMovementSystem();

                    //unitPawn.SetDeadCallback(() => 
                    //{
                    //    Destroy(gameObject, m_DestroyDelayAfterLand);
                    //});
                    StartCoroutine(HandleSplineSequence(splineMove, m_SplineIn, m_SplineOut, m_StayDuration, () => 
                    {
                        member.GetUnitCore().GetBasicSystem().Dead(false, false);
                    }));
                });
            }
        });
        duration = 0;
    }

}