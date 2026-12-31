using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The monster hit freezes, is poisoned, slows down or flies into a rage, at random. Goes with the Damage Dealt requirement.
    /// </summary>
    public sealed class RandomAilmentEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Random Ailment";

        public RandomAilmentEffect()
            : this(null)
        {
        }

        public RandomAilmentEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
        }

        protected override string DoExecuteEffect()
        {
            int Ailment = Params.GlobalContext.PowerRandom.Next(DungeonMonster.WeaponAilmentCount);
            Params.GlobalContext.Target.TakeAilment((DungeonMonster.WeaponAilments)Ailment);
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new RandomAilmentEffect(Params);
        }
    }
}
