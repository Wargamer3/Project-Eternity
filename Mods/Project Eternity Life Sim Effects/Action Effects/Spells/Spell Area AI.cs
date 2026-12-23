using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where the AI places the areas of a spell that has several: the first on the creature it aims at, each other one on the hostiles still outside them, without
    /// overlapping, and never on a creature that isn't hostile.
    /// </summary>
    public static class SpellAreaAI
    {
        // The directions an area is shifted in to spare a creature beside the hostile it is placed on, and how far.
        private const int ShiftCount = 8;
        private const float ShiftFeet = 5f;

        /// <summary>The spell aimed at the points the AI chooses, or as it is when no point hurts only hostiles.</summary>
        public static CastableSpell CreatePlacedAI(PlayerCharacter SpellUser, CastableSpell SpellToCast, int ActionsSpent, PlayerCharacter AimTarget)
        {
            Skirmish Fight = SpellUser.Combat.CombatEncounter.Fight;
            List<PlayerCharacter> ListHostile = GetHostilesAI(Fight, SpellUser, AimTarget);
            List<Vector3> ListPoint = new List<Vector3>();
            while (ListHostile.Count > 0 && ListPoint.Count < SpellToCast.GetAreaCount(ActionsSpent, ListPoint))
            {
                PlayerCharacter NextHostile = ListHostile[0];
                ListHostile.RemoveAt(0);
                foreach (Vector3 Option in GetPointsAI(CombatFrame.PositionSeenBy(SpellUser, NextHostile)))
                {
                    List<Vector3> ListOptionPoint = new List<Vector3>(ListPoint);
                    ListOptionPoint.Add(Option);
                    CastableSpell AimedSpell = SpellToCast.CreateAimedAt(ListOptionPoint);
                    if (AimedSpell.GetAimError(ActionsSpent).Length > 0)
                    {
                        continue;
                    }

                    SpellDamageArea AimedArea = AimedSpell.GetAimedArea(ActionsSpent);
                    if (AimedArea.Contains(NextHostile) && SparesOthersAI(Fight, SpellUser, AimedArea))
                    {
                        ListPoint = ListOptionPoint;
                        RemoveReachedAI(ListHostile, AimedArea);
                        break;
                    }
                }
            }

            if (ListPoint.Count == 0)
            {
                return SpellToCast;
            }

            return SpellToCast.CreateAimedAt(ListPoint);
        }

        // The living hostiles the spell user can target, the one it aims at first, then the nearest to it.
        private static List<PlayerCharacter> GetHostilesAI(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter AimTarget)
        {
            List<PlayerCharacter> ListHostile = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0 || !Fight.Relations.IsHostile(SpellUser, Combatant) || !EncounterAwareness.CanTarget(Fight, SpellUser, Combatant))
                {
                    continue;
                }

                int Rank = ListHostile.Count;
                float Distance = GetDistanceAI(SpellUser, AimTarget, Combatant);
                while (Rank > 0 && Distance < GetDistanceAI(SpellUser, AimTarget, ListHostile[Rank - 1]))
                {
                    Rank--;
                }

                ListHostile.Insert(Rank, Combatant);
            }

            return ListHostile;
        }

        private static float GetDistanceAI(PlayerCharacter SpellUser, PlayerCharacter AimTarget, PlayerCharacter Hostile)
        {
            if (AimTarget == null)
            {
                return CombatFrame.Distance(SpellUser, Hostile);
            }

            return CombatFrame.Distance(AimTarget, Hostile);
        }

        // The point of the hostile, then those around it.
        private static List<Vector3> GetPointsAI(Vector3 Center)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            ListPoint.Add(Center);
            for (int S = 0; S < ShiftCount; S++)
            {
                float Angle = S * MathHelper.TwoPi / ShiftCount;
                ListPoint.Add(Center + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * PracticeMath.ToUnits(ShiftFeet));
            }

            return ListPoint;
        }

        private static bool SparesOthersAI(Skirmish Fight, PlayerCharacter SpellUser, SpellDamageArea AimedArea)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && !Fight.Relations.IsHostile(SpellUser, Combatant) && AimedArea.Contains(Combatant))
                {
                    return false;
                }
            }

            return true;
        }

        private static void RemoveReachedAI(List<PlayerCharacter> ListHostile, SpellDamageArea AimedArea)
        {
            for (int H = ListHostile.Count - 1; H >= 0; H--)
            {
                if (AimedArea.Contains(ListHostile[H]))
                {
                    ListHostile.RemoveAt(H);
                }
            }
        }
    }
}
