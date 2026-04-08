using FluffyUnderware.Curvy;
using System.Collections.Generic;
using UnityEngine;

public class HoverTrainAttachment : MonoBehaviour
{
    [Header("Train")]
    public CurvySpline m_Spline;
    public CurvySpline m_SplineNext;
    public Transform m_Engine;
    public List<Transform> m_Carriages;

    public List<TacticalSlot> m_TurretSlots;

    public TacticalSlot m_MechSlot;

    public FeedbackPlayer m_StartFeedback;

    public FeedbackPlayer m_StopFeedback;

    public FeedbackPlayer m_PauseFeedback;

    public FeedbackPlayer m_ResumeFeedback;


    public FeedbackPlayer m_FlamePlayFeedback;

    public List<JetFlameControl> m_FlameVFXs;   // The pre-attached Flame VFX for the movement

    public List<TrainMoveDetector> m_TrainMoveDetectors;
    public List<DecalProjectorController> m_DecalProjectorControllers;

    public float m_InitialOffsetPos = 100.0f;
    [ColorUsage(true, true)]
    public Color m_DecalPauseColor;
    public float m_DecalPauseSpeed;
    [ColorUsage(true, true)]
    public Color m_DecalResumeColor;
    public float m_DecalResumeSpeed;

    public List<EntityInteractable> m_TrainInteractables;
}
