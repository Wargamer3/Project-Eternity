using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CancelOpponentAttackFirstEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Cancel Opponent Attack First";

        public CancelOpponentAttackFirstEffect()
            : this(null)
        {
        }

        public CancelOpponentAttackFirstEffect(SorcererStreetBattleParams Params)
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
            LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).AttackFirst = false;
            return "Opponent Cannot Attack First";
        }

        protected override BaseEffect DoCopy()
        {
            return new CancelOpponentAttackFirstEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
