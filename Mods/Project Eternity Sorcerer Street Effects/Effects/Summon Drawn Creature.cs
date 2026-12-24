using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Draws a card, a creature goes straight to a random vacant land.
    /// </summary>
    public sealed class SummonDrawnCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Summon Drawn Creature";

        public SummonDrawnCreatureEffect()
            : this(null)
        {
        }

        public SummonDrawnCreatureEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            List<Card> ListBookCard = SpellContext.SpellUser.ListRemainingCardInDeck;
            int CreatureCount = 0;
            foreach (Card BookCard in ListBookCard)
            {
                if (BookCard.CardType == CreatureCard.CreatureCardType)
                {
                    CreatureCount++;
                }
            }

            long LandValue = 0;
            List<TerrainSorcererStreet> ListVacantTerritory = SummonCreatureEffect.GetVacantTerritories(Params.Map);
            foreach (TerrainSorcererStreet VacantTerritory in ListVacantTerritory)
            {
                LandValue += VacantTerritory.CalculateValue(1);
            }

            LandValue = LandValue * CreatureCount / Math.Max(1, ListVacantTerritory.Count * ListBookCard.Count);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetExpectedDrawValue(ListBookCard) + LandValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            Card DrawnCard = SpellUser.DrawCard(Params);
            CreatureCard DrawnCreature = SpellUser.GetCreatureInHand(SpellUser.ListCardInHand.IndexOf(DrawnCard));
            List<TerrainSorcererStreet> ListVacantTerritory = SummonCreatureEffect.GetVacantTerritories(Params.Map);
            if (DrawnCreature == null || ListVacantTerritory.Count == 0)
            {
                return "Draw " + DrawnCard.Name;
            }

            SpellUser.ListCardInHand.Remove(DrawnCard);
            Params.Map.PlaceSpellCreature(ListVacantTerritory[RandomHelper.Next(ListVacantTerritory.Count)], SpellUser, DrawnCreature, true);
            return "Summon " + DrawnCreature.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new SummonDrawnCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
