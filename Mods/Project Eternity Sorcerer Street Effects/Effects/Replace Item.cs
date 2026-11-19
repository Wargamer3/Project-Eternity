using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReplaceItemEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Replace Item";

        public ReplaceItemEffect()
            : base(Name, false)
        {
        }

        public ReplaceItemEffect(SorcererStreetBattleParams Params)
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
            return Params.GlobalContext.SelfCreature.Item != null;
        }

        protected override string DoExecuteEffect()
        {
            if (LocalContext.SelfCreature.Item == null || LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ItemProtection)
            {
                return "Cannot Replace Item";
            }

            Card Item = LocalContext.SelfCreature.Item;
            LocalContext.OpponentCreature.Item = Item;
            LocalContext.SelfCreature.Item = null;
            Params.GlobalContext.QueueItemInteraction(Item, LocalContext.SelfCreature, LocalContext.OpponentCreature);

            return "Replace Item";
        }

        protected override BaseEffect DoCopy()
        {
            ReplaceItemEffect NewEffect = new ReplaceItemEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
