
public class EntityInteractable : EntityBase
{
    protected override void Awake()
    {
        base.Awake();
        m_Capability = EntityCapability.Interactable | EntityCapability.Grid;

    }
    public override int GetUsageID()
    {
        return (int)GameConstants.EntityGameUsage.InteractItem;
    }
    public override string InteractionPrompt(PlayerInteractionSystem pis)
    {
        return "Press";
    }
}
