using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A magic circle that would do harm does good instead. Goes with the Circle Stepped requirement.
    /// </summary>
    public sealed class BlessCircleEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Bless Circle";

        public BlessCircleEffect()
            : this(null)
        {
        }

        public BlessCircleEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
        }

        protected override string DoExecuteEffect()
        {
            WeaponPowerContext Context = Params.GlobalContext;
            if (Context.CircleKind >= DungeonTrapCircle.TrapCircleKinds.AllMonsterStamina)
            {
                Context.CircleKind = (DungeonTrapCircle.TrapCircleKinds)Context.PowerRandom.Next((int)DungeonTrapCircle.TrapCircleKinds.AllMonsterStamina);
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new BlessCircleEffect(Params);
        }
    }
}
