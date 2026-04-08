using System;
using System.Collections.Generic;

[Serializable]
public class SerializableIntDictionary
{
    public List<string> Keys = new List<string>();
    public List<int> Values = new List<int>();

    public Dictionary<string, int> ToDictionary()
    {
        var dict = new Dictionary<string, int>();
        for (int i = 0; i < Keys.Count; i++)
        {
            dict[Keys[i]] = Values[i];
        }
        return dict;
    }

    public void FromDictionary(Dictionary<string, int> dict)
    {
        Keys.Clear();
        Values.Clear();
        foreach (var pair in dict)
        {
            Keys.Add(pair.Key);
            Values.Add(pair.Value);
        }
    }
}
