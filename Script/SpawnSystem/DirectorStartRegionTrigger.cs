using UnityEngine;

//-----------------------------------
// DirectorStartRegionTrigger
//-----------------------------------
public class DirectorStartRegionTrigger : MonoBehaviour
{
    private bool m_HasTriggered = false;
    private void Reset()
    {
        Collider collider = GetComponent<Collider>();
        if (collider != null)
        {
            collider.isTrigger = true;
        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (m_HasTriggered) { return; }
        if (other.gameObject.layer != GameConstants.UnitALayerIndex) { return; }

        UnitCore uc = other.GetComponent<UnitCore>();
        if (uc == null) { return; }
        if (uc == LevelUnitManager.Instance.GetWanderMech() == uc)
        {
            StartDirectorAndFinish();
        }
        if (uc == LevelUnitManager.Instance.GetHoverTrain() == uc)
        {
            StartDirectorAndFinish();
        }
    }
    private void StartDirectorAndFinish()
    {
        Debug.Log("DirectorStartRegionTrigger: StartDirectorAndFinish");
        if (SpawnDirector.Instance)
        {
            SpawnDirector.Instance.StartDirector();
            m_HasTriggered = true;

            GameObject.Destroy(gameObject);
        }
    }
}