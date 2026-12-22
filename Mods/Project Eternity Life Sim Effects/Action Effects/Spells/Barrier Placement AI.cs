using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where the AI places the barrier of a spell, and what it expects of it. A barrier whose zone hurts the creatures on it, as a wall of fire, goes across the
    /// hostile it aims at and the other hostiles it can reach, and never on a creature that isn't hostile. A barrier that stops creatures or effects goes across
    /// the way of the nearest hostile that would reach the spell user this round, as a wall of stone between them.
    /// </summary>
    public static class BarrierPlacementAI
    {
        // Where across the way to the hostile a blocking barrier stands, as fractions of the distance from the spell user.
        private static readonly float[] ArrayBlockingFraction = new float[] { .5f, .35f, .65f };
        // The lengths tried for a blocking barrier, as fractions of its longest.
        private static readonly float[] ArrayLengthFraction = new float[] { 1f, .66f, .4f };

        /// <summary>
        /// The spell with the placement the AI chooses for its barrier, the spell as it is when it raises none, and without a placement when none helps or the
        /// spell user already keeps a barrier of that spell standing.
        /// </summary>
        public static CastableSpell CreatePlacedAI(PlayerCharacter SpellUser, CastableSpell SpellToCast, PlayerCharacter AimTarget)
        {
            if (!SpellToCast.NeedsPlacement())
            {
                return SpellToCast;
            }

            foreach (ActiveSpell OwnSpell in SpellUser.ActiveSpells.GetCastSpells())
            {
                if (OwnSpell.CastSpell.RelativePath == SpellToCast.CastSpell.RelativePath && OwnSpell.ListBarrier.Count > 0)
                {
                    return SpellToCast;
                }
            }

            BarrierPlacement AIPlacement = ChoosePlacementAI(SpellUser.Combat.CombatEncounter, SpellUser, SpellToCast, AimTarget);
            if (AIPlacement == null)
            {
                return SpellToCast;
            }

            return SpellToCast.CreateWithPlacement(AIPlacement);
        }

        /// <summary>
        /// The placement the AI chooses for the barrier of the spell. Null when no placement where the barrier can stand helps.
        /// </summary>
        public static BarrierPlacement ChoosePlacementAI(OverworldEncounter Encounter, PlayerCharacter SpellUser, CastableSpell SpellToCast, PlayerCharacter AimTarget)
        {
            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), 0, null);
            SpellBarrierForm Form = SpellCastContext.Barrier.Copy();
            int RangeFeet = SpellCastContext.RangeFeet;
            bool HurtsCreaturesOnIt = HasStandingZone(SpellCastContext.LastingSpell);
            List<BarrierPlacement> ListOption = new List<BarrierPlacement>();
            if (HurtsCreaturesOnIt && !Form.NeedsOpenSpace && AimTarget != null && Encounter.Fight.Relations.IsHostile(SpellUser, AimTarget))
            {
                AddLinesThroughAI(ListOption, Encounter.Fight, SpellUser, AimTarget, Form);
            }

            if (Form.BlocksMovement || Form.BlocksEffect)
            {
                PlayerCharacter Threat = GetNearestThreatAI(Encounter, SpellUser);
                if (Threat != null)
                {
                    AddBlockingLinesAI(ListOption, SpellUser, Threat, Form);
                }
            }

            ActiveSpell PreparedSpell = SpellCastContext.LastingSpell;
            BarrierPlacement BestPlacement = null;
            int BestValue = 0;
            foreach (BarrierPlacement Option in ListOption)
            {
                if (BarrierPlacementRules.GetPlacementError(Encounter.Fight, SpellUser, Form, Option, RangeFeet).Length > 0)
                {
                    continue;
                }

                int Value = GetAIDamageAvoided(Encounter, SpellUser, Form, Option);
                if (HurtsCreaturesOnIt)
                {
                    PlaceOnPreparedSpellAI(PreparedSpell, Form, Option);
                    List<PlayerCharacter> ListOnBarrier = GetCreaturesOnBarrierAI(Encounter.Fight, Form, Option);
                    foreach (PlayerCharacter CreatureOnBarrier in ListOnBarrier)
                    {
                        if (!Encounter.Fight.Relations.IsHostile(SpellUser, CreatureOnBarrier))
                        {
                            Value = -1;
                            break;
                        }

                        Value += GetAIZoneDamage(SpellToCast, PreparedSpell, CreatureOnBarrier);
                    }
                }

                if (Value > BestValue)
                {
                    BestValue = Value;
                    BestPlacement = Option;
                }
            }

            return BestPlacement;
        }

        // The prepared spell holds the barrier placed so, as the cast would raise it, for its moments to read it, as one asking that a creature stands on it.
        public static void PlaceOnPreparedSpellAI(ActiveSpell PreparedSpell, SpellBarrierForm Form, BarrierPlacement Placement)
        {
            PreparedSpell.ListBarrier.Clear();
            PreparedSpell.ListBarrier.Add(new SpellBarrier(PreparedSpell, Form, Placement, 0));
        }

        // The average damage the zone of the barrier deals the creature standing on it: as it enters it or as its turn starts in it, whichever is more.
        public static int GetAIZoneDamage(CastableSpell SpellToCast, ActiveSpell PreparedSpell, PlayerCharacter CreatureOnBarrier)
        {
            int EnterDamage = CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreparedSpell, CreatureOnBarrier, LifeSimRequirement.SpellZoneEnterRequirementName));
            int TurnStartDamage = CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreparedSpell, CreatureOnBarrier, LifeSimRequirement.SpellZoneTurnStartRequirementName));
            return System.Math.Max(EnterDamage, TurnStartDamage);
        }

        // True when the spell leaves a zone along the standing sections of its barrier, as the flames of a wall of fire.
        public static bool HasStandingZone(ActiveSpell PreparedSpell)
        {
            foreach (SpellZone PreparedZone in PreparedSpell.ListZone)
            {
                if (PreparedZone.AlongBarrier == SpellZone.BarrierParts.Standing)
                {
                    return true;
                }
            }

            return false;
        }

        // Lines across the aimed hostile: square to the way from the spell user, and through each other hostile, at a few lengths up to the longest.
        private static void AddLinesThroughAI(List<BarrierPlacement> ListOption, Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter AimTarget, SpellBarrierForm Form)
        {
            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            float LengthUnits = PracticeMath.ToUnits(Form.MaxLengthFeet);
            Vector3 Center = CombatFrame.PositionIn(AimTarget, Frame);
            Vector3 Toward = Center - SpellUser.Position;
            Toward.Z = 0f;
            if (Toward.LengthSquared() > .01f)
            {
                Vector3 Across = Vector3.Normalize(new Vector3(-Toward.Y, Toward.X, 0f));
                foreach (float LengthFraction in ArrayLengthFraction)
                {
                    ListOption.Add(CreateLine(Frame, Center, Across, LengthUnits * LengthFraction));
                }
            }

            foreach (PlayerCharacter OtherHostile in Fight.Bodies)
            {
                if (OtherHostile == AimTarget || OtherHostile.CurrentHP <= 0 || !Fight.Relations.IsHostile(SpellUser, OtherHostile))
                {
                    continue;
                }

                Vector3 Along = CombatFrame.PositionIn(OtherHostile, Frame) - Center;
                Along.Z = 0f;
                if (Along.LengthSquared() > .01f && Along.Length() < LengthUnits)
                {
                    Vector3 Direction = Vector3.Normalize(Along);
                    ListOption.Add(CreateLine(Frame, Center + Along * .5f, Direction, LengthUnits));
                }
            }
        }

        // Lines square to the way between the spell user and the hostile, at a few places along it and a few lengths.
        private static void AddBlockingLinesAI(List<BarrierPlacement> ListOption, PlayerCharacter SpellUser, PlayerCharacter Threat, SpellBarrierForm Form)
        {
            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            Vector3 Toward = CombatFrame.PositionIn(Threat, Frame) - SpellUser.Position;
            Toward.Z = 0f;
            if (Toward.LengthSquared() < .01f)
            {
                return;
            }

            Vector3 Across = Vector3.Normalize(new Vector3(-Toward.Y, Toward.X, 0f));
            foreach (float BlockingFraction in ArrayBlockingFraction)
            {
                foreach (float LengthFraction in ArrayLengthFraction)
                {
                    ListOption.Add(CreateLine(Frame, SpellUser.Position + Toward * BlockingFraction, Across, PracticeMath.ToUnits(Form.MaxLengthFeet) * LengthFraction));
                }
            }
        }

        private static BarrierPlacement CreateLine(MapInfo Frame, Vector3 Center, Vector3 Direction, float LengthUnits)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            ListPoint.Add(Center - Direction * (LengthUnits * .5f));
            ListPoint.Add(Center + Direction * (LengthUnits * .5f));
            return new BarrierPlacement(Frame, SpellBarrierForm.Shapes.Line, ListPoint, false);
        }

        // The nearest living hostile that can't strike the spell user yet but would reach it with a Stride, the one the barrier would hold back.
        private static PlayerCharacter GetNearestThreatAI(OverworldEncounter Encounter, PlayerCharacter SpellUser)
        {
            PlayerCharacter NearestThreat = null;
            float NearestDistance = float.MaxValue;
            foreach (PlayerCharacter Hostile in Encounter.Fight.Bodies)
            {
                Weapon HostileWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Hostile);
                if (Hostile.CurrentHP <= 0 || HostileWeapon == null || !Encounter.Fight.Relations.IsHostile(Hostile, SpellUser))
                {
                    continue;
                }

                float Distance = CombatFrame.Distance(Hostile, SpellUser);
                float ReachUnits = Encounter.GetStrikeReachUnits(Hostile, SpellUser, HostileWeapon);
                if (Distance > ReachUnits && Distance <= ReachUnits + PracticeMath.StrideUnits(Hostile) && Distance < NearestDistance)
                {
                    NearestThreat = Hostile;
                    NearestDistance = Distance;
                }
            }

            return NearestThreat;
        }

        /// <summary>
        /// The damage the barrier placed so would keep from the spell user this round: two Strikes from each hostile it stops, one that would reach it with a Stride
        /// across a barrier that stops creatures, or one that strikes it now across a barrier that stops effects.
        /// </summary>
        public static int GetAIDamageAvoided(OverworldEncounter Encounter, PlayerCharacter SpellUser, SpellBarrierForm Form, BarrierPlacement Placement)
        {
            List<BarrierSection> ListSection = new List<BarrierSection>();
            SpellBarrier.AddSections(ListSection, Form, Placement, 0);
            Vector3 SpellUserPoint = CombatFrame.PositionIn(SpellUser, Placement.Frame) + SpellBarrier.LineRise;
            int DamageAvoided = 0;
            foreach (PlayerCharacter Hostile in Encounter.Fight.Bodies)
            {
                Weapon HostileWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Hostile);
                if (Hostile.CurrentHP <= 0 || HostileWeapon == null || !Encounter.Fight.Relations.IsHostile(Hostile, SpellUser))
                {
                    continue;
                }

                float Distance = CombatFrame.Distance(Hostile, SpellUser);
                float ReachUnits = Encounter.GetStrikeReachUnits(Hostile, SpellUser, HostileWeapon);
                bool StrikesNow = Distance <= ReachUnits;
                bool StrikesAfterStride = !StrikesNow && Distance <= ReachUnits + PracticeMath.StrideUnits(Hostile);
                if ((StrikesNow && !Form.BlocksEffect) || (StrikesAfterStride && !Form.BlocksMovement) || (!StrikesNow && !StrikesAfterStride))
                {
                    continue;
                }

                Vector3 HostilePoint = CombatFrame.PositionIn(Hostile, Placement.Frame) + SpellBarrier.LineRise;
                foreach (BarrierSection Section in ListSection)
                {
                    if (Section.IsCrossedBy(HostilePoint, SpellUserPoint))
                    {
                        DamageAvoided += 2 * WeaponStrikeEstimate.GetAverageHitDamage(Hostile, HostileWeapon, 0);
                        break;
                    }
                }
            }

            return DamageAvoided;
        }

        // The living creatures standing on the barrier placed so, which its zone acts on as it rises.
        public static List<PlayerCharacter> GetCreaturesOnBarrierAI(Skirmish Fight, SpellBarrierForm Form, BarrierPlacement Placement)
        {
            List<BarrierSection> ListSection = new List<BarrierSection>();
            SpellBarrier.AddSections(ListSection, Form, Placement, 0);
            List<PlayerCharacter> ListOnBarrier = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0)
                {
                    continue;
                }

                Vector3 CombatantPoint = CombatFrame.PositionIn(Combatant, Placement.Frame);
                foreach (BarrierSection Section in ListSection)
                {
                    if (Section.GetGroundDistance(CombatantPoint) <= 0f)
                    {
                        ListOnBarrier.Add(Combatant);
                        break;
                    }
                }
            }

            return ListOnBarrier;
        }
    }
}
