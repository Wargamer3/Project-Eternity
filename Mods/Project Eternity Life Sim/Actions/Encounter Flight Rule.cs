using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a spell makes a creature fly. The fly Speed equals the land Speed of the creature, or the fly Speed of its battle form.
    public sealed class EncounterFlightRule
    {
        // Who flies: the user of the spell, as one that attacks a target and lifts its user, or each creature the spell reaches: its targets, or its user when it has none.
        public enum Flyers : byte { SpellUser, ReachedCreatures }

        public readonly Flyers Flyer;
        // The user falls at the end of a turn without a Fly action.
        public readonly bool RequiresFlyAction;
        // The land Speed of the user is divided by it during the flight.
        public readonly int LandSpeedDivisor;
        // Flying up costs no more than flying in any other direction.
        public readonly bool FreeVerticalMovement;
        // The user flies through solid objects up to this thick. 0 for a flight that does not.
        public readonly float PassableThicknessFeet;
        // The user falls when it ends its turn in the air, unless it succeeds at the hold check the cast rank allows.
        public readonly bool FallsAtTurnEnd;
        public readonly string HoldSkill;
        public readonly int HoldDifficulty;
        // The cast rank from which the user can attempt the hold check. 0 for a flight without one.
        public readonly int HoldMinimumRank;
        // The fly Speed the flight gives, such as 15 feet. 0 for a flight at the user's land Speed.
        public readonly int SpeedFeet;
        // The least fly Speed of a flight at the land Speed, as "your Speed or 20 feet, whichever is greater". 0 for none.
        public readonly int MinimumSpeedFeet;
        // When the spell ends while the creature is still flying, it floats to the ground and takes no damage from the fall, as gentle landing.
        public readonly bool LandsGentlyAtEnd;
        // It only goes down, by gliding on each turn, and is over once the creature lands.
        public readonly bool Glides;

        public EncounterFlightRule(Flyers Flyer, bool RequiresFlyAction, int LandSpeedDivisor, bool FreeVerticalMovement, float PassableThicknessFeet, bool FallsAtTurnEnd,
            string HoldSkill, int HoldDifficulty, int HoldMinimumRank, int SpeedFeet, int MinimumSpeedFeet, bool LandsGentlyAtEnd)
        {
            this.Flyer = Flyer;
            this.SpeedFeet = SpeedFeet;
            this.MinimumSpeedFeet = MinimumSpeedFeet;
            this.LandsGentlyAtEnd = LandsGentlyAtEnd;
            this.RequiresFlyAction = RequiresFlyAction;
            this.LandSpeedDivisor = LandSpeedDivisor;
            this.FreeVerticalMovement = FreeVerticalMovement;
            this.PassableThicknessFeet = PassableThicknessFeet;
            this.FallsAtTurnEnd = FallsAtTurnEnd;
            this.HoldSkill = HoldSkill;
            this.HoldDifficulty = HoldDifficulty;
            this.HoldMinimumRank = HoldMinimumRank;
        }

        // A flight no spell gives: with wings of its own, at the fly Speed or at a land Speed that is at least the minimum, or a glide.
        public EncounterFlightRule(bool Glides, int SpeedFeet, int MinimumSpeedFeet)
            : this(Flyers.SpellUser, true, 1, false, 0f, false, string.Empty, 0, 0, SpeedFeet, MinimumSpeedFeet, !Glides)
        {
            this.Glides = Glides;
        }

        public int GetSpeedFeet(PlayerCharacter Character)
        {
            if (Glides)
            {
                return 0;
            }

            return GetBaseSpeedFeet(Character) + Character.Combat.WildSkills.GetFlySpeedBonusFeet();
        }

        // The fly Speed of the creature's battle form, otherwise the one the flight gives, otherwise its land Speed, at least the minimum.
        private int GetBaseSpeedFeet(PlayerCharacter Character)
        {
            if (Character.BattleForm.GetFlySpeedFeet() > 0)
            {
                return Character.BattleForm.GetFlySpeedFeet();
            }

            if (SpeedFeet > 0)
            {
                return SpeedFeet;
            }

            return Math.Max(PracticeMath.LandSpeedFeet(Character), MinimumSpeedFeet);
        }

        public int GetLandSpeedFeet(int SpeedFeet)
        {
            return SpeedFeet / Math.Max(1, LandSpeedDivisor);
        }

        public bool HoldsAtTurnEnd(PlayerCharacter Character, int SpellRank, out string Result)
        {
            Result = string.Empty;
            if (!FallsAtTurnEnd)
            {
                return true;
            }

            if (HoldMinimumRank <= 0 || SpellRank < HoldMinimumRank)
            {
                Result = Character.Name + " ends their turn airborne and falls.";
                return false;
            }

            int Bonus = Character.DEX;
            ProficiencyLink HoldProficiency;
            if (Character.DicProficiencyLevelByName.TryGetValue(HoldSkill, out HoldProficiency) && HoldProficiency.ProficiencyRank > Proficiency.ProficiencyRanks.None)
            {
                Bonus = HoldProficiency.GetValue() + Character.GetProficiencyItemBonus(HoldProficiency.LinkedProficiencyRelativePath);
            }

            int Penalty = Math.Max(Character.Combat.StatusPenalty(HoldSkill), Character.Combat.StatusPenalty("DEX")) + Character.Combat.CircumstancePenalty(HoldSkill);
            int Natural = FightRoll.RollCheckNatural(Character, HoldSkill, RandomHelper.Next(20) + 1);
            StrikeDegree Degree = PracticeMath.Degree(Natural, Bonus, Penalty, HoldDifficulty);
            FightRoll.OfferCheckResult(new CheckEvent(Character, CheckEvent.CheckKinds.Skill, HoldSkill, Degree));
            bool Holds = Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
            Result = Character.Name + " attempts " + HoldSkill + " (" + (Natural + Bonus - Penalty) + " vs DC " + HoldDifficulty + "). " + Degree + ".";
            if (!Holds)
            {
                Result += " " + Character.Name + " falls.";
            }

            return Holds;
        }

        // How much of its Speed a flight in the direction spends. The part of it that climbs costs as much again, as difficult terrain.
        public float GetFlightDistanceCost(Vector3 Direction)
        {
            float Distance = Direction.Length();
            if (Glides)
            {
                return new Vector2(Direction.X, Direction.Y).Length();
            }

            if (FreeVerticalMovement)
            {
                return Distance;
            }

            if (Direction.Z > .01f)
            {
                return Distance + Direction.Z;
            }

            if (Direction.Z < -.01f && Math.Abs(Direction.X) < .01f && Math.Abs(Direction.Y) < .01f)
            {
                return Distance * .5f;
            }

            return Distance;
        }
    }
}
