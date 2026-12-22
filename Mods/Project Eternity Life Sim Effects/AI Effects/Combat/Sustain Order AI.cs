using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the AI chooses as it Sustains a spell: the option and the creature that do the most to its hostiles. It lets a spell end rather than Sustain it when that
    /// would do more to the creatures it spares, and never chooses an option that raises a barrier. Where the zone goes is asked later (MovingZoneRules).
    /// </summary>
    public static class SustainOrderAI
    {
        // What giving a condition to a hostile is worth, next to points of damage.
        private const int ConditionValue = 6;
        // The value of what the spell does to a creature the AI spares counts this many times against it.
        private const int SparedWeight = 2;

        // Null when the AI does not Sustain the spell.
        public static SustainOrder ChooseOrderAI(OverworldEncounter Encounter, ActiveSpell SustainedSpell)
        {
            SustainOrder BestOrder = null;
            int BestValue = -1;
            foreach (SustainOrder PossibleOrder in GetPossibleOrders(Encounter.Fight, SustainedSpell))
            {
                int Value = GetAIValue(Encounter.Fight, SustainedSpell, PossibleOrder);
                if (Value > BestValue)
                {
                    BestValue = Value;
                    BestOrder = PossibleOrder;
                }
            }

            // Only a spell that would end otherwise is worth Sustaining for nothing more.
            if (BestValue == 0 && !SustainedSpell.CastSpell.IsSustained && HasChoice(SustainedSpell))
            {
                return null;
            }

            return BestOrder;
        }

        private static bool HasChoice(ActiveSpell SustainedSpell)
        {
            return SustainedSpell.SustainChoosesTarget || SustainedSpell.SustainRules.ListChoice.Count > 0;
        }

        private static List<SustainOrder> GetPossibleOrders(Skirmish Fight, ActiveSpell SustainedSpell)
        {
            List<string> ListChoice = new List<string>(SustainedSpell.SustainRules.ListChoice);
            if (ListChoice.Count == 0)
            {
                ListChoice.Add(string.Empty);
            }

            List<SustainOrder> ListOrder = new List<SustainOrder>();
            foreach (string Choice in ListChoice)
            {
                if (SustainedSpell.SustainRules.ListPlacedChoice.Contains(Choice))
                {
                    continue;
                }

                if (!SustainOrderRules.NeedsTarget(SustainedSpell, Choice))
                {
                    ListOrder.Add(CreateOrder(Choice, null));
                    continue;
                }

                foreach (PlayerCharacter SustainTarget in SustainOrderRules.GetTargets(Fight, SustainedSpell))
                {
                    if (Fight.Relations.IsHostile(SustainedSpell.SpellUser, SustainTarget))
                    {
                        ListOrder.Add(CreateOrder(Choice, SustainTarget));
                    }
                }
            }

            return ListOrder;
        }

        private static SustainOrder CreateOrder(string Choice, PlayerCharacter Target)
        {
            SustainOrder NewOrder = new SustainOrder();
            NewOrder.Choice = Choice;
            NewOrder.Target = Target;
            return NewOrder;
        }

        // The average damage and the conditions the Sustain gives the hostiles it acts on, less what it does to the others. 0 for a spell whose zone moves first.
        private static int GetAIValue(Skirmish Fight, ActiveSpell SustainedSpell, SustainOrder Order)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            CastableSpell SourceSpell = SustainedSpell.SourceCastableSpell;
            LifeSimSpellCastContext SustainContext = SourceSpell.PrepareSustain(SustainedSpell, Order.Target, Order.Choice);
            int CreatureValue = CastableSpell.GetAverageDamage(SustainContext);
            if (SustainContext.ListCondition.Count > 0)
            {
                CreatureValue += ConditionValue;
            }

            List<PlayerCharacter> ListReached = new List<PlayerCharacter>();
            bool HasArea = SustainContext.Area != Spell.Areas.None;
            if (Order.Target != null && HasArea)
            {
                ListReached = SourceSpell.GetCreaturesIn(Fight, SourceSpell.CreateDamageArea(Order.Target, SustainContext));
            }
            else if (Order.Target != null)
            {
                ListReached.Add(Order.Target);
            }
            else if (HasArea && SustainedSpell.ListZone.Count > 0 && SustainedSpell.SustainRules.ZoneMoveFeet == 0)
            {
                ListReached = SourceSpell.GetCreaturesIn(Fight, SustainedSpell.ListZone[0].GetArea(CombatFrame.FrameOf(SustainedSpell.SpellUser)));
            }

            SpellCasts.EndNestedCast();
            int Value = 0;
            foreach (PlayerCharacter ReachedCreature in ListReached)
            {
                if (Fight.Relations.IsHostile(SustainedSpell.SpellUser, ReachedCreature))
                {
                    Value += CreatureValue;
                }
                else
                {
                    Value -= CreatureValue * SparedWeight;
                }
            }

            return Value;
        }
    }
}
