using System;

[Serializable]
public class SaveQuickbarDTO
{
    [Serializable]
    public class SaveQuickbarBindingDTO
    {
        public string m_ItemInstanceGuid;
        public string m_PreferredStaticGuid;
    }

    public SaveQuickbarBindingDTO[] m_Bindings;
}
