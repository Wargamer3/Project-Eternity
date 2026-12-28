using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The body of a Cepter in the world. They walk their way, rest at its stops, and turn to the sorcerer who comes close.
    /// </summary>
    public sealed class WalkingCepter
    {
        private enum Moods { Walking, Resting, Coming, Waiting, Leaving }

        private const double LookSeconds = 0.2d;
        private const float SightMeters = 16f;
        // Close enough to talk.
        private const float MeetingDistance = 2.2f * PracticeMath.UnitsPerMeter;
        private const float TalkingDistance = 3.5f * PracticeMath.UnitsPerMeter;
        // The sorcerer walked away from them.
        private const float LostDistance = 22f * PracticeMath.UnitsPerMeter;
        private const double ShortestRestSeconds = 5d;
        private const double RestSpanSeconds = 7d;
        // They leave alone the sorcerer they just talked to for this long.
        private const double PatienceSeconds = 180d;
        private const double GreetingSeconds = 4d;

        public readonly PlayerCharacter Body;
        private readonly Cepter Person;
        private readonly NavMapGameManager MapManager;
        private readonly CepterWay Way;
        private Moods Mood;
        private double LookDelay;
        private double RestRemaining;
        private double PatienceRemaining;
        // They stand beside the sorcerer they came to.
        private bool HasCome;

        // Place: on the ground, in the coordinates of the chunk.
        public WalkingCepter(Cepter Person, List<Vector2> ListStop, int FirstStopIndex, NavMapGameManager MapManager, MapInfo Chunk, Vector3 Place)
        {
            this.Person = Person;
            this.MapManager = MapManager;
            Body = new PlayerCharacter(Person.BodyTemplate, MapManager.Content, MapManager, Chunk);
            Body.Name = Person.Name;
            Body.Combat.CombatFactionId = WildCreature.PeacefulFactionId;
            Body.AI.AIControlled = true;
            Body.Init();
            Way = new CepterWay(Body, ListStop, FirstStopIndex);
            Chunk.Adopt(Body);
            Body.Movement.SetPosition(Place);
            MapManager.Physics.Adopt(Body);
            Body.AI.SeedBelief();
            KeepWalkingOrder.Give(Body, Way.Walked);
            Mood = Moods.Resting;
        }

        public void LeaveWorld()
        {
            KeepWalkingOrder.TakeBack(Body);
            Body.SharedMapContex.CurrentMapInfo.Drop(Body);
            if (MapManager.Physics.Drives(Body))
            {
                MapManager.Physics.Release(Body);
            }
        }

        public float GetDistance(PlayerCharacter Visitor)
        {
            return Vector3.Distance(ArenaGround.GetWorldPosition(Body), ArenaGround.GetWorldPosition(Visitor));
        }

        public bool CanTalkTo(PlayerCharacter Visitor)
        {
            return Mood != Moods.Leaving && GetDistance(Visitor) <= TalkingDistance;
        }

        // They came to the sorcerer, and speak first.
        public bool IsSpeakingFirst(PlayerCharacter Visitor)
        {
            return HasCome && Mood == Moods.Coming && GetDistance(Visitor) <= TalkingDistance;
        }

        public bool IsLeaving()
        {
            return Mood == Moods.Leaving;
        }

        public void Say(string Words)
        {
            SpeechBubbles.Say(Body, Words, GreetingSeconds);
        }

        // The talk is over. They go back to their way.
        public void EndTalk()
        {
            PatienceRemaining = PatienceSeconds;
            Mood = Moods.Resting;
            RestRemaining = ShortestRestSeconds;
            Way.Stop();
        }

        // Beaten, they walk away until nobody sees them.
        public void Leave()
        {
            EndTalk();
            Mood = Moods.Leaving;
        }

        public void Update(double Seconds, PlayerCharacter Visitor)
        {
            PatienceRemaining -= Seconds;
            RestRemaining -= Seconds;
            if (Mood == Moods.Waiting || (Mood == Moods.Coming && !Way.IsWalking()))
            {
                Turning.FacePerson(Body, Visitor, Seconds);
            }

            LookDelay -= Seconds;
            if (LookDelay > 0d)
            {
                return;
            }

            LookDelay = LookSeconds;
            switch (Mood)
            {
                case Moods.Coming:
                    Come(Visitor);
                    break;

                case Moods.Waiting:
                    if (GetDistance(Visitor) > TalkingDistance)
                    {
                        Mood = Moods.Walking;
                    }

                    break;

                case Moods.Leaving:
                    if (RestRemaining <= 0d)
                    {
                        FollowWay();
                    }

                    break;

                default:
                    Live(Visitor);
                    break;
            }
        }

        private void Live(PlayerCharacter Visitor)
        {
            if (GetDistance(Visitor) <= TalkingDistance)
            {
                Mood = Moods.Waiting;
                Way.Stop();
                return;
            }

            if (Person.ComesFirst && PatienceRemaining <= 0d && WildSight.Notices(MapManager, Body, Visitor, SightMeters))
            {
                Mood = Moods.Coming;
                HasCome = false;
                Say(Person.Greeting);
                return;
            }

            if (Mood == Moods.Walking && Way.IsAtStop())
            {
                Mood = Moods.Resting;
                RestRemaining = ShortestRestSeconds + RandomHelper.NextDouble() * RestSpanSeconds;
                Way.Stop();
                Way.ChooseNextStop();
            }
            else if (Mood == Moods.Walking || RestRemaining <= 0d)
            {
                Mood = Moods.Walking;
                FollowWay();
            }
        }

        private void FollowWay()
        {
            if (Way.IsAtStop())
            {
                Way.ChooseNextStop();
            }

            if (!Way.IsWalking())
            {
                Way.WalkOn();
            }
        }

        private void Come(PlayerCharacter Visitor)
        {
            if (GetDistance(Visitor) > LostDistance)
            {
                EndTalk();
                return;
            }

            // The sorcerer moves too, so they look again at each step.
            Way.WalkTo(Visitor, MeetingDistance);
            HasCome = !Way.IsWalking();
        }
    }
}
