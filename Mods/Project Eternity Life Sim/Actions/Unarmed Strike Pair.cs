namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class UnarmedStrikePair
    {
        public readonly Weapon Attack;
        public readonly bool Flourish;
        public readonly bool AllowsEquippedWeapon;
        public readonly string AnimationClip;
        public readonly string AnimationTimelinePath;

        public UnarmedStrikePair(Weapon Attack, bool Flourish, bool AllowsEquippedWeapon, string AnimationClip, string AnimationTimelinePath)
        {
            this.Attack = Attack;
            this.Flourish = Flourish;
            this.AllowsEquippedWeapon = AllowsEquippedWeapon;
            this.AnimationClip = AnimationClip;
            this.AnimationTimelinePath = AnimationTimelinePath;
        }
    }
}
