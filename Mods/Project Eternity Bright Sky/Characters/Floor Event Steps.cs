namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A player's scripted event while it runs with the floor paused (DNG_PAUSE): the form's fall, a monster's talk, a random circle, a treasure box.
    /// </summary>
    public enum FloorEventSteps
    {
        None, FallenNotice, FallenFade, MonsterTalk, FishRace, TrainBattle, CircleRefused, CircleCoin, Treasure, FloorClearWait, FloorClearScene, FloorNotice,
        LeaveNotice, SphedaAsk, Story, VillageEdit, VillageHouse, HouseDoor, TownBox, BookNotice
    }
}
