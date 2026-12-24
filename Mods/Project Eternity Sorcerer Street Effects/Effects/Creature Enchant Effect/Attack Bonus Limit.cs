using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The abilities that follow the opponent's successful attacks do not activate.
    /// </summary>
    public sealed class AttackBonusLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Attack Bonus Limit";

        public AttackBonusLimitEffect()
            : this(null)
        {
        }

        public AttackBonusLimitEffect(SorcererStreetBattleParams Params)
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
            LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).AttackBonusLimit = true;
            return "Attack Bonus disabled";
        }

        protected override BaseEffect DoCopy()
        {
            return new AttackBonusLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
