using System;

//-----------------------------------
// GlobalGameRaidManager
//-----------------------------------
public class GlobalGameRaidManager
{
    public void PostInitialize()
    {

    }

    public bool CanStartRaid()
    {

        return true;
    }

    public bool StartRaid(string mapId)
    {
       
        return true;
    }

    public void EndRaidExtract(TransferBundle extractedLootAsRewardBundle)
    {
     
    }

    public void EndRaidFail()
    {
    
    }

    public void PostLoadProfile()
    {
        //throw new NotImplementedException();
    }
}
