using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The end of a Sneak, the step after its movement. As the movement ends, or a reaction stops it, one secret Stealth check is compared to the Perception DC
    // of each other combatant, allies included, the creature was hidden from or undetected by as it started: undetected on a success, hidden on a failure,
    // observed on a critical failure.
    // Cover against a combatant all along the way, at the start and at the end, gives +2, or +4 for greater cover. A combatant the creature ends with neither cover against
    // nor concealment from observes it without a check, unless the creature blends in the wild, or the combatant can't see it at all, as an invisible one: such a
    // creature is hidden at worst. One that Sneaks in the open stays undetected there on a success until its turn ends (StealthRules.CanSneakInOpen). A short way in a terrain it knows, one no foe detects needs no check: it stays undetected (TerrainStealth).
    public sealed class EncounterSneakEnd : AutomatedAction
    {
        private readonly Skirmish Fight;
        private readonly List<PlayerCharacter> ListUnseenObserver;
        private readonly Dictionary<PlayerCharacter, int> DicStartCoverBonusByObserver;
        // What lets the creature do without a check if it doesn't go far. Null when it needs one.
        private readonly TerrainStealth KnownTerrain;
        // Where the creature started, in the frame of its chunk then.
        private readonly Vector3 StartPosition;
        private readonly MapInfo StartFrame;

        public EncounterSneakEnd(Skirmish Fight, PlayerCharacter Creature)
            : base("Sneak", Creature)
        {
            this.Fight = Fight;
            ListUnseenObserver = new List<PlayerCharacter>();
            DicStartCoverBonusByObserver = new Dictionary<PlayerCharacter, int>();
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer != Creature && Observer.CurrentHP > 0 && EncounterAwareness.GetDetectionState(Fight, Observer, Creature) != EncounterAwareness.DetectionStates.Observed)
                {
                    ListUnseenObserver.Add(Observer);
                    DicStartCoverBonusByObserver.Add(Observer, StealthRules.GetCoverBonus(Fight, Observer, Creature));
                }
            }

            StartPosition = Creature.Position;
            StartFrame = CombatFrame.FrameOf(Creature);
            KnownTerrain = Creature.Combat.WildSkills.GetUncheckedSneak();
            if (KnownTerrain == null)
            {
                KnownTerrain = WildSkills.GetSharedStealth(Fight, Creature);
            }

            if (KnownTerrain != null && (IsDetectedByFoe() || IsNearFoe(KnownTerrain.FoeDistanceFeet)))
            {
                KnownTerrain = null;
            }
        }

        private EncounterSneakEnd(Skirmish Fight, PlayerCharacter Creature, List<PlayerCharacter> ListUnseenObserver, Dictionary<PlayerCharacter, int> DicStartCoverBonusByObserver,
            TerrainStealth KnownTerrain, Vector3 StartPosition, MapInfo StartFrame)
            : base("Sneak", Creature)
        {
            this.Fight = Fight;
            this.KnownTerrain = KnownTerrain;
            this.StartPosition = StartPosition;
            this.StartFrame = StartFrame;
            this.ListUnseenObserver = new List<PlayerCharacter>(ListUnseenObserver);
            this.DicStartCoverBonusByObserver = new Dictionary<PlayerCharacter, int>(DicStartCoverBonusByObserver);
        }

        private bool IsDetectedByFoe()
        {
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer != Owner && Observer.CurrentHP > 0 && !Fight.Relations.IsAllied(Owner, Observer)
                    && EncounterAwareness.GetDetectionState(Fight, Observer, Owner) != EncounterAwareness.DetectionStates.Undetected)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsNearFoe(int DistanceFeet)
        {
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer.CurrentHP > 0 && Fight.Relations.IsHostile(Owner, Observer)
                    && CombatFrame.Distance(Owner, Observer) <= OverworldEncounter.GetReachUnits(Owner, Observer, DistanceFeet))
                {
                    return true;
                }
            }

            return false;
        }

        // A way this short passes no closer to a foe than one of its ends.
        private bool NeedsCheck()
        {
            if (KnownTerrain == null || IsNearFoe(KnownTerrain.FoeDistanceFeet))
            {
                return true;
            }

            return Vector3.Distance(CombatFrame.PositionIn(Owner, StartFrame), StartPosition) > PracticeMath.ToUnits(KnownTerrain.UncheckedSneakFeet) + 1f;
        }

        public override void OnStarted()
        {
        }

        public override bool Update(GameTime gameTime)
        {
            CheckStealth(RandomHelper.Next(20) + 1);
            return false;
        }

        // A reaction that stops the movement ends it where the creature stands.
        public override void OnCancel()
        {
            CheckStealth(RandomHelper.Next(20) + 1);
        }

        public void CheckStealth(int Natural)
        {
            bool WasHidden = EncounterAwareness.IsHiddenFromFoe(Fight, Owner);
            bool IsChecked = NeedsCheck();
            bool SneaksInOpen = StealthRules.CanSneakInOpen(Fight, Owner);
            CheckAgainstEachDC StealthCheck = new CheckAgainstEachDC(Owner, CheckEvent.CheckKinds.Skill, "Stealth", Natural);
            foreach (PlayerCharacter Observer in ListUnseenObserver)
            {
                if (Observer.CurrentHP <= 0)
                {
                    continue;
                }

                int CoverBonus = Math.Min(DicStartCoverBonusByObserver[Observer], StealthRules.GetCoverBonus(Fight, Observer, Owner));
                bool IsHidingPlace = CoverBonus > 0 || StealthRules.NeedsNoHidingPlace(Owner) || StealthRules.IsConcealedFrom(Fight, Observer, Owner)
                    || StealthRules.IsBehindCreature(Fight, Observer, Owner, true);
                bool IsInOpen = !EncounterAwareness.IsUnseenBy(Observer, Owner) && !IsHidingPlace;
                if (IsInOpen && !SneaksInOpen)
                {
                    Fight.Awareness.NoteStealth(Observer, Owner, EncounterAwareness.DetectionStates.Observed);
                    continue;
                }

                if (!IsChecked && !IsInOpen)
                {
                    Fight.Awareness.NoteStealth(Observer, Owner, EncounterAwareness.DetectionStates.Undetected);
                    continue;
                }

                int CircumstanceBonus = Math.Max(CoverBonus, StealthRules.GetSneakBonus(Owner));
                StrikeDegree Degree = StealthRules.RollStealth(Owner, StealthCheck, CircumstanceBonus, Observer);
                if (StealthCheck.RerollsFailure(Degree))
                {
                    Degree = StealthRules.RollStealth(Owner, StealthCheck, CircumstanceBonus, Observer);
                }

                if (Degree == StrikeDegree.Failure && Owner.Combat.SneaksSurely)
                {
                    Degree = StrikeDegree.Success;
                }

                StealthCheck.NoteDegree(Degree);
                if (IsInOpen)
                {
                    NoteOpenSneak(Observer, Degree);
                    continue;
                }

                switch (Degree)
                {
                    case StrikeDegree.CriticalSuccess:
                    case StrikeDegree.Success:
                        Fight.Awareness.NoteStealth(Observer, Owner, EncounterAwareness.DetectionStates.Undetected);
                        break;

                    case StrikeDegree.Failure:
                        Fight.Awareness.NoteStealth(Observer, Owner, EncounterAwareness.DetectionStates.Hidden);
                        break;

                    default:
                        Fight.Awareness.NoteStealth(Observer, Owner, EncounterAwareness.DetectionStates.Observed);
                        break;
                }
            }

            PlayCharacterSneak();
            EncounterAwareness.NoteLeftHiding(Fight, Owner, WasHidden);
            if (IsChecked)
            {
                StealthCheck.OfferResult();
            }
        }

        // Where nothing hides the creature, only a success keeps it unseen, and only until the end of its turn.
        private void NoteOpenSneak(PlayerCharacter Observer, StrikeDegree Degree)
        {
            if (Degree >= StrikeDegree.Success)
            {
                Fight.Awareness.NoteOpenSneak(Observer, Owner);
            }
            else
            {
                Fight.Awareness.NoteStealth(Observer, Owner, EncounterAwareness.DetectionStates.Observed);
            }
        }

        // What the traits and feats of the creature do about the nearest foe that no longer knows where it is.
        private void PlayCharacterSneak()
        {
            PlayerCharacter NearestFoe = null;
            float NearestDistance = float.MaxValue;
            foreach (PlayerCharacter Observer in ListUnseenObserver)
            {
                float ObserverDistance = CombatFrame.Distance(Owner, Observer);
                if (Observer.CurrentHP > 0 && Fight.Relations.IsHostile(Owner, Observer) && ObserverDistance < NearestDistance
                    && EncounterAwareness.GetDetectionState(Fight, Observer, Owner) == EncounterAwareness.DetectionStates.Undetected)
                {
                    NearestFoe = Observer;
                    NearestDistance = ObserverDistance;
                }
            }

            if (NearestFoe != null)
            {
                TraitMoment.Play(Fight, Owner, NearestFoe, LifeSimRequirement.AfterSneakRequirementName);
            }
        }

        protected override AutomatedAction Copy()
        {
            return new EncounterSneakEnd(Fight, Owner, ListUnseenObserver, DicStartCoverBonusByObserver, KnownTerrain, StartPosition, StartFrame);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }
}
