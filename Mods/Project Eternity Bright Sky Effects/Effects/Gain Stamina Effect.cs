using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The one who holds the weapon gets stamina, as from a Stamina Drink. Goes with the Hurt requirement.
    /// </summary>
    public sealed class GainStaminaEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Gain Stamina";

        public GainStaminaEffect()
            : this(null)
        {
        }

        public GainStaminaEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
        }

        protected override string DoExecuteEffect()
        {
            Params.GlobalContext.User.SetAilment(DungeonPlayer.Ailments.Stamina);
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new GainStaminaEffect(Params);
        }
    }
}
