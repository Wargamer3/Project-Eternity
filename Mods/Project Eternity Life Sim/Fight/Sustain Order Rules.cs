using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the user of a spell must choose to Sustain it, and what it can choose.
    public static class SustainOrderRules
    {
        // True when Sustaining the spell with the option acts on a creature its user chooses.
        public static bool NeedsTarget(ActiveSpell SustainedSpell, string Choice)
        {
            return SustainedSpell.SustainChoosesTarget || SustainedSpell.SustainRules.ListTargetedChoice.Contains(Choice);
        }

        // The creatures the spell can act on, for a Sustain that chooses one: those in its zone, or those it can target from where its user stands.
        public static List<PlayerCharacter> GetTargets(Skirmish Fight, ActiveSpell SustainedSpell)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            SustainedSpell.SourceCastableSpell.PrepareSustain(SustainedSpell, null, SustainedSpell.LastChoice);
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == SustainedSpell.SpellUser || Combatant.CurrentHP <= 0)
                {
                    continue;
                }

                bool IsInReach;
                if (SustainedSpell.SustainRules.TargetsInZone)
                {
                    IsInReach = SustainedSpell.ListZone[0].Contains(Fight, Combatant) && SustainedSpell.SourceCastableSpell.CanAffect(Fight, Combatant);
                }
                else
                {
                    IsInReach = SustainedSpell.SourceCastableSpell.CanTarget(Fight, Combatant, 1);
                }

                if (IsInReach)
                {
                    ListTarget.Add(Combatant);
                }
            }

            SpellCasts.EndNestedCast();
            return ListTarget;
        }

        // The form of the barrier the option raises, as a wall of thorns that lasts for a round.
        public static SpellBarrierForm GetBarrierForm(ActiveSpell SustainedSpell, string Choice)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            SpellBarrierForm Form = SustainedSpell.SourceCastableSpell.PrepareSustain(SustainedSpell, null, Choice).Barrier.Copy();
            SpellCasts.EndNestedCast();
            return Form;
        }

        // How far from its user the barrier a Sustain raises can stand: the range of the spell, or as far as its zone goes when the barrier must stand in it.
        public static int GetPlacementRangeFeet(ActiveSpell SustainedSpell)
        {
            if (!SustainedSpell.SustainRules.TargetsInZone)
            {
                return SustainedSpell.RangeFeet;
            }

            float CenterDistance = Vector3.Distance(MovingZoneRules.GetCenter(SustainedSpell), SustainedSpell.SpellUser.Position);
            return Convert.ToInt32(CenterDistance / PracticeMath.ToUnits(1f)) + SustainedSpell.ListZone[0].RadiusFeet;
        }

        private static bool StandsInZone(ActiveSpell SustainedSpell, BarrierPlacement Placement)
        {
            SpellDamageArea ZoneArea = SustainedSpell.ListZone[0].GetArea(Placement.Frame);
            foreach (Vector3 Point in Placement.ListPoint)
            {
                if (!ZoneArea.Contains(Point))
                {
                    return false;
                }
            }

            return true;
        }

        // Why the spell can't be Sustained so, for its user. Empty when it can.
        public static string GetOrderError(Skirmish Fight, ActiveSpell SustainedSpell, SustainOrder Order)
        {
            SpellSustainRules Rules = SustainedSpell.SustainRules;
            if (Rules.ListChoice.Count > 0 && !SustainedSpell.GetSustainChoices().Contains(Order.Choice))
            {
                return "choose what the spell does.";
            }

            if (NeedsTarget(SustainedSpell, Order.Choice) && !GetTargets(Fight, SustainedSpell).Contains(Order.Target))
            {
                return "choose a creature it can reach.";
            }

            if (Rules.ListPlacedChoice.Contains(Order.Choice))
            {
                string PlacementError = BarrierPlacementRules.GetPlacementError(Fight, SustainedSpell.SpellUser, GetBarrierForm(SustainedSpell, Order.Choice), Order.Placement,
                    GetPlacementRangeFeet(SustainedSpell));
                if (PlacementError.Length > 0)
                {
                    return PlacementError;
                }

                if (Rules.TargetsInZone && !StandsInZone(SustainedSpell, Order.Placement))
                {
                    return "it must stand in the spell's area.";
                }
            }

            if (Order.ListBlockMove.Count > Rules.MovedBlockCount)
            {
                return "it moves up to " + Rules.MovedBlockCount + " blocks.";
            }

            List<BlockMove> ListEarlierMove = new List<BlockMove>();
            foreach (BlockMove OrderedMove in Order.ListBlockMove)
            {
                string MoveError = BlockBarrierRules.GetMoveError(Fight, SustainedSpell, SustainedSpell.ListBarrier[0], OrderedMove, ListEarlierMove);
                if (MoveError.Length > 0)
                {
                    return MoveError;
                }

                ListEarlierMove.Add(OrderedMove);
            }

            return string.Empty;
        }
    }
}
