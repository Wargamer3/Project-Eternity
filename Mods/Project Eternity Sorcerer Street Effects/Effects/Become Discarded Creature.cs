using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature becomes the one discarded to pay for it, before it goes to the board or to battle.
    /// </summary>
    public sealed class BecomeDiscardedCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Become Discarded Creature";

        public BecomeDiscardedCreatureEffect()
            : this(null)
        {
        }

        public BecomeDiscardedCreatureEffect(SorcererStreetBattleParams Params)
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
            Player Summoner = LocalContext.SelfCreature.Owner;
            Card DiscardedCard = LocalContext.SpellContext.ListDiscardedCard[0];
            CreatureCard DiscardedCreature = Summoner.GetCreatureInHand(Summoner.ListCardInHand.IndexOf(DiscardedCard)).CopyForHand(Params);
            LocalContext.SelfCreature.Creature = DiscardedCreature;
            return "Transformed into " + DiscardedCreature.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new BecomeDiscardedCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
