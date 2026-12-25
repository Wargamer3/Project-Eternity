using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SwapBattleHPAndSTEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Swap Battle HP and ST";

        public SwapBattleHPAndSTEffect()
            : this(null)
        {
        }

        public SwapBattleHPAndSTEffect(SorcererStreetBattleParams Params)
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
            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            int OriginalHP = SelfCreature.Creature.CurrentHP + SelfCreature.BonusHP;
            int OriginalST = SelfCreature.FinalST;
            SelfCreature.BonusHP = OriginalST - SelfCreature.Creature.CurrentHP;
            SelfCreature.BonusST = OriginalHP - SelfCreature.Creature.CurrentST;
            if (SelfCreature.FinalHP <= 0)
            {
                SelfCreature.InstantKill();
                Params.RemoveDeadBattleCreaturesFromBoard();
            }

            return "Ability Value Exchange";
        }

        protected override BaseEffect DoCopy()
        {
            return new SwapBattleHPAndSTEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
