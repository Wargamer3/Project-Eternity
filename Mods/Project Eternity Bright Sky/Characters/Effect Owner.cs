namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A Dark Cloud 2 character the effects it starts belong to (a monster or Max): the effects it starts by name, the hits their scripts
    /// create, and the sound bank their sounds play from (_MON_SE_PLAY).
    /// </summary>
    public interface IEffectOwner
    {
        MonsterEffect GetEffect(string EffectName);

        ActionHit GetHit(string HitName);

        string SoundBank { get; }
    }
}
