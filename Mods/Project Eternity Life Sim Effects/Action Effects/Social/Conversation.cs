using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Two people who talk. The listener stops what they do and turns to the speaker until it is over, or until the speaker takes too long to come.
    public sealed class Conversation
    {
        private const string ListenGoalName = "Listen";
        private const double LongestWaitSeconds = 20d;
        // Above what a need or a shift can interrupt.
        private const int ListenUrgency = 1000;
        private const float TurnSpeed = 6f;
        // How far apart two people who talk stand, and how far they can still hear each other out.
        private const float StandDistance = 38f;
        private const float TalkReach = 60f;
        private const int SpotCount = 8;

        public readonly PlayerCharacter Speaker;
        public readonly PlayerCharacter Listener;
        private readonly AIObjective Listening;
        private bool IsOver;

        public Conversation(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            this.Speaker = Speaker;
            this.Listener = Listener;
            Listening = new AIObjective();
            Listening.GoalName = ListenGoalName;
            Listening.HasFixedPlan = true;
            Listening.Urgency = ListenUrgency;
        }

        // Someone of the household is led by its player, who talks for them.
        public static bool CanBegin(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            return SocialStep.CanMeet(Speaker, Listener) && Listener.AI.AIControlled && !AttitudeRules.IsOfHousehold(Listener) && !Listener.Movement.BedRest.Active
                && SpokenLanguage.IsUnderstood(Speaker, Listener);
        }

        // Seconds: how long the speaker talks once in front of the listener.
        public void Begin(double Seconds)
        {
            ListenStep Listen = new ListenStep(Listener, this, LongestWaitSeconds + Seconds);
            Listening.ListRemainingStep.Add(Listen);
            Listener.Orders.PushShortTerm(Listening);
            Listen.OnStarted();
        }

        // Whether both still talk: a listener who had something more pressing to do, as to fight, is gone.
        public bool GoesOn()
        {
            return !IsOver && Listener.Orders.TopObjective() == Listening && CanBegin(Speaker, Listener);
        }

        public bool IsInReach()
        {
            return GetOffset().Length() <= TalkReach;
        }

        // Adds the way of the speaker to the nearest free spot around the listener. False when there is none.
        public bool AppendTravel(List<AutomatedAction> ListStep)
        {
            if (GetOffset().Length() <= StandDistance + 1f)
            {
                return true;
            }

            float NearestAngle = MathF.Atan2(-GetOffset().Y, -GetOffset().X);
            for (int S = 0; S < SpotCount; S++)
            {
                // The side the speaker comes from first, then the others on both sides of it.
                int Turn = (S + 1) / 2;
                if (S % 2 == 1)
                {
                    Turn = -Turn;
                }

                float Angle = NearestAngle + Turn * MathHelper.TwoPi / SpotCount;
                Vector3 Spot = Listener.Position + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * StandDistance;
                List<AutomatedAction> ListTravel = new List<AutomatedAction>();
                if (CharacterJourney.AppendTravelSteps(Speaker, Listener.SharedMapContex.CurrentMapInfo, Spot, ListTravel, null, null, false))
                {
                    ListStep.AddRange(ListTravel);
                    return true;
                }
            }

            return false;
        }

        // From the speaker to the listener.
        private Vector3 GetOffset()
        {
            return ChunkOrigin.Rebase(Listener.Position, Listener.SharedMapContex.CurrentMapInfo, Speaker.SharedMapContex.CurrentMapInfo) - Speaker.Position;
        }

        public void End()
        {
            IsOver = true;
        }

        public static void TurnTo(PlayerCharacter Person, PlayerCharacter Other, double Seconds)
        {
            Vector3 Place = ChunkOrigin.Rebase(Other.Position, Other.SharedMapContex.CurrentMapInfo, Person.SharedMapContex.CurrentMapInfo);
            float X = Place.X - Person.Position.X;
            float Y = Place.Y - Person.Position.Y;
            if (Person.Movement.Seating.Active || X * X + Y * Y < 1f)
            {
                return;
            }

            float CurrentYaw = ThirdPersonRig.YawOf(Person.RotationMatrix);
            float WantedTurn = MathHelper.WrapAngle(MathF.Atan2(X, Y) - CurrentYaw);
            float LargestTurn = TurnSpeed * Convert.ToSingle(Seconds);
            Person.RotationMatrix = Matrix.CreateRotationY(CurrentYaw + MathHelper.Clamp(WantedTurn, -LargestTurn, LargestTurn));
        }
    }
}
