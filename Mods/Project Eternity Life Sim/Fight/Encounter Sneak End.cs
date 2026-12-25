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
    // creature is hidden at worst.
    public sealed class EncounterSneakEnd : AutomatedAction
    {
        private readonly Skirmish Fight;
        private readonly List<PlayerCharacter> ListUnseenObserver;
        private readonly Dictionary<PlayerCharacter, int> DicStartCoverBonusByObserver;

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
        }

        private EncounterSneakEnd(Skirmish Fight, PlayerCharacter Creature, List<PlayerCharacter> ListUnseenObserver, Dictionary<PlayerCharacter, int> DicStartCoverBonusByObserver)
            : base("Sneak", Creature)
        {
            this.Fight = Fight;
            this.ListUnseenObserver = new List<PlayerCharacter>(ListUnseenObserver);
            this.DicStartCoverBonusByObserver = new Dictionary<PlayerCharacter, int>(DicStartCoverBonusByObserver);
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
            CheckAgainstEachDC StealthCheck = new CheckAgainstEachDC(Owner, CheckEvent.CheckKinds.Skill, "Stealth", Natural);
            foreach (PlayerCharacter Observer in ListUnseenObserver)
            {
                if (Observer.CurrentHP <= 0)
                {
                    continue;
                }

                int CoverBonus = Math.Min(DicStartCoverBonusByObserver[Observer], StealthRules.GetCoverBonus(Fight, Observer, Owner));
                bool IsHidingPlace = CoverBonus > 0 || StealthRules.NeedsNoHidingPlace(Owner) || StealthRules.IsConcealedFrom(Fight, Observer, Owner);
                if (!EncounterAwareness.IsUnseenBy(Observer, Owner) && !IsHidingPlace)
                {
                    Fight.Awareness.NoteStealth(Observer, Owner, EncounterAwareness.DetectionStates.Observed);
                    continue;
                }

                StrikeDegree Degree = StealthRules.RollStealth(Owner, StealthCheck.RollNatural(), CoverBonus, Observer);
                if (StealthCheck.RerollsFailure(Degree))
                {
                    Degree = StealthRules.RollStealth(Owner, StealthCheck.RollNatural(), CoverBonus, Observer);
                }

                if (Degree == StrikeDegree.Failure && Owner.Combat.SneaksSurely)
                {
                    Degree = StrikeDegree.Success;
                }

                StealthCheck.NoteDegree(Degree);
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
            StealthCheck.OfferResult();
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
            return new EncounterSneakEnd(Fight, Owner, ListUnseenObserver, DicStartCoverBonusByObserver);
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
