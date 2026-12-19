namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A weapon hit of this frame: the ship whose weapon hit, the ship it hit and the weapon's family, as the original's impact trigger events
    /// give it: a magnet, cluster or big magnet hits as a magnet, a big rocket as rockets, a big blast or the blast's cannon ball as an air blast.
    /// </summary>
    public class ShipHit
    {
        public readonly RaceProgress AttackerProgress;
        public readonly RaceProgress HitProgress;
        public readonly RacingWeapon.WeaponTypes WeaponType;

        public ShipHit(RaceProgress AttackerProgress, RaceProgress HitProgress, RacingWeapon.WeaponTypes WeaponType)
        {
            this.AttackerProgress = AttackerProgress;
            this.HitProgress = HitProgress;
            this.WeaponType = WeaponType;
        }
    }
}
