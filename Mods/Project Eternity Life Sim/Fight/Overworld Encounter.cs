using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class OverworldSpellTargeting
    {
        private enum TargetIntent { None, Hostile, Allied, }

        public static List<PlayerCharacter> TargetOptions(PlayerCharacter Caster, SpellCard Card, IEnumerable<PlayerCharacter> Bodies, CombatRelations Relations)
        {
            if (Caster == null)
            {
                throw new ArgumentNullException(nameof(Caster));
            }

            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }

            if (Bodies == null)
            {
                throw new ArgumentNullException(nameof(Bodies));
            }

            StrikeRoll Probe = ProbeSpell(Caster, Card);
            TargetIntent Intent = IntentOf(Probe, Card);
            if (Intent == TargetIntent.None)
            {
                return new List<PlayerCharacter> { null };
            }

            float RangeFeet = EffectiveRangeFeet(Card, Probe);
            List<PlayerCharacter> ListOptions = new List<PlayerCharacter>();
            foreach (PlayerCharacter ActiveBody in Bodies)
            {
                if (ActiveBody == null || (ActiveBody.CurrentHP <= 0 && !CanTargetAtZeroHP(ActiveBody, Probe)))
                {
                    continue;
                }

                bool ValidRelationship;
                if (Intent == TargetIntent.Hostile)
                {
                    ValidRelationship = Relations != null && Relations.IsHostile(Caster, ActiveBody);
                }
                else
                {
                    ValidRelationship = ActiveBody == Caster || (Relations != null && Relations.IsAlliedForSupport(Caster, ActiveBody));
                }
                if (!ValidRelationship)
                {
                    continue;
                }

                float Distance = Vector3.Distance(Caster.Position, ActiveBody.Position);
                if (RangeFeet > 0f && Distance > PracticeMath.ToUnits(RangeFeet))
                {
                    continue;
                }

                ListOptions.Add(ActiveBody);
            }

            return ListOptions;
        }

        public static bool IsValidRelationship(PlayerCharacter Caster, SpellCard Card, PlayerCharacter Target, CombatRelations Relations)
        {
            if (Caster == null)
            {
                throw new ArgumentNullException(nameof(Caster));
            }

            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }

            return IsValidRelationship(Caster, Card, Target, Relations, ProbeSpell(Caster, Card));
        }

        internal static bool CanTargetAtZeroHP(PlayerCharacter Target, StrikeRoll Probe)
        {
            if (Target == null || Probe == null || Target.Combat.Dead || Target.CurrentHP > 0)
            {
                return false;
            }

            return (Probe.HealAmount > 0 && (Target.Combat.KnockedOut || Target.Combat.Dying)) || (Probe.ClearDying && Target.Combat.Dying);
        }

        internal static bool IsValidRelationship(PlayerCharacter Caster, SpellCard Card, PlayerCharacter Target, CombatRelations Relations, StrikeRoll Probe)
        {
            if (Caster == null)
            {
                throw new ArgumentNullException(nameof(Caster));
            }

            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }

            if (Probe == null)
            {
                throw new ArgumentNullException(nameof(Probe));
            }

            return IsValidRelationship(Caster, Card, Target, Probe, Relations != null && Target != null && Relations.IsHostile(Caster, Target), Target == Caster || Relations != null && Target != null
                && Relations.IsAlliedForSupport(Caster, Target));
        }

        internal static bool IsValidRelationship(PlayerCharacter Caster, SpellCard Card, PlayerCharacter Target, StrikeRoll Probe, bool IsHostile, bool IsAllied)
        {
            TargetIntent Intent = IntentOf(Probe, Card);
            if (Intent == TargetIntent.None)
            {
                return Target == null;
            }

            if (Target == null)
            {
                return false;
            }

            if (Intent == TargetIntent.Hostile)
            {
                return IsHostile;
            }

            return IsAllied;
        }

        private static TargetIntent IntentOf(StrikeRoll Probe, SpellCard Card)
        {
            if (Probe.IsSpellAttack || !string.IsNullOrEmpty(Probe.Save) || Probe.Automatic)
            {
                return TargetIntent.Hostile;
            }

            foreach (DamagePacket ActivePacket in Probe.Packets)
            {
                if (ActivePacket.When != "Break")
                {
                    return TargetIntent.Hostile;
                }
            }

            foreach (RollCondition ActiveCondition in Probe.Conditions)
            {
                if (BattleCondition.Harms(ActiveCondition))
                {
                    return TargetIntent.Hostile;
                }
            }

            if (Probe.HealAmount > 0 || Probe.ClearDying || !string.IsNullOrEmpty(Probe.RecoverPersistent) || Probe.GrantArmor > 0 || Probe.GrantHardness > 0 || Probe.GrantItem > 0
                || Probe.GrantImages > 0 || Probe.GrantResistance > 0 || Probe.NextDamage > 0)
            {
                return TargetIntent.Allied;
            }

            foreach (RollCondition ActiveCondition in Probe.Conditions)
            {
                BattleCondition.Ensure(ActiveCondition);
                if (ActiveCondition.Help)
                {
                    return TargetIntent.Allied;
                }
            }

            if (Card.RangeFeet > 0f)
            {
                return TargetIntent.Hostile;
            }

            return TargetIntent.None;
        }

        private static StrikeRoll ProbeSpell(PlayerCharacter Caster, SpellCard Card)
        {
            StrikeRoll Probe = new StrikeRoll();
            Probe.Who = Caster;
            if (Card.Cantrip)
            {
                Probe.SpellRank = PracticeMath.CantripRank(Caster.Level);
            }
            else
            {
                Probe.SpellRank = Card.BaseRank;
            }
            Probe.Trigger = "Cast";
            List<Trait> ListSelectedTraits;

            if (Card.Spell == null)
            {
                ListSelectedTraits = null;
            }
            else
            {
                ListSelectedTraits = new List<Trait>
                {
                    Card.Spell
                };
            }

            FightRoll.RunTraits(ListSelectedTraits, Probe);
            return Probe;
        }

        private static float EffectiveRangeFeet(SpellCard Card, StrikeRoll Probe)
        {
            float RangeFeet = Card.RangeFeet;
            if (Probe.IsSpellAttack)
            {
                float SpellAttackRange;
                if (Probe.RangeFeet <= 0f)
                {
                    SpellAttackRange = 30f;
                }
                else
                {
                    SpellAttackRange = Probe.RangeFeet;
                }
                if (RangeFeet <= 0f || SpellAttackRange < RangeFeet)
                {
                    RangeFeet = SpellAttackRange;
                }
            }

            return RangeFeet;
        }
    }

    public sealed class OverworldEncounter
    {
        private readonly Dictionary<PlayerCharacter, AIObjective> ObjectivesByCharacter;
        private bool Ended;

        public readonly MapInfo Area;
        public readonly Skirmish Fight;

        public OverworldEncounter(MapInfo Area, IList<PlayerCharacter> Participants, CombatRelations Relations)
        {
            ObjectivesByCharacter = new Dictionary<PlayerCharacter, AIObjective>();
            if (Participants == null)
            {
                throw new ArgumentNullException(nameof(Participants));
            }

            HashSet<PlayerCharacter> UniqueParticipants = new HashSet<PlayerCharacter>();
            foreach (PlayerCharacter ActiveCharacter in Participants)
            {
                if (ActiveCharacter == null || !UniqueParticipants.Add(ActiveCharacter) || ActiveCharacter.Combat.CombatEncounter != null)
                {
                    throw new ArgumentException("Encounter participants must be distinct characters not already in an encounter.", nameof(Participants));
                }
            }

            this.Area = Area;
            Fight = new Skirmish(Relations);
            int[] ArrayRolls = new int[Participants.Count];
            for (int P = 0; P < Participants.Count; P++)
            {
                PlayerCharacter ActiveCharacter = Participants[P];
                Fight.Add(ActiveCharacter);
                if (ActiveCharacter.AI.AIProfile == null)
                {
                    DefaultAI.ApplyDefaults(ActiveCharacter);
                }

                AIObjective Objective = new AIObjective { GoalName = "Fight", IsFight = true, HasFixedPlan = true };
                ActiveCharacter.Combat.CombatEncounter = this;
                ActiveCharacter.AI.TurnBased = true;
                ActiveCharacter.Orders.PushShortTerm(Objective);
                ObjectivesByCharacter.Add(ActiveCharacter, Objective);
                ArrayRolls[P] = RandomHelper.Next(20) + 1;
            }

            Fight.Begin(ArrayRolls);
            for (int O = 0; O < Fight.Order.Count; O++)
            {
                PlayerCharacter Candidate = Fight.Order[O];
                if (Candidate != null && !Candidate.AI.AIControlled && Candidate.SharedMapContex != null && Candidate.SharedMapContex.User != null && Candidate.SharedMapContex.User.Session != null
                    && Candidate.SharedMapContex.User.ActionHolder != null && Candidate.CurrentHP > 0)
                {
                    Fight.OfferOpening(Candidate);
                    break;
                }
            }
        }

        public bool HasHostilePair()
        {
            if (Fight.Active == null)
            {
                return false;
            }

            for (int B = 0; B < Fight.Bodies.Count; B++)
            {
                for (int J = B + 1; J < Fight.Bodies.Count; J++)
                {
                    PlayerCharacter First = Fight.Bodies[B];
                    PlayerCharacter Second = Fight.Bodies[J];
                    if (First.CurrentHP > 0 && Second.CurrentHP > 0 && Fight.Relations.IsHostile(First, Second))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool IsMoving(PlayerCharacter Character)
        {
            return Character != null && ObjectivesByCharacter.TryGetValue(Character, out AIObjective Objective) && Objective.ListRemainingStep.Count > 0
                && Objective.ListRemainingStep[0] is FollowPath;
        }

        internal AIObjective ObjectiveFor(PlayerCharacter Character)
        {
            if (ObjectivesByCharacter.TryGetValue(Character, out AIObjective Objective))
            {
                return Objective;
            }
            else
            {
                return null;
            }
        }

        private bool CanAct(PlayerCharacter Character)
        {
            return !Ended && Character != null && Character.Combat.CombatEncounter == this && Character == Fight.Active && Character.CurrentHP > 0 && !IsMoving(Character)
                && Character.Orders.TopObjective() == ObjectiveFor(Character);
        }

        public bool TryStride(PlayerCharacter Character, Vector3 Destination)
        {
            if (!CanAct(Character) || Character.Combat.ActionsLeft < 1 || Character.SharedMapContex == null || Character.SharedMapContex.CurrentMapInfo != Area)
            {
                Fight.LastResult = "Cannot stride now.";
                return false;
            }

            List<AutomatedAction> ListSteps = LifePlan.GoTo(Character, Area, Destination);
            ListSteps = WithinStride(Character, ListSteps, Area, PracticeMath.StrideUnits(Character));
            if (ListSteps.Count == 0)
            {
                Fight.LastResult = "Destination is outside this Stride.";
                return false;
            }

            AIObjective Objective = ObjectivesByCharacter[Character];
            Objective.ListRemainingStep = ListSteps;
            Character.Orders.ListCurrentAIObjectiveStep = ListSteps;
            ListSteps[0].OnStarted();
            Character.Combat.ActionsLeft--;
            Fight.LastResult = Character.Name + " strides.";
            return true;
        }

        public bool TryStrike(PlayerCharacter Character)
        {
            if (Character == null)
            {
                Fight.LastResult = "Cannot Strike now.";
                return false;
            }

            return TryStrike(Character, Fight.NearestHostile(Character));
        }

        public bool TryStrike(PlayerCharacter Character, PlayerCharacter Target)
        {
            if (!CanAct(Character) || Character.Combat.ActionsLeft < 1)
            {
                Fight.LastResult = "Cannot Strike now.";
                return false;
            }

            if (Target == null || !Fight.Bodies.Contains(Target) || Target.CurrentHP <= 0 || !Fight.Relations.IsHostile(Character, Target))
            {
                Fight.LastResult = "No hostile target.";
                return false;
            }

            Weapon Attack = Character.Combat.CurrentWeapon();
            if (Attack == null)
            {
                Fight.LastResult = "No weapon equipped.";
                return false;
            }

            int ActionsBefore = Character.Combat.ActionsLeft;
            Fight.Strikes.Make(Character, Target, Attack, RandomHelper.Next(20) + 1, 0);
            return Character.Combat.ActionsLeft < ActionsBefore;
        }

        public bool TryRaiseShield(PlayerCharacter Character)
        {
            if (!CanAct(Character) || Character.Combat.ActionsLeft < 1)
            {
                Fight.LastResult = "Cannot Raise a Shield now.";
                return false;
            }

            int Before = Character.Combat.ActionsLeft;
            Fight.RaiseShield(Character);
            return Character.Combat.ActionsLeft < Before;
        }

        public bool TryCastSpell(PlayerCharacter Character, SpellCard Card, PlayerCharacter Target)
        {
            if (!CanAct(Character) || Card == null || !Character.Combat.CombatSpellLoadout.Contains(Card) || Card.Spell == null)
            {
                Fight.LastResult = "Cannot cast that spell now.";
                return false;
            }

            StrikeRoll TargetProbe;
            if (Target == null)
            {
                TargetProbe = null;
            }
            else
            {
                int SelectedSpellRank;

                if (Card.Cantrip)
                {
                    SelectedSpellRank = PracticeMath.CantripRank(Character.Level);
                }
                else
                {
                    SelectedSpellRank = Card.BaseRank;
                }

                TargetProbe = ProbeSpell(Character, Card, SelectedSpellRank, Target);
            }
            if (Target != null && (!Fight.Bodies.Contains(Target) || (Target.CurrentHP <= 0 && !OverworldSpellTargeting.CanTargetAtZeroHP(Target, TargetProbe))))
            {
                Fight.LastResult = "Invalid spell target.";
                return false;
            }

            bool ValidRelationship;
            if (Target == null)
            {
                ValidRelationship = OverworldSpellTargeting.IsValidRelationship(Character, Card, Target, Fight.Relations);
            }
            else
            {
                ValidRelationship = OverworldSpellTargeting.IsValidRelationship(Character, Card, Target, Fight.Relations, TargetProbe);
            }
            if (!ValidRelationship)
            {
                Fight.LastResult = "Invalid spell target.";
                return false;
            }

            if (Character.Combat.ActionsLeft < Card.Actions)
            {
                Fight.LastResult = "No actions left.";
                return false;
            }

            int SpellRank;
            if (Card.Cantrip)
            {
                SpellRank = PracticeMath.CantripRank(Character.Level);
            }
            else
            {
                SpellRank = Card.BaseRank;
            }
            if (!Card.Cantrip && (SpellRank < 0 || SpellRank >= Character.Combat.Slots.Length || Character.Combat.Slots[SpellRank] <= 0))
            {
                Fight.LastResult = "No slot.";
                return false;
            }

            int ActionsBefore = Character.Combat.ActionsLeft;
            int SlotsBefore;
            if (Card.Cantrip)
            {
                SlotsBefore = 0;
            }
            else
            {
                SlotsBefore = Character.Combat.Slots[SpellRank];
            }
            Fight.Spells.Cast(Character, Card, Target, RandomHelper.Next(20) + 1, Card.BaseRank, 6);
            return Character.Combat.ActionsLeft < ActionsBefore && (Card.Cantrip || Character.Combat.Slots[SpellRank] < SlotsBefore);
        }

        public void EndTurn(PlayerCharacter Character)
        {
            if (!Ended && Character == Fight.Active && !IsMoving(Character))
            {
                Fight.EndTurn();
            }
        }

        public void Update(GameTime gameTime)
        {
            PlayerCharacter Active = Fight.Active;
            if (Ended || Active == null)
            {
                return;
            }

            if (Active.CurrentHP <= 0)
            {
                CancelPlan(Active);
                Fight.EndTurn();
                return;
            }

            AIObjective Objective = ObjectivesByCharacter[Active];
            if (Active.Orders.TopObjective() != Objective)
            {
                CancelPlan(Active);
                Fight.EndTurn();
                return;
            }

            if (IsMoving(Active))
            {
                Active.Orders.AdvanceObjectiveSteps(Objective, gameTime);
                return;
            }

            if (!Active.AI.AIControlled && Active.SharedMapContex != null && Active.SharedMapContex.User != null && Active.SharedMapContex.User.Session != null
                && Active.SharedMapContex.User.ActionHolder != null)
            {
                return;
            }

            if (Active.Combat.ActionsLeft <= 0)
            {
                Fight.EndTurn();
                return;
            }

            AIBehavior Chosen = Active.AISelection.PickAICombatBehavior();
            if (Chosen == null)
            {
                Fight.LastResult = Active.Name + " has no eligible combat behavior.";
                Fight.EndTurn();
                return;
            }

            Objective.ChosenBehavior = Chosen;
            Objective.ListRemainingStep = Chosen.GetAIExecutionPlan(Active.SharedMapContex.RootMapContainer);
            Active.Orders.ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
            if (Objective.ListRemainingStep.Count == 0)
            {
                Active.Logs.AddLog("Could not plan selected combat behavior " + Chosen.BehaviorName + ".");
                Fight.EndTurn();
                return;
            }

            Objective.ListRemainingStep[0].OnStarted();
            Active.Orders.AdvanceObjectiveSteps(Objective, gameTime);
            if (Active == Fight.Active && Active.Combat.ActionsLeft <= 0 && !IsMoving(Active))
            {
                Fight.EndTurn();
            }
        }

        private bool TryChooseAICombatSpell(PlayerCharacter Caster, PlayerCharacter NearestHostile, bool WeaponInRange, float WeaponRangeFeet, out SpellCard ChosenSpell,
            out PlayerCharacter ChosenTarget)
        {
            ChosenSpell = null;
            ChosenTarget = null;
            float BestValue = 0f;
            CombatTaste Taste = FightStand.TasteOf(Caster);
            CombatSpellUtility Utility = new CombatSpellUtility(Fight);

            foreach (SpellCard ActiveCard in Caster.Combat.CombatSpellLoadout)
            {
                if (ActiveCard == null || ActiveCard.Spell == null || Caster.Combat.ActionsLeft < ActiveCard.Actions)
                {
                    continue;
                }

                int SpellRank;
                if (ActiveCard.Cantrip)
                {
                    SpellRank = PracticeMath.CantripRank(Caster.Level);
                }
                else
                {
                    SpellRank = ActiveCard.BaseRank;
                }
                if (!ActiveCard.Cantrip && (SpellRank < 0 || SpellRank >= Caster.Combat.Slots.Length || Caster.Combat.Slots[SpellRank] <= 0))
                {
                    continue;
                }

                foreach (PlayerCharacter ActiveTarget in Fight.Bodies)
                {
                    if (ActiveTarget == null)
                    {
                        continue;
                    }

                    bool Hostile = Fight.Relations.IsHostile(Caster, ActiveTarget);
                    bool Allied = !Hostile && (ActiveTarget == Caster || Fight.Relations.IsAlliedForSupport(Caster, ActiveTarget));
                    StrikeRoll Probe = ProbeSpell(Caster, ActiveCard, SpellRank, ActiveTarget);
                    if (ActiveTarget.CurrentHP <= 0 && !OverworldSpellTargeting.CanTargetAtZeroHP(ActiveTarget, Probe))
                    {
                        continue;
                    }

                    if (!Hostile && !Allied)
                    {
                        continue;
                    }

                    if (!OverworldSpellTargeting.IsValidRelationship(Caster, ActiveCard, ActiveTarget, Fight.Relations, Probe))
                    {
                        continue;
                    }

                    float Value = Utility.ScoreSpellTarget(Caster, ActiveCard, ActiveTarget, Probe, Hostile, Taste, WeaponRangeFeet);
                    if (Value <= 0f)
                    {
                        continue;
                    }

                    float StrikeOpportunity;
                    if (WeaponInRange)
                    {
                        StrikeOpportunity = CombatSpellUtility.StrikeValueForActions(Caster, NearestHostile, ActiveCard.Actions);
                    }
                    else
                    {
                        StrikeOpportunity = 0f;
                    }
                    float RequiredValueAdjustment;

                    if (ActiveCard.Cantrip)
                    {
                        RequiredValueAdjustment = 0.25f;
                    }
                    else
                    {
                        RequiredValueAdjustment = 2f;
                    }

                    float RequiredValue = StrikeOpportunity + (RequiredValueAdjustment);
                    if (Value > RequiredValue && Value > BestValue)
                    {
                        BestValue = Value;
                        ChosenSpell = ActiveCard;
                        ChosenTarget = ActiveTarget;
                    }
                }
            }

            return ChosenSpell != null;
        }

        public List<AutomatedAction> PlanAction(PlayerCharacter Character, OverworldCombatAction Action)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!CanAct(Character) || Character.Combat.ActionsLeft <= 0)
            {
                return ListSteps;
            }

            PlayerCharacter Target = Fight.NearestHostile(Character);
            FightStand.WeaponBand(Character, out float Near, out float Far);
            float RangeFeet = Far / PracticeMath.FeetToMeters;
            bool InRange = Target != null && Character.Combat.CurrentWeapon() != null && Vector3.Distance(Character.Position, Target.Position) <= PracticeMath.ToUnits(RangeFeet);
            SpellCard Spell = null;
            Vector3 Destination = Vector3.Zero;
            switch (Action)
            {
                case OverworldCombatAction.Strike:
                    if (!InRange)
                    {
                        return ListSteps;
                    }

                    break;

                case OverworldCombatAction.CastSpell:
                    if (!TryChooseAICombatSpell(Character, Target, InRange && Character.AISelection.HasEligibleCombatStrike(), RangeFeet, out Spell, out Target))
                    {
                        return ListSteps;
                    }

                    break;

                case OverworldCombatAction.Stride:
                    if (Target == null || InRange)
                    {
                        return ListSteps;
                    }

                    Destination = FightStand.Choose(Character, Target.Position);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(Action));
            }

            ListSteps.Add(new OverworldCombatStep(Character, this, Action, Target, Spell, Destination));
            return ListSteps;
        }

        private static StrikeRoll ProbeSpell(PlayerCharacter Caster, SpellCard Card, int SpellRank, PlayerCharacter Target)
        {
            StrikeRoll Probe = new StrikeRoll();
            Probe.Who = Caster;
            Probe.SpellRank = SpellRank;
            Probe.Trigger = "Cast";
            Probe.TargetTrait = Target.Combat.CreatureTrait;
            FightRoll.RunTraits(new List<Trait> { Card.Spell }, Probe);
            if (Probe.PerAction > 0)
            {
                Probe.AutomaticCount *= Card.Actions;
            }

            return Probe;
        }

        public void End()
        {
            if (Ended)
            {
                return;
            }

            Ended = true;
            foreach (KeyValuePair<PlayerCharacter, AIObjective> ActiveObjective in ObjectivesByCharacter)
            {
                CancelPlan(ActiveObjective.Key);
                ActiveObjective.Key.Orders.EndCombatObjective(ActiveObjective.Value);
            }
        }

        private void CancelPlan(PlayerCharacter Character)
        {
            AIObjective Objective = ObjectivesByCharacter[Character];
            foreach (AutomatedAction ActiveStep in Objective.ListRemainingStep)
            {
                ActiveStep.OnCancel();
            }

            Objective.ListRemainingStep.Clear();
        }

        private static List<AutomatedAction> WithinStride(PlayerCharacter Character, List<AutomatedAction> Steps, MapInfo Area, float MaximumDistance)
        {
            List<AutomatedAction> ListResult = new List<AutomatedAction>();
            float Remaining = MaximumDistance;
            foreach (AutomatedAction ActiveStep in Steps)
            {
                FollowPath Path = ActiveStep as FollowPath;
                if (Path == null)
                {
                    continue;
                }

                List<PathSegment> ListSegments = new List<PathSegment>();
                foreach (PathSegment ActiveSegment in Path.Segments)
                {
                    if (Remaining <= 0.001f || ActiveSegment.Polyline == null || ActiveSegment.Polyline.Count < 2)
                    {
                        break;
                    }

                    PathSegment Clipped = new PathSegment();
                    Clipped.Kind = ActiveSegment.Kind;
                    Clipped.RequiredPose = ActiveSegment.RequiredPose;
                    Clipped.Surface = ActiveSegment.Surface;
                    Clipped.Polyline.Add(ActiveSegment.Polyline[0]);
                    for (int P = 1; P < ActiveSegment.Polyline.Count; P++)
                    {
                        Vector3 From = Clipped.Polyline[Clipped.Polyline.Count - 1];
                        Vector3 To = ActiveSegment.Polyline[P];
                        Vector3 Delta = To - From;
                        float Distance = Delta.Length();
                        if (Distance <= Remaining)
                        {
                            Clipped.Polyline.Add(To);
                            Remaining -= Distance;
                            continue;
                        }

                        if (ActiveSegment.Kind == Traversal.Walk && Distance > 0.001f)
                        {
                            Clipped.Polyline.Add(From + Delta * (Remaining / Distance));
                            Remaining = 0f;
                        }

                        break;
                    }

                    if (Clipped.Polyline.Count > 1)
                    {
                        ListSegments.Add(Clipped);
                    }
                }

                if (ListSegments.Count > 0)
                {
                    ListResult.Add(new FollowPath(Character, ListSegments, Area));
                }

                if (Remaining <= 0.001f)
                {
                    break;
                }
            }

            if (PracticeMath.PathLength(ListResult) > 0.001f)
            {
                return ListResult;
            }
            else
            {
                return new List<AutomatedAction>();
            }
        }
    }

    public sealed class OverworldEncounterManager
    {
        public readonly CombatRelations Relations;
        public OverworldEncounter Current;

        public OverworldEncounterManager()
        {
            Relations = new CombatRelations();
        }


        public void Update(NavMapGameManager MapManager, IEnumerable<MapInfo> Areas, GameTime gameTime)
        {
            if (Current != null)
            {
                if (!Current.HasHostilePair())
                {
                    End(MapManager);
                }
                else
                {
                    Current.Update(gameTime);
                    UpdatePlayerPanels(MapManager);
                    return;
                }
            }

            foreach (MapInfo ActiveArea in Areas)
            {
                if (TryStart(ActiveArea))
                {
                    UpdatePlayerPanels(MapManager);
                    return;
                }
            }
        }

        public bool TryStart(MapInfo Area)
        {
            if (Current != null || Area == null || Area.People == null)
            {
                return false;
            }

            PlayerCharacter Observer = null;
            PlayerCharacter Target = null;
            for (int P = 0; P < Area.People.Count && Observer == null; P++)
            {
                PlayerCharacter ActiveCharacter = Area.People[P];
                if (ActiveCharacter == null || ActiveCharacter.SharedMapContex == null || ActiveCharacter.SharedMapContex.CurrentMapInfo != Area || ActiveCharacter.Combat.HiddenFromBattle
                    || ActiveCharacter.Combat.InPractice || ActiveCharacter.DungeonMind != null || ActiveCharacter.CurrentHP <= 0 || ActiveCharacter.AI.Belief == null)
                {
                    continue;
                }

                foreach (PlayerCharacter ActiveSeenCharacter in ActiveCharacter.AI.Belief.ListVisibleCharacter)
                {
                    if (ActiveSeenCharacter != null && ActiveSeenCharacter.SharedMapContex != null && ActiveSeenCharacter.SharedMapContex.CurrentMapInfo == Area
                        && !ActiveSeenCharacter.Combat.HiddenFromBattle && !ActiveSeenCharacter.Combat.InPractice && ActiveSeenCharacter.DungeonMind == null
                        && Relations.IsHostile(ActiveCharacter, ActiveSeenCharacter))
                    {
                        Observer = ActiveCharacter;
                        Target = ActiveSeenCharacter;
                        break;
                    }
                }
            }

            if (Observer == null)
            {
                return false;
            }

            List<PlayerCharacter> ListParticipants = ParticipantsVisibleTo(Area, Observer, Target);
            if (ListParticipants.Count < 2)
            {
                return false;
            }

            bool HasTurnParticipant = false;
            foreach (PlayerCharacter ActiveParticipant in ListParticipants)
            {
                if (!ActiveParticipant.Combat.SkipTurn && ActiveParticipant.Combat.Owner == null)
                {
                    HasTurnParticipant = true;
                    break;
                }
            }

            if (!HasTurnParticipant)
            {
                return false;
            }

            Current = new OverworldEncounter(Area, ListParticipants, Relations);
            return true;
        }

        private List<PlayerCharacter> ParticipantsVisibleTo(MapInfo Area, PlayerCharacter Observer, PlayerCharacter Target)
        {
            List<PlayerCharacter> ListParticipants = new List<PlayerCharacter>();
            ListParticipants.Add(Observer);
            if (!ListParticipants.Contains(Target))
            {
                ListParticipants.Add(Target);
            }

            bool Added;
            do
            {
                Added = false;
                foreach (PlayerCharacter ActiveCandidate in Area.People)
                {
                    if (ActiveCandidate == null || ListParticipants.Contains(ActiveCandidate) || ActiveCandidate.Combat.HiddenFromBattle || ActiveCandidate.Combat.InPractice || ActiveCandidate.CurrentHP <= 0
                        || ActiveCandidate.DungeonMind != null)
                    {
                        continue;
                    }

                    foreach (PlayerCharacter ActiveParticipant in ListParticipants)
                    {
                        bool Visible = ActiveParticipant.AI.Belief != null && ActiveParticipant.AI.Belief.ListVisibleCharacter.Contains(ActiveCandidate);
                        bool Related = Relations.IsHostile(ActiveParticipant, ActiveCandidate) || Relations.IsAllied(ActiveParticipant, ActiveCandidate);
                        if (Visible && Related)
                        {
                            ListParticipants.Add(ActiveCandidate);
                            Added = true;
                            break;
                        }
                    }
                }
            }
            while (Added);

            return ListParticipants;
        }

        private void UpdatePlayerPanels(NavMapGameManager MapManager)
        {
            PlayerCharacter Active;
            if (Current == null)
            {
                Active = null;
            }
            else
            {
                Active = Current.Fight.Active;
            }
            PlayerOverseer ActiveUser;
            if (Active == null || Active.AI.AIControlled || Active.SharedMapContex == null)
            {
                ActiveUser = null;
            }
            else
            {
                ActiveUser = Active.SharedMapContex.User;
            }
            if (ActiveUser != null && (ActiveUser.Session == null || ActiveUser.ActionHolder == null))
            {
                ActiveUser = null;
            }

            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                if (ActivePlayer == null || ActivePlayer.Session == null || ActivePlayer.ActionHolder == null)
                {
                    continue;
                }

                RemoveStalePanels(ActivePlayer, ActiveUser, Active);
                if (ActivePlayer != ActiveUser || Active == null)
                {
                    continue;
                }

                ActivePlayer.Session.WatchFight(Active);
                bool HasPanel = false;
                foreach (ActionPanel ActivePanel in ActivePlayer.ActionHolder.GetActionPanels())
                {
                    OverworldEncounterPanel EncounterPanel = ActivePanel as OverworldEncounterPanel;
                    if (EncounterPanel != null && EncounterPanel.Encounter == Current && EncounterPanel.Character == Active)
                    {
                        HasPanel = true;
                        break;
                    }
                }

                if (!HasPanel)
                {
                    ActivePlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounter(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active));
                }
            }
        }

        private void RemoveStalePanels(PlayerOverseer User, PlayerOverseer ActiveUser, PlayerCharacter Active)
        {
            List<ActionPanel> ListPanels = User.ActionHolder.GetActionPanels();
            for (int P = ListPanels.Count - 1; P >= 0; P--)
            {
                OverworldEncounterPanel EncounterPanel = ListPanels[P] as OverworldEncounterPanel;
                if (EncounterPanel != null && (User != ActiveUser || EncounterPanel.Encounter != Current || EncounterPanel.Character != Active))
                {
                    User.ActionHolder.Remove(ListPanels[P]);
                }
            }
        }

        private void End(NavMapGameManager MapManager)
        {
            Current.End();
            Current = null;
            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                if (ActivePlayer == null)
                {
                    continue;
                }

                RemoveStalePanels(ActivePlayer, null, null);
                if (ActivePlayer.Session != null && ActivePlayer.Session.Fighting)
                {
                    ActivePlayer.Session.WatchFight(ActivePlayer.Session.Controlled);
                }
            }
        }
    }
}
