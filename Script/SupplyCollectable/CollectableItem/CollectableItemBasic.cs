
//-----------------------------------
// 玩家靠近后收集
//-----------------------------------
public class CollectableItemBasic : CollectableItemBase
{
    protected override bool TryTrigger(UnitCore unit)
    {
        return true;
    }
    protected override void OnTrigger(UnitCore uc)
    {
        Collect(uc);
        Recycle();
    }
}
