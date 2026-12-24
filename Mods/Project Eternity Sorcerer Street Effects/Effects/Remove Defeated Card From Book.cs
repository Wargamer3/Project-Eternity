using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RemoveDefeatedCardFromBookEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Remove Defeated Card From Book";

        public RemoveDefeatedCardFromBookEffect()
            : this(null)
        {
        }

        public RemoveDefeatedCardFromBookEffect(SorcererStreetBattleParams Params)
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
            CreatureCard DefeatedCreature = LocalContext.OpponentCreature.Creature;
            Player BookOwner = LocalContext.OpponentCreature.Owner;
            foreach (Card BookCard in BookOwner.ListCardInDeck)
            {
                if (BookCard.CardType == DefeatedCreature.CardType && BookCard.Path == DefeatedCreature.Path)
                {
                    BookOwner.ListCardInDeck.Remove(BookCard);
                    return "Deletion";
                }
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new RemoveDefeatedCardFromBookEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
