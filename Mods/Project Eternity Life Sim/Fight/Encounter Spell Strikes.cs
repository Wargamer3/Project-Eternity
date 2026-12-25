using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The Strikes a spell has its user make as part of its cast or of its Sustain, one after the other, each once the previous one and the reactions to it are over.
    /// A shield it raises for the spell, or the weapon it draws, comes first.
    /// The spell user chooses the creature it strikes when several can be. What the spell does besides comes after them, on the degree of the Strikes or on saves.
    /// </summary>
    public sealed class EncounterSpellStrikes : EncounterSequence
    {
        private enum Stages { RaiseShield, WaitForShield, MakeStrikes, ApplyEffects, WaitForEffects, ChooseChainedCreature, WaitForChain }

        private readonly Skirmish Fight;
        private readonly CastableSpell StrikingSpell;
        private readonly LifeSimSpellCastContext SpellCastContext;
        private readonly List<PlayerCharacter> ListTarget;
        // False for the Strikes of a Sustain or of another moment of a lasting spell.
        private readonly bool IsCast;
        private readonly List<PlayerCharacter> ListStruckCreature;
        private readonly List<SpellStrikeResult> ListResult;
        private readonly List<EncounterSequence> ListStartedSequence;
        // What the Strikes share when they go together. Null for Strikes that count one after the other.
        private readonly SpellStrikeGroup Group;
        // The hits so far of Strikes whose damage is combined. Null for Strikes whose damage counts one by one.
        private readonly List<StrikeContext> ListCombinedHit;
        // The creatures still to strike with a Strike made against each of several, in their order, and what strikes them all. Null when none is being made.
        private Queue<PlayerCharacter> PendingTarget;
        private Weapon SharedAttack;
        private int Natural;
        private int NextStrikeIndex;
        private bool HasLastStrikeHit;
        private SpellTargetChoice TargetChoice;
        private EncounterStrike StartedStrike;
        // The weapon the empty hand of the spell user took hold of for the Strike being made. Null for none.
        private Weapon JoinedWeapon;
        // The cast of the spell of its shield. Null when there is none to wait for.
        private EncounterSpellCast ShieldCast;
        // The action it takes on the target before a Strike that delivers a spell. Null for none.
        private EncounterFollowUpAction OpeningAction;
        private Stages Stage;
        // The spell going on to another creature. Null while there is none.
        private EncounterSpellStrikes ChainedDelivery;

        public EncounterSpellStrikes(Skirmish Fight, CastableSpell StrikingSpell, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListTarget, int Natural, bool IsCast)
        {
            this.Fight = Fight;
            this.StrikingSpell = StrikingSpell;
            this.SpellCastContext = SpellCastContext;
            this.ListTarget = ListTarget;
            this.Natural = Natural;
            this.IsCast = IsCast;
            ListStruckCreature = new List<PlayerCharacter>();
            ListResult = new List<SpellStrikeResult>();
            ListStartedSequence = new List<EncounterSequence>();
            if (SpellCastContext.StrikeGroup.IsRequested)
            {
                Group = new SpellStrikeGroup(StrikingSpell.SpellUser, SpellCastContext.StrikeGroup);
            }

            if (SpellCastContext.CombinesStrikeDamage)
            {
                ListCombinedHit = new List<StrikeContext>();
            }
        }

        // Strikes that were made for another spell deliver this one: it takes effect on their results.
        public EncounterSpellStrikes(Skirmish Fight, CastableSpell StrikingSpell, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListTarget, List<SpellStrikeResult> ListMadeResult)
            : this(Fight, StrikingSpell, SpellCastContext, ListTarget, 0, true)
        {
            ListResult.AddRange(ListMadeResult);
            Stage = Stages.ApplyEffects;
        }

        public override void PlayStages()
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.ResumeCast(SpellCastContext);
            PlaySpellStages();
            SpellCasts.EndNestedCast();
        }

        private void PlaySpellStages()
        {
            if (Stage == Stages.RaiseShield)
            {
                if (SpellCastContext.ShieldRaise.IsRequested())
                {
                    ShieldCast = SpellCastContext.ShieldRaise.Raise(Fight, StrikingSpell.SpellUser);
                }

                SpellCastContext.WeaponHandling.DrawWeapon(Fight, StrikingSpell.SpellUser);
                string OpeningActionPath = SpellCastContext.StrikeDelivery.OpeningActionPath;
                if (OpeningActionPath.Length > 0 && ListTarget.Count > 0)
                {
                    OpeningAction = new EncounterFollowUpAction(Fight, new CastableSpell(StrikingSpell.SpellUser, new Spell(OpeningActionPath)), ListTarget[0]);
                }

                Stage = Stages.WaitForShield;
            }

            if (Stage == Stages.WaitForShield)
            {
                if (ShieldCast != null && !ShieldCast.IsComplete)
                {
                    return;
                }

                if (OpeningAction != null && !OpeningAction.IsComplete)
                {
                    OpeningAction.PlayStages();
                    if (!OpeningAction.IsComplete)
                    {
                        return;
                    }
                }

                Stage = Stages.MakeStrikes;
            }

            while (Stage == Stages.MakeStrikes)
            {
                if (NextStrikeIndex == SpellCastContext.ListStrike.Count)
                {
                    if (Group != null)
                    {
                        Group.Finish();
                    }

                    Stage = Stages.ApplyEffects;
                }
                else if (!PlayStrike(SpellCastContext.ListStrike[NextStrikeIndex]))
                {
                    return;
                }
            }

            if (Stage == Stages.ApplyEffects)
            {
                if (StrikingSpell.SpellUser.CurrentHP <= 0)
                {
                    // A reaction to its Strikes brought it down: it doesn't finish the spell.
                    IsComplete = true;
                    return;
                }

                if (IsCast)
                {
                    StrikingSpell.ApplyEffects(Fight, ListTarget, Natural, SpellCastContext, ListResult, ListStartedSequence);
                }
                else
                {
                    StrikingSpell.ApplyStrikeResults(Fight, SpellCastContext, ListResult, ListStartedSequence);
                }

                Stage = Stages.WaitForEffects;
            }

            if (Stage == Stages.WaitForEffects)
            {
                foreach (EncounterSequence StartedSequence in ListStartedSequence)
                {
                    if (!StartedSequence.IsComplete)
                    {
                        return;
                    }
                }

                NoteStrikePair();
                Stage = Stages.ChooseChainedCreature;
            }

            if (Stage == Stages.ChooseChainedCreature)
            {
                if (TargetChoice == null)
                {
                    TargetChoice = ChooseChainedCreature();
                }

                if (!TargetChoice.Answered)
                {
                    return;
                }

                StartChainedDelivery(TargetChoice.ChosenTarget);
                Stage = Stages.WaitForChain;
            }

            IsComplete = ChainedDelivery == null || ChainedDelivery.IsComplete;
        }

        // The spell goes on from a creature it brought down to another one near it, which its user chooses.
        private SpellTargetChoice ChooseChainedCreature()
        {
            List<PlayerCharacter> ListNearCreature = new List<PlayerCharacter>();
            SpellStrikeDelivery Delivery = SpellCastContext.StrikeDelivery;
            if (Delivery.ChainFeet > 0 && ListResult.Count > 0 && ListResult[0].StruckCreature.CurrentHP <= 0)
            {
                PlayerCharacter FallenCreature = ListResult[0].StruckCreature;
                List<PlayerCharacter> ListAffectedCreature = StrikingSpell.GetAffectedCreatures(Fight, ListTarget, SpellCastContext);
                foreach (PlayerCharacter Combatant in Fight.Bodies)
                {
                    if (Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(StrikingSpell.SpellUser, Combatant) && !ListAffectedCreature.Contains(Combatant)
                        && OverworldEncounter.IsWithinRange(FallenCreature, Combatant, Delivery.ChainFeet))
                    {
                        ListNearCreature.Add(Combatant);
                    }
                }
            }

            SpellTargetChoice ChainChoice = new SpellTargetChoice(StrikingSpell.SpellUser, StrikingSpell.CastSpell.Name + ": choose the creature it goes on to", ListNearCreature);
            if (ListNearCreature.Count == 0)
            {
                ChainChoice.Answer(null);
                return ChainChoice;
            }

            if (ListNearCreature.Count == 1)
            {
                ChainChoice.Answer(ListNearCreature[0]);
                return ChainChoice;
            }

            return Fight.AskTarget(ChainChoice);
        }

        private void StartChainedDelivery(PlayerCharacter ChainedCreature)
        {
            if (ChainedCreature == null)
            {
                return;
            }

            List<SpellStrikeResult> ListChainedResult = new List<SpellStrikeResult>();
            ListChainedResult.Add(new SpellStrikeResult(ListResult[0], ChainedCreature));
            ChainedDelivery = StrikingSpell.DeliverOnward(Fight, ListChainedResult, SpellCastContext.CastRank, SpellCastContext.ActionsSpent);
        }

        // Strikes that go together against one creature count as a pair for what the feats of the spell user add to one, as a blow that stuns.
        private void NoteStrikePair()
        {
            if (Group == null || ListResult.Count < 2)
            {
                return;
            }

            PlayerCharacter PairTarget = ListResult[0].StruckCreature;
            int HitDamage = 0;
            int HitCount = 0;
            bool HasCriticalHit = false;
            foreach (SpellStrikeResult MadeStrikeResult in ListResult)
            {
                if (MadeStrikeResult.StruckCreature != PairTarget)
                {
                    return;
                }

                if (MadeStrikeResult.Context.Roll.Hit)
                {
                    HitCount++;
                    HitDamage += MadeStrikeResult.Context.Roll.DamageDealt;
                    HasCriticalHit = HasCriticalHit || MadeStrikeResult.Context.Roll.Critical;
                }
            }

            if (HitCount > 0)
            {
                Fight.ActivateStrikePairSkills(StrikingSpell.SpellUser, PairTarget, PairTarget, HitDamage, HitCount, HasCriticalHit, StrikingSpell.CastSpell.RelativePath,
                    ListResult[0].Context.Attack);
            }
        }

        // Plays the next Strike. False while it waits for the choice of its target or for the Strike to be over, and once the spell failed for lack of a creature to strike.
        private bool PlayStrike(SpellStrikeRules StrikeRules)
        {
            if (StartedStrike == null)
            {
                if (StrikeRules.NeedsPreviousHit && !HasLastStrikeHit)
                {
                    return SkipStrike(StrikeRules);
                }

                if (TargetChoice == null)
                {
                    if (Group != null)
                    {
                        StrikeRules.FlyingWeapon = Group.GetFlyingWeapon();
                    }

                    TargetChoice = ChooseTarget(StrikeRules);
                }

                if (!TargetChoice.Answered)
                {
                    return false;
                }

                PlayerCharacter StrikeTarget = TargetChoice.ChosenTarget;
                TargetChoice = null;
                if (StrikeTarget != null)
                {
                    StartStrike(StrikeRules, StrikeTarget);
                }

                if (StartedStrike == null)
                {
                    // The Strike can't be made against this creature, but the next ones may still be.
                    return (StrikeTarget != null && StrikeRules.StrikesEveryTarget()) || SkipStrike(StrikeRules);
                }
            }

            if (!StartedStrike.IsComplete)
            {
                return false;
            }

            ReleaseJoinedWeapon();
            HasLastStrikeHit = !StartedStrike.IsLost() && StartedStrike.Context.Roll.Hit;
            if (StartedStrike.IsLost())
            {
                // A Strike lost before its roll, as to a flat check, struck nothing: a spell that ends on a miss ends.
                SpellCastContext.Outcome.EndSpell(StrikeDegree.Failure);
            }
            else
            {
                ListResult.Add(new SpellStrikeResult(StartedStrike.Context, StrikeRules.NeedsDamage));
                if (SpellCastContext.StrikeGroup.SharesAttackRoll)
                {
                    Natural = StartedStrike.Context.NaturalBeforeDefense;
                }
            }

            StartedStrike = null;
            if (!StrikeRules.StrikesEveryTarget())
            {
                NextStrikeIndex++;
            }

            return true;
        }

        // The spell user chooses the creature it strikes. The choice comes back answered when it has at most one to choose from.
        private SpellTargetChoice ChooseTarget(SpellStrikeRules StrikeRules)
        {
            if (StrikeRules.StrikesEveryTarget())
            {
                SpellTargetChoice NextTarget = new SpellTargetChoice(StrikingSpell.SpellUser, string.Empty, new List<PlayerCharacter>());
                NextTarget.Answer(TakeNextTarget(StrikeRules));
                return NextTarget;
            }

            List<PlayerCharacter> ListStrikeTarget = SpellStrikeTargets.GetTargets(StrikingSpell, SpellCastContext, StrikeRules, GetCastTarget(), ListStruckCreature);
            SpellStrikeTargets.PutWeakestFirst(ListStrikeTarget);
            SpellTargetChoice StrikeTargetChoice = new SpellTargetChoice(StrikingSpell.SpellUser, StrikingSpell.CastSpell.Name + ": choose the creature you Strike", ListStrikeTarget);
            if (ListStrikeTarget.Count == 0)
            {
                StrikeTargetChoice.Answer(null);
                return StrikeTargetChoice;
            }

            if (ListStrikeTarget.Count == 1)
            {
                StrikeTargetChoice.Answer(ListStrikeTarget[0]);
                return StrikeTargetChoice;
            }

            return Fight.AskTarget(StrikeTargetChoice);
        }

        // The next of the creatures a Strike made against each of several reaches, from the nearest. Null once they are all struck.
        private PlayerCharacter TakeNextTarget(SpellStrikeRules StrikeRules)
        {
            if (PendingTarget == null)
            {
                List<PlayerCharacter> ListReachedCreature = SpellStrikeTargets.GetTargets(StrikingSpell, SpellCastContext, StrikeRules, GetCastTarget(), ListStruckCreature);
                SpellStrikeTargets.PutNearestFirst(StrikingSpell.SpellUser, ListReachedCreature);
                PendingTarget = new Queue<PlayerCharacter>(ListReachedCreature);
                SharedAttack = StrikeRules.GetAttack(StrikingSpell.SpellUser, SpellCastContext.LastingSpell);
            }

            while (PendingTarget.Count > 0)
            {
                PlayerCharacter NextCreature = PendingTarget.Dequeue();
                if (NextCreature.CurrentHP > 0)
                {
                    return NextCreature;
                }
            }

            return null;
        }

        private void StartStrike(SpellStrikeRules StrikeRules, PlayerCharacter StrikeTarget)
        {
            ListStruckCreature.Add(StrikeTarget);
            Weapon StrikeAttack = SharedAttack;
            if (StrikeAttack == null)
            {
                StrikeAttack = StrikeRules.GetAttack(StrikingSpell.SpellUser, SpellCastContext.LastingSpell);
            }

            PlaceFreeHand(StrikeRules, StrikeAttack);
            SpellStrike MadeStrike = new SpellStrike(SpellCastContext, StrikeRules, Group, ListCombinedHit);
            if (ListResult.Count > 0)
            {
                MadeStrike.PreviousStrike = ListResult[ListResult.Count - 1].Context;
            }

            StartedStrike = Fight.Strikes.StartSpellStrike(StrikingSpell.SpellUser, StrikeTarget, StrikeAttack, Natural, MadeStrike);
            if (StartedStrike == null)
            {
                ReleaseJoinedWeapon();
            }
            else if (Group != null)
            {
                Group.Count(StartedStrike);
            }

            if (!SpellCastContext.StrikeGroup.SharesAttackRoll)
            {
                Natural = RandomHelper.Next(20) + 1;
            }
        }

        // The other hand of the spell user lets go of its weapon to stay free, or takes hold of it for the Strike.
        private void PlaceFreeHand(SpellStrikeRules StrikeRules, Weapon StrikeAttack)
        {
            if (StrikeRules.Grip == SpellStrikeRules.Grips.KeepsHandFree)
            {
                WeaponGrip.FreeHand(StrikingSpell.SpellUser);
            }
            else if (StrikeRules.Grip == SpellStrikeRules.Grips.FreeHandJoins)
            {
                JoinedWeapon = StrikeAttack;
                WeaponGrip.JoinFreeHand(StrikingSpell.SpellUser, JoinedWeapon);
            }
        }

        private void ReleaseJoinedWeapon()
        {
            if (JoinedWeapon != null)
            {
                WeaponGrip.ReleaseJoinedHand(StrikingSpell.SpellUser, JoinedWeapon);
                JoinedWeapon = null;
            }
        }

        // The Strike isn't made, or was made against all it reaches. A spell that needs it in its area fails when it struck nothing.
        private bool SkipStrike(SpellStrikeRules StrikeRules)
        {
            NextStrikeIndex++;
            PendingTarget = null;
            SharedAttack = null;
            bool HasStruckAll = StrikeRules.StrikesEveryTarget() && ListStruckCreature.Count > 0;
            if (StrikeRules.TargetMustBeInArea && !HasStruckAll)
            {
                Fight.Report(new CombatLogLine().AddCombatant(StrikingSpell.SpellUser).AddText("'s ").AddAction(StrikingSpell.CastSpell.Name).AddText(" fails: it struck no creature in its area."));
                IsComplete = true;
                return false;
            }

            return true;
        }

        private PlayerCharacter GetCastTarget()
        {
            if (ListTarget.Count == 0)
            {
                return null;
            }

            return ListTarget[0];
        }
    }
}
