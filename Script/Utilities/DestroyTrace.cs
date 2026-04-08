using UnityEngine;
using System.Diagnostics;

public class DestroyTrace : MonoBehaviour
{
    private void OnDestroy()
    {
        UnityEngine.Debug.LogError(
            $"[DestroyTrace] {name} ±»Ïú»Ù\n" +
            $"{new StackTrace(true)}"
        );
    }
}
