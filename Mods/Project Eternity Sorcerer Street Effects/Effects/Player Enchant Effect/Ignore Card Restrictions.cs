using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creatures of the player can use every type of item and be summoned on every element of land.
    /// </summary>
    public sealed class IgnoreCardRestrictionsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Ignore Card Restrictions";

        public IgnoreCardRestrictionsEffect()
            : this(null)
        {
        }

        public IgnoreCardRestrictionsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player.PlayerAbilities Abilities = Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.IgnoresItemRestrictions = true;
            Abilities.IgnoresLandRestrictions = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new IgnoreCardRestrictionsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
