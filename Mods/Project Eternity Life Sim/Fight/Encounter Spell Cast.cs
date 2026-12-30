using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell being cast once its cost was paid (CastableSpell.Cast): it starts as an action, which can make its user waste it (EncounterActionStart), those
    /// watching its user react to its gestures or to its ranged attack and can disrupt it, the creatures of the fight are asked about it (Casts A Spell), its user makes the
    /// motion of the spell, then it takes effect (CastableSpell.ApplyCast) when it leaves the hands. The moves that are part of it come before that or after, and it is complete
    /// once they are made and the sequences it started, as the saves against it, are over, with what it has creatures do then (SpellFollowUp). It is lost without a move it
    /// needs before it takes effect. It keeps its own spell context, which it takes up again each time it goes on, as after a player answered.
    /// </summary>
    public sealed class EncounterSpellCast : EncounterSequence
    {
        // A spell that is counteracted dies in the hands of its user once the gesture of the other has reached its height, and never before it has gathered.
        private const float CounterSeconds = .45f;

        public enum Stages
        {
            StartAction, ActInZones, OfferWatcherReactions, OfferReactions, WaitForRelease, MoveBeforeEffects, ApplyCast, WaitForStartedSequences, PlayFollowUps, MoveAfterEffects
        }

        private readonly Skirmish Fight;
        // The spell as it is cast. The moves that come before what it does can give its area other points.
        private CastableSpell SpellToCast;
        private readonly List<PlayerCharacter> ListTarget;
        // The hostile targets that stood as the spell was cast. A spell cast at a place or at its user alone can have a null target.
        private readonly List<PlayerCharacter> ListStandingFoe;
        private readonly int ActionsSpent;
        private readonly int Natural;
        // What triggered the spell when it is a reaction, null for a cast with actions.
        private readonly ReactionTrigger Trigger;
        private readonly LifeSimSpellCastContext SpellCastContext;
        private readonly CreatureAction CastAction;
        private readonly EncounterActionStart ActionStart;
        // Null for a cast that gives those who watch it no opening.
        private readonly EncounterWatcherReactions WatcherReactions;
        // Null for an action, which isn't a spell the creatures of the fight react to.
        private readonly EncounterCastReactionOffer ReactionOffer;
        private readonly List<EncounterSequence> ListStartedSequence;
        // The creatures it reached as it took effect, those it was found to have no effect on left out: it can heal them, or move them out of its area.
        private readonly List<PlayerCharacter> ListReachedCreature;
        // Null until it took effect.
        private EncounterOrderedSequences FollowUps;
        // The moment the spell reaches its targets.
        private StrikeContact Release;
        // The moves that are part of the spell, those that come before what it does and those that come after. Null until they start.
        private EncounterGrantedMoves EarlierMoves;
        private EncounterGrantedMoves LaterMoves;
        private Stages Stage;
        private EncounterZoneActStart ZoneActStart;

        public EncounterSpellCast(Skirmish Fight, CastableSpell SpellToCast, List<PlayerCharacter> ListTarget, int ActionsSpent, int Natural, ReactionTrigger Trigger,
            LifeSimSpellCastContext SpellCastContext)
        {
            this.Fight = Fight;
            this.SpellToCast = SpellToCast;
            this.ListTarget = new List<PlayerCharacter>(ListTarget);
            ListStandingFoe = new List<PlayerCharacter>();
            foreach (PlayerCharacter Target in ListTarget)
            {
                if (Target != null && Target.CurrentHP > 0 && Fight.Relations.IsHostile(SpellToCast.SpellUser, Target))
                {
                    ListStandingFoe.Add(Target);
                }
            }

            this.ActionsSpent = ActionsSpent;
            this.Natural = Natural;
            this.Trigger = Trigger;
            this.SpellCastContext = SpellCastContext;
            if (!SpellToCast.CastSpell.IsAction())
            {
                ReactionOffer = new EncounterCastReactionOffer(Fight, SpellCastContext.Outcome.CastingSpell);
                SpellToCast.SpellUser.Combat.RememberSpellWitnesses(Fight);
            }

            SpellCastContext.Outcome.CastingSpell.Look = SpellLook.GetLook(SpellCastContext);
            ListStartedSequence = new List<EncounterSequence>();
            ListReachedCreature = new List<PlayerCharacter>();
            CastAction = SpellToCast.CreateCastAction(Fight, ListTarget, Trigger, SpellCastContext);
            ActionStart = new EncounterActionStart(Fight, CastAction);
            Stage = Stages.StartAction;
            // A spell cast as a reaction gives no opening.
            if (Trigger != null)
            {
                return;
            }

            if (SpellToCast.IsManipulateCast(SpellCastContext))
            {
                WatcherReactions = new EncounterWatcherReactions(SpellToCast.SpellUser.Combat.CombatEncounter, SpellToCast.SpellUser, EncounterWatcherReactions.Openings.ManipulateAction);
            }
            else if (SpellToCast.MakesRangedAttack(SpellCastContext))
            {
                WatcherReactions = new EncounterWatcherReactions(SpellToCast.SpellUser.Combat.CombatEncounter, SpellToCast.SpellUser, EncounterWatcherReactions.Openings.RangedAttack);
            }
            else if (SpellToCast.CastSpell.IsAction() && SpellCastContext.Outcome.UserCheck != null && SpellToCast.SpellUser.Combat.CombatEncounter != null)
            {
                // An action with a check is seen as a maneuver is, for the allies that help with it.
                WatcherReactions = new EncounterWatcherReactions(SpellToCast.SpellUser.Combat.CombatEncounter, CastAction);
            }

            if (WatcherReactions != null && SpellToCast.CastSpell.IsAction())
            {
                WatcherReactions.WatchedAction = CastAction;
            }
        }

        public override void PlayStages()
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            Params.SpellCasts.ResumeCast(SpellCastContext);
            PlayCastStages();
            Params.SpellCasts.EndNestedCast();
        }

        private void PlayCastStages()
        {
            if (Stage == Stages.StartAction)
            {
                ActionStart.PlayStages();
                if (!ActionStart.IsComplete)
                {
                    return;
                }

                if (CastAction.IsWasted)
                {
                    BurstSpell(SpellToCast.GetUseWord("The spell is wasted.", "The action is wasted."));
                    return;
                }

                Stage = Stages.OfferWatcherReactions;
                if (!SpellToCast.CastSpell.IsAction())
                {
                    ZoneActStart = new EncounterZoneActStart(Fight, SpellToCast.SpellUser, LifeSimRequirement.SpellZoneCastStartRequirementName);
                    Stage = Stages.ActInZones;
                }
            }

            if (Stage == Stages.ActInZones)
            {
                ZoneActStart.PlayStages();
                if (!ZoneActStart.IsComplete)
                {
                    return;
                }

                if (ZoneActStart.StopsAct())
                {
                    BurstSpell("The spell is disrupted.");
                    return;
                }

                Stage = Stages.OfferWatcherReactions;
            }

            if (Stage == Stages.OfferWatcherReactions)
            {
                if (WatcherReactions != null)
                {
                    WatcherReactions.PlayStages();
                    if (!WatcherReactions.IsComplete)
                    {
                        HoldSpell();
                        return;
                    }

                    if (WatcherReactions.IsInterrupted && !KeepsDisruptedSpell())
                    {
                        BurstSpell(SpellToCast.GetUseWord("The spell is disrupted.", string.Empty));
                        return;
                    }
                }

                Stage = Stages.OfferReactions;
            }

            if (Stage == Stages.OfferReactions)
            {
                if (ReactionOffer != null)
                {
                    ReactionOffer.PlayStages();
                    if (!ReactionOffer.IsComplete)
                    {
                        HoldSpell();
                        return;
                    }
                }

                OverworldEncounter Encounter = SpellToCast.SpellUser.Combat.CombatEncounter;
                if (Encounter.RealTime)
                {
                    SpellToCast = SpellToCast.CreateHoldingAim(ListTarget, SpellCastContext);
                }

                if (DiesInHands())
                {
                    HoldSpell();
                    Release = Encounter.AddStrikeContact(CounterSeconds);
                }
                else
                {
                    Release = Encounter.StartSpellMotion(SpellToCast, ListTarget, SpellCastContext, Trigger != null);
                }

                Stage = Stages.WaitForRelease;
            }

            if (Stage == Stages.WaitForRelease)
            {
                if (!Release.IsReached())
                {
                    return;
                }

                if (DiesInHands())
                {
                    SpellToCast.GetPerformer().Animation.LoseHeldSpell();
                }

                if (!SpareFallenFoes())
                {
                    return;
                }

                EarlierMoves = SpellToCast.CreateCastMoves(ListTarget, GetReachedCreatures(), SpellCastContext, true, null);
                Stage = Stages.MoveBeforeEffects;
            }

            if (Stage == Stages.MoveBeforeEffects)
            {
                EarlierMoves.PlayStages();
                if (!EarlierMoves.IsComplete)
                {
                    return;
                }

                if (EarlierMoves.HasMissedMove() || SpellToCast.SpellUser.CurrentHP <= 0)
                {
                    Fight.Report(new CombatLogLine().AddCombatant(SpellToCast.SpellUser).AddText("'s ").AddAction(SpellToCast.CastSpell.Name).AddText(" is disrupted by its move."));
                    LoseSpell(SpellToCast.GetUseWord("The spell is disrupted.", string.Empty));
                    return;
                }

                if (EarlierMoves.CrossesCreature() && !TargetCrossedCreature())
                {
                    return;
                }

                List<Vector3> ListAreaPoint = EarlierMoves.GetAreaPoints(SpellToCast.SpellUser);
                if (ListAreaPoint.Count > 0)
                {
                    SpellToCast = SpellToCast.CreateAimedAt(ListAreaPoint);
                }

                Stage = Stages.ApplyCast;
            }

            if (Stage == Stages.ApplyCast)
            {
                ListReachedCreature.AddRange(GetReachedCreatures());
                if (!SpellToCast.CastSpell.IsAction() && !EnterGlobes())
                {
                    LoseSpell("The spell is counteracted.");
                    return;
                }

                ShowLanding();
                SpellToCast.ApplyCast(Fight, ListTarget, ActionsSpent, Natural, Trigger, SpellCastContext, ListStartedSequence);
                OfferTouches();
                Stage = Stages.WaitForStartedSequences;
            }

            if (Stage == Stages.WaitForStartedSequences)
            {
                foreach (EncounterSequence StartedSequence in ListStartedSequence)
                {
                    if (!StartedSequence.IsComplete)
                    {
                        return;
                    }
                }

                FinishShownEffect();
                SpellCastContext.LastingSpell.AddStruckCreatures(ListReachedCreature);
                foreach (PlayerCharacter UnchangedCreature in SpellCastContext.LastingSpell.ListUnchangedCreature)
                {
                    ListReachedCreature.Remove(UnchangedCreature);
                }

                FollowUps = SpellToCast.CreateCastFollowUps(Fight, ListReachedCreature, SpellCastContext);
                Stage = Stages.PlayFollowUps;
            }

            if (Stage == Stages.PlayFollowUps)
            {
                FollowUps.PlayStages();
                if (!FollowUps.IsComplete)
                {
                    return;
                }

                LaterMoves = SpellToCast.CreateCastMoves(ListTarget, ListReachedCreature, SpellCastContext, false, EarlierMoves);
                Stage = Stages.MoveAfterEffects;
            }

            LaterMoves.PlayStages();
            if (!LaterMoves.IsComplete)
            {
                return;
            }

            LaterMoves.EndSpellWithoutNeededMove(SpellCastContext.LastingSpell);
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            bool IsOver = LastingSpell.EndsAfterMoves || (LastingSpell.IsFeltByNobody() && SpellToCast.SpellUser.ActiveSpells.IsLasting(LastingSpell));
            if (IsOver)
            {
                SpellToCast.SpellUser.ActiveSpells.EndSpell(SpellCastContext.LastingSpell);
            }

            EarlierMoves.EndFlights();
            LaterMoves.EndFlights();

            IsComplete = true;
            SpellToCast.OfferUserReactions(SpellCastContext.Outcome.CastingSpell);
        }

        // What the spell does is seen on each creature it reaches. An attack is seen on the one it hits (EncounterSpellAttack), and the Strikes of its user by themselves.
        private void ShowLanding()
        {
            SpellEffect ShownEffect = SpellCastContext.Outcome.CastingSpell.ShownEffect;
            if (ShownEffect == null || SpellCastContext.Outcome.CastingSpell.Counteracted || SpellCastContext.IsSpellAttack() || SpellCastContext.HasUserActions())
            {
                return;
            }

            SpellDamageArea CastArea = SpellToCast.GetCastArea(ListTarget, SpellCastContext);
            if (CastArea != null)
            {
                ShownEffect.LandInArea(CastArea);
            }

            foreach (PlayerCharacter ReachedCreature in SpellToCast.GetReachedCreatures(Fight, ListTarget, SpellCastContext))
            {
                ShownEffect.LandOn(ReachedCreature);
            }
        }

        private void FinishShownEffect()
        {
            if (SpellCastContext.Outcome.CastingSpell.ShownEffect != null)
            {
                SpellCastContext.Outcome.CastingSpell.ShownEffect.Finish();
            }
        }

        // In real time, a foe that fell to another blow while the spell was on its way is spared, and so is one that dodges a spell that flies at it. False when nobody is
        // left to target: the spell does nothing.
        private bool SpareFallenFoes()
        {
            OverworldEncounter Encounter = SpellToCast.SpellUser.Combat.CombatEncounter;
            // An area goes off where it is, whoever is still there.
            if (!Encounter.RealTime || CastableSpell.HasArea(SpellCastContext.Area))
            {
                return true;
            }

            SpellEffect ShownEffect = SpellCastContext.Outcome.CastingSpell.ShownEffect;
            foreach (PlayerCharacter Foe in ListStandingFoe)
            {
                bool IsDodged = ShownEffect != null && ShownEffect.CanBeDodged() && Encounter.Action.GetFighter(Foe).IsEvading();
                if (Foe.CurrentHP <= 0 || IsDodged)
                {
                    ListTarget.Remove(Foe);
                    if (ListTarget.Count == 0)
                    {
                        string LostBlowReason = Encounter.GetLostBlowReason(SpellToCast.SpellUser, Foe, null, true, 0f);
                        Fight.Report(OverworldEncounter.CreateLostBlowLine(SpellToCast.SpellUser, SpellToCast.CastSpell.Name, Foe, LostBlowReason));
                        LoseSpell(Fight.LastResult);
                        return false;
                    }
                }
            }

            return true;
        }

        // A spell user that casts steadily keeps the spell on a flat check, unless it fell.
        private bool KeepsDisruptedSpell()
        {
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            int Difficulty = SpellUser.Combat.SteadyCastingDifficulty;
            if (Difficulty == 0 || SpellToCast.CastSpell.IsAction() || SpellUser.CurrentHP <= 0)
            {
                return false;
            }

            bool IsKept = RandomHelper.Next(20) + 1 >= Difficulty;
            CombatLogLine CheckLine = new CombatLogLine().AddCombatant(SpellUser).AddText(" loses its hold on ").AddAction(SpellToCast.CastSpell.Name).AddText(".");
            if (IsKept)
            {
                CheckLine = new CombatLogLine().AddCombatant(SpellUser).AddText(" keeps its hold on ").AddAction(SpellToCast.CastSpell.Name).AddText(".");
            }

            Fight.Report(CheckLine);
            return IsKept;
        }

        // The creatures the spell reaches now, which only its moves and what follows it ask for. Empty for a spell without them.
        private List<PlayerCharacter> GetReachedCreatures()
        {
            if (SpellCastContext.ListGrantedMove.Count == 0 && SpellCastContext.ListFollowUp.Count == 0)
            {
                return new List<PlayerCharacter>();
            }

            return SpellToCast.GetReachedCreatures(Fight, ListTarget, SpellCastContext);
        }

        // The spell acts on the creature its user passed through. False when there is none: the spell does nothing more.
        private bool TargetCrossedCreature()
        {
            PlayerCharacter CrossedCreature = EarlierMoves.GetCrossedCreature();
            if (CrossedCreature == null)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellToCast.SpellUser).AddText(SpellToCast.GetUseWord(" cast ", " used ")).AddAction(SpellToCast.CastSpell.Name)
                    .AddText(" and passed through no creature."));
                LoseSpell(string.Empty);
                return false;
            }

            ListTarget.Clear();
            ListTarget.Add(CrossedCreature);
            return true;
        }

        // A spell with a range of touch touches its targets. One that attacks touches the target it hits (EncounterSpellAttack).
        private void OfferTouches()
        {
            if (SpellToCast.CastSpell.Range != Spell.Ranges.Touch || SpellCastContext.Defense == Spell.Defenses.AC || SpellCastContext.Outcome.CastingSpell.Counteracted)
            {
                return;
            }

            foreach (PlayerCharacter TouchedCreature in SpellCastContext.Outcome.CastingSpell.ListTarget)
            {
                if (TouchedCreature != SpellToCast.SpellUser)
                {
                    Fight.OfferTouch(SpellToCast.SpellUser, TouchedCreature);
                }
            }
        }

        // Its user holds the spell between its hands while the others react to it. In an action fight nobody waits for them.
        private void HoldSpell()
        {
            CharacterAnimation Body = SpellToCast.GetPerformer().Animation;
            if (IsSeenGathering() && !Body.HeldSpell.IsHeld)
            {
                SpellToCast.FaceAim(ListTarget);
                Body.HoldSpell(SpellToCast.CastSpell, SpellCastContext.Outcome.CastingSpell.Look);
            }
        }

        private bool IsSeenGathering()
        {
            return !SpellToCast.CastSpell.IsAction() && !SpellToCast.SpellUser.Combat.CombatEncounter.RealTime;
        }

        // Another counteracted it before it left the hands of its user.
        private bool DiesInHands()
        {
            return IsSeenGathering() && SpellCastContext.Outcome.CastingSpell.Counteracted;
        }

        // The spell is lost before it leaves the hands of its user, and is seen to burst.
        private void BurstSpell(string Result)
        {
            if (IsSeenGathering())
            {
                SpellToCast.GetPerformer().Animation.LoseHeldSpell();
            }

            LoseSpell(Result);
        }

        // The globes that attempt to counteract what comes into them do, and the creatures inside those that did are left out. False when the spell has no target left.
        private bool EnterGlobes()
        {
            TriggeringSpell CastingSpell = SpellCastContext.Outcome.CastingSpell;
            if (SpellToCast.LacksPlace(ListTarget, SpellCastContext))
            {
                return true;
            }

            List<PlayerCharacter> ListCastCreature = SpellToCast.GetReachedCreatures(Fight, ListTarget, SpellCastContext);
            SpellGlobes.CheckCast(Fight, SpellToCast, SpellCastContext, ListTarget, ListCastCreature);
            bool HadTarget = ListTarget.Count > 0 && ListTarget[0] != null;
            foreach (PlayerCharacter ReachedCreature in ListCastCreature)
            {
                if (SpellGlobes.Shields(CastingSpell.ListStoppingGlobe, ReachedCreature))
                {
                    ListTarget.Remove(ReachedCreature);
                    ListReachedCreature.Remove(ReachedCreature);
                }
                else
                {
                    CastingSpell.ListReachedCreature.Add(ReachedCreature);
                }
            }

            return !HadTarget || ListTarget.Count > 0;
        }

        // The spell does nothing, and what it cost is spent.
        private void LoseSpell(string Result)
        {
            SpellToCast.GetPerformer().Animation.HeldSpell.End();
            FinishShownEffect();
            if (EarlierMoves != null)
            {
                EarlierMoves.EndFlights();
            }

            Fight.LastDegree = null;
            Fight.LastDamage = 0;
            Fight.LastResult = Result;
            IsComplete = true;
        }
    }
}
