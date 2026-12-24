using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Neither player can use an item in a battle on the creature's land.
    public sealed class BattleItemLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Battle Item Limit";

        public BattleItemLimitEffect()
            : base(Name, false)
        {
        }

        public BattleItemLimitEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).BattleItemLimit = true;
            return "Battle Item Limit";
        }

        protected override BaseEffect DoCopy()
        {
            return new BattleItemLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
