using UnityEngine;
using UnityEditor;

public static class ClearPlayerPrefsUtility
{
    [MenuItem("Tools/Clear All PlayerPrefs")]
    public static void ClearAllPlayerPrefs()
    {
        if (EditorUtility.DisplayDialog("Clear PlayerPrefs",
            "Are you sure you want to delete all PlayerPrefs for this project?", "Yes", "No"))
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save(); // Ensure it's flushed

            Debug.Log("All PlayerPrefs have been cleared.");
        }
    }
}
