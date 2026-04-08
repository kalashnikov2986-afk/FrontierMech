using System.Collections.Generic;

public static class RandomUtility
{
    // Gets a random element from a list
    public static T GetRandomElement<T>(List<T> list)
    {
        if (list == null || list.Count == 0)
        {
            UnityEngine.Debug.LogError("Cannot select a random element from an empty or null list.");
            return default; // Return default value for type T.
        }

        int index = UnityEngine.Random.Range(0, list.Count);
        return list[index];
    }

    // Gets a random element from an array
    public static T GetRandomElement<T>(T[] array)
    {
        if (array == null || array.Length == 0)
        {
            UnityEngine.Debug.LogError("Cannot select a random element from an empty or null array.");
            return default; // Return default value for type T.
        }

        int index = UnityEngine.Random.Range(0, array.Length);
        return array[index];
    }

    // Shuffle the list in place using Fisher-Yates shuffle
    public static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }
}
