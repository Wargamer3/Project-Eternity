using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnDefeatedCreatureToHandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Return Defeated Creature To Hand";

        public ReturnDefeatedCreatureToHandEffect()
            : base(Name, false)
        {
        }

        public ReturnDefeatedCreatureToHandEffect(SorcererStreetBattleParams Params)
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
            return Params.GlobalContext.SelfCreature.FinalHP <= 0;
        }

        protected override string DoExecuteEffect()
        {
            BattleCreatureInfo DefeatedCreature = LocalContext.SelfCreature;
            SorcererStreetBattleContext Context = Params.GlobalContext;
            if (!Context.CanReturnDefeatedCreature(DefeatedCreature))
            {
                return null;
            }

            Player Owner = DefeatedCreature.Owner;
            if (Owner.ListCardInHand.Count >= 6)
            {
                Context.RecordDefeatedCreatureReturn(DefeatedCreature, false);
                Context.QueueBattleAnimation(DefeatedCreature, "Sorcerer Street/Creature Return Activation Ability 3D");
                return null;
            }

            CreatureCard Returned = (CreatureCard)DefeatedCreature.Creature.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            Returned.Enchant = null;
            Returned.ClearAbilities();
            Owner.ListCardInHand.Add(Returned);
            Context.RecordDefeatedCreatureReturn(DefeatedCreature, true);
            Context.QueueBattleAnimation(DefeatedCreature, "Sorcerer Street/Creature Return Activation Ability 3D");
            Context.QueueBattleAnimation(DefeatedCreature, "Sorcerer Street/Creature Return Ability", DefeatedCreature.Creature);
            return "Return Defeated Creature To Hand";
        }

        protected override BaseEffect DoCopy()
        {
            return new ReturnDefeatedCreatureToHandEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
