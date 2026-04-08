
public class EntityIndicator : EntityBase
{
    protected override void Awake()
    {
        base.Awake();
        m_Capability = 0;
    }
    public override int GetUsageID()
    {
        return (int)GameConstants.EntityGameUsage.Indicator;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
    }

    public string GetID()
    {
        return gameObject.name;
    }
}
