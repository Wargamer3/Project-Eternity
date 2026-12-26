using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where the AI places the areas of a spell that has several: the first on the creature it aims at, each other one on the hostiles still outside them, without
    /// overlapping, and never on a creature that isn't hostile. In an action fight, a spell with one area takes in its target and as many hostiles as it can, and spares its
    /// user and its allies when it can: a ball of fire thrown at a foe that is close goes off behind it.
    /// </summary>
    public static class SpellAreaAI
    {
        // The directions an area is shifted in to spare a creature beside the hostile it is placed on, and how far.
        private const int ShiftCount = 8;
        private const float ShiftFeet = 5f;
        // How far inside the area its target has to be, so that a step doesn't take it out.
        private const float MarginFeet = 3f;
        // The directions a cone or a line turns to, on each side of its target.
        private const int TurnCount = 3;
        private const float TurnDegrees = 12f;
        // What a creature in the area counts for, a hostile being worth 2.
        private const int HostileWorth = 2;
        private const int AllyWorth = -3;
        private const int UserWorth = -5;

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

        /// <summary>The spell with its one area aimed where it does the most good, its target in it.</summary>
        public static CastableSpell CreateSparingAI(PlayerCharacter SpellUser, CastableSpell SpellToCast, LifeSimSpellCastContext SpellCastContext, int ActionsSpent,
            PlayerCharacter AimTarget)
        {
            Skirmish Fight = SpellUser.Combat.CombatEncounter.Fight;
            Vector3 TargetPosition = CombatFrame.PositionSeenBy(SpellUser, AimTarget);
            List<CastableSpell> ListAimedSpell = new List<CastableSpell>();
            List<int> ListWorth = new List<int>();
            foreach (Vector3 Option in GetSparingPointsAI(SpellUser, SpellCastContext, TargetPosition))
            {
                CastableSpell AimedSpell = SpellToCast.CreateAimedAt(Option);
                SpellDamageArea AimedArea = AimedSpell.CreateDamageArea(null, SpellCastContext);
                if (!AimedArea.Contains(AimTarget))
                {
                    continue;
                }

                // The best first, and the closest to the target among those that are as good.
                int Worth = GetWorthAI(Fight, SpellUser, SpellCastContext, AimedArea);
                int Rank = ListWorth.Count;
                while (Rank > 0 && Worth > ListWorth[Rank - 1])
                {
                    Rank--;
                }

                ListAimedSpell.Insert(Rank, AimedSpell);
                ListWorth.Insert(Rank, Worth);
            }

            foreach (CastableSpell AimedSpell in ListAimedSpell)
            {
                if (AimedSpell.GetAimError(ActionsSpent).Length == 0)
                {
                    return AimedSpell;
                }
            }

            return SpellToCast;
        }

        // Where the area can go with the target in it: on the target, then farther and farther from it, or for a cone and a line, toward one side of it.
        private static List<Vector3> GetSparingPointsAI(PlayerCharacter SpellUser, LifeSimSpellCastContext SpellCastContext, Vector3 TargetPosition)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            ListPoint.Add(TargetPosition);
            Vector3 Way = TargetPosition - SpellUser.Position;
            float WayAngle = MathF.Atan2(Way.Y, Way.X);
            if (SpellCastContext.Area == Spell.Areas.Cone || SpellCastContext.Area == Spell.Areas.Line)
            {
                float WayLength = new Vector2(Way.X, Way.Y).Length();
                for (int T = 1; T <= TurnCount; T++)
                {
                    ListPoint.Add(SpellUser.Position + GetOffset(WayAngle + MathHelper.ToRadians(TurnDegrees) * T, WayLength));
                    ListPoint.Add(SpellUser.Position + GetOffset(WayAngle - MathHelper.ToRadians(TurnDegrees) * T, WayLength));
                }

                return ListPoint;
            }

            float ReachFeet = SpellCastContext.AreaFeet - MarginFeet;
            if (SpellCastContext.Area == Spell.Areas.Cube || SpellCastContext.Area == Spell.Areas.Square)
            {
                ReachFeet = SpellCastContext.AreaFeet / 2f - MarginFeet;
            }

            for (float ShiftedFeet = ShiftFeet; ShiftedFeet < ReachFeet + ShiftFeet; ShiftedFeet += ShiftFeet)
            {
                for (int S = 0; S < ShiftCount; S++)
                {
                    ListPoint.Add(TargetPosition + GetOffset(WayAngle + S * MathHelper.TwoPi / ShiftCount, PracticeMath.ToUnits(MathF.Min(ShiftedFeet, ReachFeet))));
                }
            }

            return ListPoint;
        }

        private static Vector3 GetOffset(float Angle, float Length)
        {
            return new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * Length;
        }

        // A cone or a line starts at its user, which is never in it.
        private static int GetWorthAI(Skirmish Fight, PlayerCharacter SpellUser, LifeSimSpellCastContext SpellCastContext, SpellDamageArea AimedArea)
        {
            int Worth = 0;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0 || !AimedArea.Contains(Combatant))
                {
                    continue;
                }

                if (Fight.Relations.IsHostile(SpellUser, Combatant))
                {
                    Worth += HostileWorth;
                }
                else if (Combatant != SpellUser)
                {
                    Worth += AllyWorth;
                }
                else if (SpellCastContext.Area != Spell.Areas.Cone && SpellCastContext.Area != Spell.Areas.Line)
                {
                    Worth += UserWorth;
                }
            }

            return Worth;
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
