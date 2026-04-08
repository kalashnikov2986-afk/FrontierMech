using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(UnitCore), true)]
public class UnitCoreEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Draw the default inspector
        DrawDefaultInspector();

        // Add a button and define its functionality
        if (GUILayout.Button("Damage"))
        {
            // Button action
            //Debug.Log("Button Pressed!");
            // You can call any method from YourComponent here
            UnitCore unit = (UnitCore)target;
            DamageInfo di = new DamageInfo();
            di.m_DamageValue = 50.0f;
            di.m_DamageDealer = null;
            di.m_DamageTarget = unit.GetAttachment().m_BuildinDamageTargets[0];
            unit.GetCombatSystem().TakeDamage(di);
        }
        if (GUILayout.Button("Revive"))
        {
            // Button action
            //Debug.Log("Button Pressed!");
            // You can call any method from YourComponent here
            UnitCore unit = (UnitCore)target;
            unit.GetBasicSystem().Revive();
        }
    }
}
