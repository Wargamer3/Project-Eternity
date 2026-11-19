using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class StealItemEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Steal Item";

        public StealItemEffect()
            : base(Name, false)
        {
        }

        public StealItemEffect(SorcererStreetBattleParams Params)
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
            return Params.GlobalContext.OpponentCreature.Item != null;
        }

        protected override string DoExecuteEffect()
        {
            if (LocalContext.OpponentCreature.Item == null || LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ItemProtection)
            {
                return "Cannot Steal Item";
            }

            Card Item = LocalContext.OpponentCreature.Item;
            LocalContext.SelfCreature.Item = Item;
            LocalContext.OpponentCreature.Item = null;
            Params.GlobalContext.QueueItemInteraction(Item, LocalContext.OpponentCreature, LocalContext.SelfCreature);

            return "Steal Item";
        }

        protected override BaseEffect DoCopy()
        {
            StealItemEffect NewEffect = new StealItemEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
