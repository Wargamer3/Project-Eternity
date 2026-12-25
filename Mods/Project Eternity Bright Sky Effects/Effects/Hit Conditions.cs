namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The conditions a hit can leave on a monster (ActionHit.Status).
    /// </summary>
    public enum HitConditions
    {
        Poison = ActionHit.StatusPoison,
        Stop = ActionHit.StatusStop,
        Stone = ActionHit.StatusStone,
        Goo = ActionHit.StatusSlow
    }
}
