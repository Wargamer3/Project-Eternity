using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// One creature that lives in a habitat, from the moment it is there to be seen until it is gone.
    /// </summary>
    public sealed class WildCreature
    {
        private enum Moods { Calm, Warning, Attacking, Fleeing, Fighting, Beaten, Captured }

        // Nobody fights someone of this side: a creature changes sides for its fight.
        public const string PeacefulFactionId = "Wild";
        private const double LookSeconds = 0.2d;
        private const float ShySightMeters = 16f;
        private const float WarySightMeters = 15f;
        private const float FierceSightMeters = 20f;
        // It attacks who comes this close in spite of its warning.
        private const float WarningMeters = 7f;
        // It attacks who stays in its sight for this long.
        private const double WarningSeconds = 5d;
        // It runs until it is this far from who scared it.
        private const float SafeMeters = 35f;
        private const double ShortestRestSeconds = 8d;
        private const double RestSpanSeconds = 8d;
        // After a fight, it leaves everyone alone for this long.
        private const double TruceSeconds = 25d;
        // How long a beaten one lies there.
        private const double LyingSeconds = 4d;
        // How long a captured one takes to fade into the card.
        private const double FadingSeconds = 0.7d;
        private const string WarningClip = "Battle Cry Unarmed";
        // Only some of them have it.
        private const string GrazingClip = "Graze";
        private const string ShyAIProfilePath = "Beast";

        public readonly PlayerCharacter Body;
        private readonly NavMapGameManager MapManager;
        private readonly WildKind Kind;
        private readonly WildWay Way;
        private readonly string FightingFactionId;
        private Moods Mood;
        private double LookDelay;
        private double RestRemaining;
        private bool IsStrolling;
        private double WarningRemaining;
        private double TruceRemaining;
        private double BeatenSeconds;
        private double FadedSeconds;
        // It leaves for good: another one takes its place later.
        private bool IsLeaving;

        // Place: on the ground, in the coordinates of the chunk.
        public WildCreature(WildKind Kind, WorldArea Habitat, NavMapGameManager MapManager, MapInfo Chunk, Vector3 Place)
        {
            this.Kind = Kind;
            this.MapManager = MapManager;
            BestiaryEntry CreatureEntry = new BestiaryEntry(Kind.BestiaryPath);
            if (Kind.LookPath.Length > 0)
            {
                CreatureEntry.ModelPath = Kind.LookPath;
            }

            if (Kind.Temper == WildKind.Tempers.Shy)
            {
                // It saves its life when it can, whatever its sheet says of the way it fights.
                CreatureEntry.AIProfilePath = ShyAIProfilePath;
            }

            Body = new PlayerCharacter(CreatureEntry, MapManager.Content, MapManager, Chunk);
            FightingFactionId = Body.Combat.CombatFactionId;
            Body.Combat.CombatFactionId = PeacefulFactionId;
            Body.AI.AIControlled = true;
            Body.Init();
            Way = new WildWay(Body, Habitat);
            Chunk.Adopt(Body);
            Body.Movement.SetPosition(Place);
            // The physics keeps it on the ground and out of the walls.
            MapManager.Physics.Adopt(Body);
            Body.RotationMatrix = Matrix.CreateRotationY(Convert.ToSingle(RandomHelper.NextDouble()) * MathHelper.TwoPi);
            Body.AI.SeedBelief();
            KeepWalkingOrder.Give(Body, Way.Walked);
            Mood = Moods.Calm;
            RestRemaining = RandomHelper.NextDouble() * RestSpanSeconds;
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

        public bool IsFighting()
        {
            return Mood == Moods.Fighting;
        }

        public bool IsWarning()
        {
            return Mood == Moods.Warning;
        }

        // It opens the fight itself.
        public bool IsAttacking()
        {
            return Mood == Moods.Attacking;
        }

        // True for one that can still be fought.
        public bool IsStanding()
        {
            return Mood != Moods.Beaten && Mood != Moods.Captured && !IsLeaving;
        }

        // Nobody will miss it: it was beaten a while ago, or it ran away for good.
        public bool IsGone(PlayerCharacter Visitor)
        {
            return (Mood == Moods.Beaten && BeatenSeconds >= LyingSeconds) || (Mood == Moods.Captured && FadedSeconds >= FadingSeconds) || (IsLeaving && !Way.IsWalking() && GetDistance(Visitor) > SafeMeters * PracticeMath.UnitsPerMeter);
        }

        public float GetDistance(PlayerCharacter Visitor)
        {
            return Vector3.Distance(ArenaGround.GetWorldPosition(Body), ArenaGround.GetWorldPosition(Visitor));
        }

        public void StartFighting()
        {
            Mood = Moods.Fighting;
            Way.Stop();
            IsStrolling = false;
            Body.Animation.EndActionMotion();
            Body.Combat.CombatFactionId = FightingFactionId;
        }

        public void Fall()
        {
            Mood = Moods.Beaten;
            BeatenSeconds = 0d;
        }

        public void GoIntoCard()
        {
            Mood = Moods.Captured;
            FadedSeconds = 0d;
        }

        // It stays there, for one that won or lost sight of its foes.
        public void CalmDown()
        {
            StopFighting();
            Mood = Moods.Calm;
            RestRemaining = 0d;
        }

        public void RunAwayForGood()
        {
            StopFighting();
            Mood = Moods.Fleeing;
            IsLeaving = true;
        }

        private void StopFighting()
        {
            Body.Combat.CombatFactionId = PeacefulFactionId;
            Body.HealthRecovery.RecoverFully();
            TruceRemaining = TruceSeconds;
        }

        public void Update(double Seconds, PlayerCharacter Visitor)
        {
            if (Mood == Moods.Fighting || Mood == Moods.Attacking)
            {
                return;
            }

            if (Mood == Moods.Beaten)
            {
                BeatenSeconds += Seconds;
                return;
            }

            if (Mood == Moods.Captured)
            {
                FadedSeconds += Seconds;
                Body.Rendering.Opacity = Math.Max(0f, 1f - Convert.ToSingle(FadedSeconds / FadingSeconds));
                return;
            }

            TruceRemaining -= Seconds;
            RestRemaining -= Seconds;
            if (Mood == Moods.Warning)
            {
                WarningRemaining -= Seconds;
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
                case Moods.Calm:
                    Live(Visitor);
                    break;

                case Moods.Warning:
                    Warn(Visitor);
                    break;

                case Moods.Fleeing:
                    Flee(Visitor);
                    break;
            }
        }

        private void Live(PlayerCharacter Visitor)
        {
            if (TruceRemaining <= 0d && WildSight.Notices(MapManager, Body, Visitor, GetSightMeters()))
            {
                React();
                return;
            }

            if (IsStrolling && !Way.IsWalking())
            {
                IsStrolling = false;
                RestRemaining = ShortestRestSeconds + RandomHelper.NextDouble() * RestSpanSeconds;
                Body.Animation.PlayActionMotion(GrazingClip);
            }

            if (IsStrolling || RestRemaining > 0d)
            {
                return;
            }

            IsStrolling = true;
            if (Way.IsHome())
            {
                Way.Stroll();
            }
            else
            {
                Way.StrollHome();
            }
        }

        private float GetSightMeters()
        {
            switch (Kind.Temper)
            {
                case WildKind.Tempers.Shy:
                    return ShySightMeters;

                case WildKind.Tempers.Wary:
                    return WarySightMeters;

                default:
                    return FierceSightMeters;
            }
        }

        private void React()
        {
            Way.Stop();
            IsStrolling = false;
            Body.Animation.EndActionMotion();
            switch (Kind.Temper)
            {
                case WildKind.Tempers.Shy:
                    Mood = Moods.Fleeing;
                    break;

                case WildKind.Tempers.Wary:
                    Mood = Moods.Warning;
                    WarningRemaining = WarningSeconds;
                    Body.Animation.PlayActionMotion(WarningClip);
                    break;

                default:
                    Mood = Moods.Attacking;
                    break;
            }
        }

        private void Warn(PlayerCharacter Visitor)
        {
            float Distance = GetDistance(Visitor);
            if (Distance <= WarningMeters * PracticeMath.UnitsPerMeter || WarningRemaining <= 0d)
            {
                Mood = Moods.Attacking;
            }
            else if (Distance > WarySightMeters * PracticeMath.UnitsPerMeter)
            {
                Mood = Moods.Calm;
            }
        }

        private void Flee(PlayerCharacter Visitor)
        {
            if (!IsLeaving && GetDistance(Visitor) > SafeMeters * PracticeMath.UnitsPerMeter)
            {
                Mood = Moods.Calm;
                Way.Stop();
            }
            else if (!Way.IsWalking())
            {
                Way.RunFrom(ArenaGround.GetWorldPosition(Visitor));
            }
        }
    }
}
