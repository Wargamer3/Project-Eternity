using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Every monster awake stops for a while, but those no ailment can touch. Goes with the Damage Dealt requirement.
    /// </summary>
    public sealed class StopMonstersEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Stop Monsters";

        public StopMonstersEffect()
            : this(null)
        {
        }

        public StopMonstersEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
        }

        protected override string DoExecuteEffect()
        {
            foreach (DungeonMonster AwakeMonster in Params.GlobalContext.ListMonster)
            {
                AwakeMonster.TakeAilment(DungeonMonster.WeaponAilments.Freeze);
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new StopMonstersEffect(Params);
        }
    }
}
