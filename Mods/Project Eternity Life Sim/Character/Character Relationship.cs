using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum RelationshipStatus { Hated, Neutral, Friendly, BestFriend, Lover, Married, }

    public enum RelationshipMood { Angry, Neutral, LoveyDovey, }

    public class CharacterRelationship
    {
        public const float FullBar = 100f;

        public PlayerCharacter Other;
        public float Progress;
        public RelationshipStatus Status;
        public RelationshipMood Mood;
        // How many steps better or worse what was said lately made the attitude, and the hour it wears off. It is not saved.
        private int AttitudeShift;
        private double AttitudeShiftEndHour;
        // Until when the person fights the other one on sight.
        private double FeudEndHour;

        public float Bar => Progress / FullBar;

        public CharacterRelationship(PlayerCharacter Other)
        {
            this.Other = Other;
            Status = RelationshipStatus.Neutral;
            Mood = RelationshipMood.Neutral;
        }

        // Whether nothing ever passed between them.
        public bool IsStrangers()
        {
            return Progress == 0f && Status == RelationshipStatus.Neutral && Mood == RelationshipMood.Neutral;
        }

        public void StartFeud(double EndHour)
        {
            FeudEndHour = EndHour;
        }

        public void EndFeud()
        {
            FeudEndHour = 0d;
        }

        public bool IsEnemy(double CurrentHour)
        {
            return Status == RelationshipStatus.Hated || HasFeud(CurrentHour);
        }

        public bool HasFeud(double CurrentHour)
        {
            return CurrentHour < FeudEndHour;
        }

        public int GetAttitudeShift(double CurrentHour)
        {
            if (CurrentHour >= AttitudeShiftEndHour)
            {
                return 0;
            }

            return AttitudeShift;
        }

        public void SetAttitudeShift(int Steps, double EndHour)
        {
            AttitudeShift = Steps;
            AttitudeShiftEndHour = EndHour;
        }

        public void AddProgress(float Amount)
        {
            Progress += Amount;
            if (Progress < 0f)
            {
                Progress = 0f;
            }

            if (Progress > FullBar)
            {
                Progress = FullBar;
            }
        }

        public static bool IsIntimate(CharacterRelationship Bond)
        {
            if (Bond == null)
            {
                return false;
            }

            return Bond.Status == RelationshipStatus.Lover || Bond.Status == RelationshipStatus.Married || Bond.Mood == RelationshipMood.LoveyDovey;
        }
    }
}
