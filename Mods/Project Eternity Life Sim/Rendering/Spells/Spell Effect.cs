using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One cast as it is seen: the magic that gathers in the hands of its user, what leaves them for each target, and what happens there once the rules say that it lands.
    public sealed class SpellEffect
    {
        private const float ShortestFlightSeconds = .1f;
        private const float LongestFlightSeconds = 1.1f;
        // How long what it left goes on following the bodies once it is over.
        private const float FadeSeconds = 2.5f;
        // What fills an area already shows on the creatures in it: each has less of its own.
        private const float ImpactShareInArea = .55f;
        // A cone, a line or a wave takes a moment to reach its end.
        private const float SpreadMetersPerSecond = 32f;
        private const float LongestSpreadSeconds = .3f;
        // How far the light of each moment reaches, and how strong it is.
        private const float HandLightMeters = 3.6f;
        private const float HandLightStrength = .8f;
        private const float CastLightMeters = 5.5f;
        private const float CastLightStrength = 1.2f;
        private const float CastLightSeconds = .3f;
        private const float ImpactLightMeters = 7f;
        private const float ImpactLightStrength = 1.6f;
        private const float ImpactLightSeconds = .5f;
        // How long a lightning takes to leap from one target to the next.
        private const float LeapSeconds = .08f;

        private readonly CastableSpell ShownSpell;
        private readonly PlayerCharacter SpellUser;
        private readonly SpellLook Look;
        private readonly List<string> ListHandBoneName;
        private readonly List<PlayerCharacter> ListTarget;
        // Where the areas of the spell are, in absolute space. Empty for a spell that isn't sent to a place.
        private readonly List<Vector3> ListPlace;
        // How far what starts at a creature spreads, as a cone. 0 for a spell without such an area.
        private readonly float SpreadUnits;
        private readonly float ReleaseSeconds;
        private readonly float FlightSeconds;
        private readonly List<BodyBurst> ListGlow;
        private readonly List<BodyBurst> ListImpact;
        private readonly List<SpellFlight> ListFlight;
        private readonly List<SpellBolt> ListBolt;
        private float ElapsedSeconds;
        private float SecondsOver;
        private bool _IsReleased;
        private bool IsOver;
        private bool LandsOnRelease;
        private bool FillsArea;

        // It left the hands of its user.
        public bool IsReleased { get { return _IsReleased; } }

        // ReleaseSeconds: when it leaves the hands of its user. 0 for a spell that takes effect at once.
        private SpellEffect(CastableSpell ShownSpell, SpellLook Look, List<string> ListHandBoneName, List<PlayerCharacter> ListTarget, List<Vector3> ListPlace, float SpreadUnits,
            float ReleaseSeconds)
        {
            this.SpreadUnits = SpreadUnits;
            this.ShownSpell = ShownSpell;
            this.Look = Look;
            this.ListHandBoneName = ListHandBoneName;
            this.ListTarget = ListTarget;
            this.ListPlace = ListPlace;
            this.ReleaseSeconds = ReleaseSeconds;
            SpellUser = ShownSpell.GetPerformer();
            ListGlow = new List<BodyBurst>();
            ListImpact = new List<BodyBurst>();
            ListFlight = new List<SpellFlight>();
            ListBolt = new List<SpellBolt>();
            FlightSeconds = MeasureFlight();
            if (ReleaseSeconds > 0f)
            {
                AddAtHands(SpellLook.Moments.Gather, ListGlow);
            }
        }

        // Null when nothing of the spell is seen, or when its user is in no place of the world. Motion: null for a user that keeps its own.
        public static SpellEffect Start(CastableSpell CastSpell, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext, SpellCastMotion Motion, float ReleaseSeconds)
        {
            PlayerCharacter SpellUser = CastSpell.GetPerformer();
            SpellLook Look = SpellLook.GetLook(SpellCastContext);
            if (Look == null || SpellUser.SharedMapContex == null || SpellUser.SharedMapContex.CurrentMapInfo == null)
            {
                return null;
            }

            List<string> ListHandBoneName = new List<string>();
            if (!SpellUser.Animation.HasHumanSkeleton())
            {
                ListHandBoneName.Add("Head");
            }
            else if (Motion == null)
            {
                ListHandBoneName.Add("RightHand");
            }
            else
            {
                ListHandBoneName.AddRange(Motion.ListHandBoneName);
            }

            List<PlayerCharacter> ListAimedCreature = new List<PlayerCharacter>();
            List<Vector3> ListPlace = new List<Vector3>();
            Vector3 ChunkShift = ChunkOrigin.Near(SpellUser.SharedMapContex.CurrentMapInfo);
            foreach (Vector3 AreaPoint in CastSpell.GetSentAreaPoints(ListTarget, SpellCastContext))
            {
                ListPlace.Add(WorldAnchor.Absolute(ChunkOrigin.ModelWorld(AreaPoint, ChunkShift) + Vector3.Up * BodyBurst.ChestUnits));
            }

            // The Strikes of its user are seen by themselves, and an area that starts at its user doesn't fly.
            bool ReachesCreatures = !CastableSpell.HasArea(SpellCastContext.Area) || SpellCastContext.AreaAroundTarget || SpellCastContext.AreaFromTarget;
            if (ListPlace.Count == 0 && ReachesCreatures && !SpellCastContext.HasUserActions())
            {
                foreach (PlayerCharacter Target in ListTarget)
                {
                    if (Target != null && Target != SpellUser)
                    {
                        ListAimedCreature.Add(Target);
                    }
                }
            }

            float SpreadUnits = 0f;
            if (ListPlace.Count == 0 && CastableSpell.HasArea(SpellCastContext.Area))
            {
                SpreadUnits = PracticeMath.ToUnits(SpellCastContext.AreaFeet);
            }

            SpellEffect StartedEffect = new SpellEffect(CastSpell, Look, ListHandBoneName, ListAimedCreature, ListPlace, SpreadUnits, ReleaseSeconds);
            SpellUser.Animation.SpellEffects.Add(StartedEffect);
            return StartedEffect;
        }

        // The seconds from the hands to the farthest target: they are all reached together. 0 for a spell that doesn't fly.
        public float GetFlightSeconds()
        {
            return FlightSeconds;
        }

        public bool CanBeDodged()
        {
            return Look.CanBeDodged() && ListTarget.Count > 0;
        }

        public bool HasEnded()
        {
            return IsOver && SecondsOver >= FadeSeconds;
        }

        // For a spell the rules already played, as one cast outside an encounter: it reaches its targets as soon as it leaves the hands.
        public void LandOnRelease()
        {
            LandsOnRelease = true;
        }

        public void Advance(float Seconds)
        {
            ElapsedSeconds += Seconds;
            if (!_IsReleased && ElapsedSeconds >= ReleaseSeconds)
            {
                Release();
            }

            foreach (BodyBurst Glow in ListGlow)
            {
                Glow.Follow();
            }

            foreach (BodyBurst Impact in ListImpact)
            {
                Impact.Follow();
            }

            for (int F = ListFlight.Count - 1; F >= 0; F--)
            {
                ListFlight[F].Advance(Seconds);
                if (ListFlight[F].HasEnded)
                {
                    ListFlight.RemoveAt(F);
                }
            }

            for (int B = ListBolt.Count - 1; B >= 0; B--)
            {
                ListBolt[B].Advance(Seconds);
                if (ListBolt[B].HasEnded)
                {
                    ListBolt.RemoveAt(B);
                }
            }

            if (IsOver)
            {
                SecondsOver += Seconds;
            }
        }

        // The spell does something to the creature.
        public void LandOn(PlayerCharacter ReachedCreature)
        {
            Release();
            foreach (SpellFlight ActiveFlight in ListFlight)
            {
                if (ActiveFlight.Target == ReachedCreature)
                {
                    ActiveFlight.Land();
                }
            }

            float SizeShare = 1f;
            if (FillsArea)
            {
                SizeShare = ImpactShareInArea;
            }

            BodyBurst NewImpact = new BodyBurst(Look.GetAnimationName(ShownSpell.CastSpell, SpellLook.Moments.Impact), ReachedCreature, BodyBurst.ChestBoneName, SizeShare);
            NewImpact.Shown.Light = Look.CreateLight(ImpactLightMeters * SizeShare * PracticeMath.UnitsPerMeter, ImpactLightStrength, Vector3.Zero, ImpactLightSeconds);
            ListImpact.Add(NewImpact);
        }

        // The area of the spell goes off.
        public void LandInArea(SpellDamageArea Area)
        {
            Release();
            FillsArea = true;
            foreach (SpellFlight ActiveFlight in ListFlight)
            {
                if (ActiveFlight.Target == null)
                {
                    ActiveFlight.Land();
                }
            }

            SpellAreaFilling.Add(Look, ShownSpell.CastSpell, Area, ListPlace.Count > 0);
        }

        // Nothing more lands: what didn't reach its target goes on past it.
        public void Finish()
        {
            Release();
            foreach (SpellFlight ActiveFlight in ListFlight)
            {
                ActiveFlight.Miss();
            }

            IsOver = true;
        }

        private void Release()
        {
            if (_IsReleased)
            {
                return;
            }

            _IsReleased = true;
            foreach (BodyBurst Glow in ListGlow)
            {
                WorldBursts.Remove(Glow.Shown);
            }

            ListGlow.Clear();
            AddAtHands(SpellLook.Moments.Cast, ListGlow);
            if (Look.Path == SpellLook.Paths.Beam)
            {
                AddBolts();
            }
            else if (FlightSeconds > 0f)
            {
                foreach (PlayerCharacter Target in ListTarget)
                {
                    AddFlight(Target, Vector3.Zero);
                }

                foreach (Vector3 Place in ListPlace)
                {
                    AddFlight(null, Place);
                }
            }

            if (LandsOnRelease)
            {
                foreach (PlayerCharacter Target in ListTarget)
                {
                    LandOn(Target);
                }

                if (ListTarget.Count == 0)
                {
                    LandOn(SpellUser);
                }

                Finish();
            }
        }

        // It leaps from each target to the next one, as the user looks at one of them only.
        private void AddBolts()
        {
            string AnimationName = Look.GetAnimationName(ShownSpell.CastSpell, SpellLook.Moments.Beam);
            PlayerCharacter Source = null;
            foreach (PlayerCharacter Target in SpellChain.GetOrder(SpellUser, ListTarget))
            {
                ListBolt.Add(new SpellBolt(AnimationName, Look, GetHandPlace(), Source, Target, Vector3.Zero, ListBolt.Count * LeapSeconds));
                Source = Target;
            }

            foreach (Vector3 Place in ListPlace)
            {
                ListBolt.Add(new SpellBolt(AnimationName, Look, GetHandPlace(), null, null, Place, 0f));
            }
        }

        private void AddFlight(PlayerCharacter Target, Vector3 Place)
        {
            ListFlight.Add(new SpellFlight(Look.GetAnimationName(ShownSpell.CastSpell, SpellLook.Moments.Flight), Look, GetHandPlace(), Target, Place, FlightSeconds));
        }

        // Between the hands that cast.
        private Vector3 GetHandPlace()
        {
            Vector3 HandPlace = Vector3.Zero;
            foreach (string HandBoneName in ListHandBoneName)
            {
                HandPlace += SpellUser.Animation.GetAbsoluteBonePosition(HandBoneName) / ListHandBoneName.Count;
            }

            return HandPlace;
        }

        private void AddAtHands(SpellLook.Moments Moment, List<BodyBurst> ListBurst)
        {
            foreach (string HandBoneName in ListHandBoneName)
            {
                BodyBurst NewBurst = new BodyBurst(Look.GetAnimationName(ShownSpell.CastSpell, Moment), SpellUser, HandBoneName, 1f);
                if (Moment == SpellLook.Moments.Gather)
                {
                    NewBurst.Shown.Light = Look.CreateLight(HandLightMeters * PracticeMath.UnitsPerMeter, HandLightStrength / ListHandBoneName.Count, Vector3.Zero, 0f);
                }
                else
                {
                    NewBurst.Shown.Light = Look.CreateLight(CastLightMeters * PracticeMath.UnitsPerMeter, CastLightStrength / ListHandBoneName.Count, Vector3.Zero, CastLightSeconds);
                }

                ListBurst.Add(NewBurst);
            }
        }

        private float MeasureFlight()
        {
            if (SpreadUnits > 0f && ReleaseSeconds > 0f)
            {
                return MathHelper.Min(LongestSpreadSeconds, SpreadUnits / (SpreadMetersPerSecond * PracticeMath.UnitsPerMeter));
            }

            if (Look.Path != SpellLook.Paths.Flight || ReleaseSeconds <= 0f)
            {
                return 0f;
            }

            float LongestWay = 0f;
            foreach (PlayerCharacter Target in ListTarget)
            {
                LongestWay = Math.Max(LongestWay, CombatFrame.Distance(SpellUser, Target));
            }

            foreach (Vector3 Place in ListPlace)
            {
                LongestWay = Math.Max(LongestWay, Vector3.Distance(SpellUser.Animation.GetAbsoluteBonePosition(BodyBurst.ChestBoneName), Place));
            }

            if (LongestWay <= 0f)
            {
                return 0f;
            }

            return MathHelper.Clamp(LongestWay / (Look.SpeedMeters * PracticeMath.UnitsPerMeter), ShortestFlightSeconds, LongestFlightSeconds);
        }
    }
}
