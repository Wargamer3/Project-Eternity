using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a fighter stands around its foe in an action fight: where nobody else is and, for one with a taste for going behind their lines, across from an ally, so that the foe is
    // caught between them.
    public sealed class ActionStand
    {
        private const float SpreadDegrees = 35f;
        // From this far around the foe two allies have it between them, by the rules (Skirmish.IsFlanked).
        private const float FlankingDegrees = 122f;
        // How far around the foe from its ally it looks for a place, on both sides.
        private static readonly float[] ArrayWantedDegrees = new float[] { 150f, 180f, 210f };
        // An ally farther than this from the foe doesn't keep it busy.
        private const float PartnerMeters = 3.5f;
        // It goes around its foe by this much at a time, and a little farther from it on the way, instead of running through it.
        private const float LongestTurnDegrees = 60f;
        private const float WideTurnDegrees = 40f;
        private const float WideTurnMeters = .7f;

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Combatant;
        // Which way it goes around its foe by itself, 1 or -1.
        private readonly float Side;

        public ActionStand(OverworldEncounter Encounter, PlayerCharacter Combatant, float Side)
        {
            this.Encounter = Encounter;
            this.Combatant = Combatant;
            this.Side = Side;
        }

        // A place at the distance from the foe. Angle: how far around it the combatant goes when it has no better place to go to.
        public Vector3 GetPlace(PlayerCharacter Foe, float Distance, float Angle)
        {
            float Turn = Angle;
            if (LikesToFlank() && HasPartner(Foe))
            {
                Turn = GetTurnToFlank(Foe);
            }

            if (Math.Abs(Turn) > MathHelper.ToRadians(WideTurnDegrees))
            {
                Distance += WideTurnMeters * PracticeMath.UnitsPerMeter;
            }

            return GetFreePlace(Foe, Distance, GetYawFrom(Foe, Combatant) + Turn);
        }

        // True when it would rather go behind the foe before it strikes.
        public bool WantsToFlank(PlayerCharacter Foe)
        {
            return LikesToFlank() && GetTurnToFlank(Foe) != 0f;
        }

        private bool LikesToFlank()
        {
            return FightStand.TasteOf(Combatant) == CombatTaste.BehindTheirLines;
        }

        private bool HasPartner(PlayerCharacter Foe)
        {
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (IsPartner(Foe, OtherCreature))
                {
                    return true;
                }
            }

            return false;
        }

        // How far around the foe the nearest place across from an ally is. 0 when it already stands at one, without an ally around the foe, or when the foe has its back to a wall.
        private float GetTurnToFlank(PlayerCharacter Foe)
        {
            float OwnYaw = GetYawFrom(Foe, Combatant);
            float ShortestTurn = 0f;
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (!IsPartner(Foe, OtherCreature))
                {
                    continue;
                }

                float Between = MathHelper.WrapAngle(OwnYaw - GetYawFrom(Foe, OtherCreature));
                if (Math.Abs(Between) >= MathHelper.ToRadians(FlankingDegrees))
                {
                    return 0f;
                }

                foreach (float WantedDegrees in ArrayWantedDegrees)
                {
                    float Turn = MathHelper.WrapAngle(MathHelper.ToRadians(WantedDegrees) - Between);
                    if ((ShortestTurn == 0f || Math.Abs(Turn) < Math.Abs(ShortestTurn)) && IsOpen(Foe, OwnYaw + Turn))
                    {
                        ShortestTurn = Turn;
                    }
                }
            }

            float LongestTurn = MathHelper.ToRadians(LongestTurnDegrees);
            return MathHelper.Clamp(ShortestTurn, -LongestTurn, LongestTurn);
        }

        private bool IsPartner(PlayerCharacter Foe, PlayerCharacter OtherCreature)
        {
            return Encounter.Fight.Relations.IsAllied(OtherCreature, Combatant) && ActionArc.GetDistance(Foe, OtherCreature) <= PartnerMeters * PracticeMath.UnitsPerMeter;
        }

        // True when it could stand right beside the foe on that side.
        private bool IsOpen(PlayerCharacter Foe, float Yaw)
        {
            float Distance = OverworldEncounter.GetAdjacentDistanceUnits(Combatant, Foe);
            return FightStand.IsOpenBeside(Combatant, Foe, GetPoint(CombatFrame.PositionSeenBy(Combatant, Foe), Distance, Yaw));
        }

        private bool IsFree(PlayerCharacter Foe, Vector3 Place)
        {
            return !Encounter.Action.IsTaken(Combatant, Foe, Place) && FightStand.IsOpenBeside(Combatant, Foe, Place);
        }

        // The place around the foe closest to that side where nobody else stands, so that they surround it instead of crowding on one side. When there is none, its own side.
        private Vector3 GetFreePlace(PlayerCharacter Foe, float Distance, float Yaw)
        {
            Vector3 FoePosition = CombatFrame.PositionSeenBy(Combatant, Foe);
            for (float Turn = 0f; Turn <= MathHelper.Pi; Turn += MathHelper.ToRadians(SpreadDegrees))
            {
                Vector3 Place = GetPoint(FoePosition, Distance, Yaw + Turn * Side);
                if (IsFree(Foe, Place))
                {
                    return Place;
                }

                Place = GetPoint(FoePosition, Distance, Yaw - Turn * Side);
                if (IsFree(Foe, Place))
                {
                    return Place;
                }
            }

            return GetPoint(FoePosition, Distance, GetYawFrom(Foe, Combatant));
        }

        private static Vector3 GetPoint(Vector3 FoePosition, float Distance, float Yaw)
        {
            return FoePosition + new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f) * Distance;
        }

        // Which way the creature stands, seen from the foe.
        private static float GetYawFrom(PlayerCharacter Foe, PlayerCharacter Creature)
        {
            return ActionArc.GetYawTo(Foe, Creature);
        }
    }
}
