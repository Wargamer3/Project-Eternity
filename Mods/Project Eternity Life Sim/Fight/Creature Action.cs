using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An action a creature takes, as what answers it sees it (EncounterActionStart): what it is, its name, its traits, the foes it acts against, and whether it is an attack.
    /// Its start can make the creature waste it.
    /// </summary>
    public sealed class CreatureAction
    {
        // WeaponInHand: an Interact that takes a weapon in hand, drawn or picked up. Other: any other action, told apart by its traits.
        public enum Kinds : byte { Other, Strike, Spell, WeaponInHand }

        // Part: made as part of the action in progress, as a Strike of an activity or a Stride a spell gives. Reaction: made with a reaction.
        public enum Scopes : byte { Whole, Part, Reaction }

        public const string MoveTrait = "Move";
        private const string AttackTrait = "Attack";
        private const string ConcentrateTrait = "Concentrate";
        private const string ManipulateTrait = "Manipulate";

        public readonly PlayerCharacter ActingCreature;
        public readonly Kinds Kind;
        public readonly Scopes Scope;
        public readonly string Name;
        public readonly List<string> ListTraitPath;
        public readonly List<PlayerCharacter> ListFoe;
        public readonly bool IsAttack;
        // The weapon a weapon action is taken on, as the one it draws. Null for another action.
        public readonly EncounterWeaponTarget WeaponTarget;
        // Every creature can take it, as a Strike, a Stride or a skill action the fight offers to all.
        public readonly bool IsCommon;
        // Taken during the turn of the creature, unlike a reaction, or a Stride an ally gives it.
        public bool IsOnOwnTurn;
        // It is the first thing against a foe of the whole action it belongs to: an activity counts as one hostile action, whatever its Strikes.
        public bool BeginsHostility;
        public bool IsWasted;
        // The foes it was taken against, itself or through its parts so far, and those the earlier parts of its activity were taken against as it started.
        private readonly List<PlayerCharacter> ListReachedFoe;
        private readonly List<PlayerCharacter> ListEarlierFoe;
        // The action it is a part of, or itself.
        private CreatureAction WholeAction;
        // The status penalty a spell gives to every check and DC of this one use of the action.
        private int StatusPenalty;

        public CreatureAction(PlayerCharacter ActingCreature, Kinds Kind, Scopes Scope, string Name, IReadOnlyList<string> ListTraitPath, List<PlayerCharacter> ListFoe, bool IsAttack)
            : this(ActingCreature, Kind, Scope, Name, ListTraitPath, ListFoe, IsAttack, null, Kind != Kinds.Spell && IsOfferedToAll(ActingCreature, Name))
        {
        }

        private CreatureAction(PlayerCharacter ActingCreature, Kinds Kind, Scopes Scope, string Name, IReadOnlyList<string> ListTraitPath, List<PlayerCharacter> ListFoe, bool IsAttack,
            EncounterWeaponTarget WeaponTarget, bool IsCommon)
        {
            WholeAction = this;
            ListReachedFoe = new List<PlayerCharacter>();
            ListEarlierFoe = new List<PlayerCharacter>();
            this.IsCommon = IsCommon;
            this.ActingCreature = ActingCreature;
            this.Kind = Kind;
            this.Scope = Scope;
            this.Name = Name;
            this.ListTraitPath = new List<string>(ListTraitPath);
            this.ListFoe = ListFoe;
            this.IsAttack = IsAttack;
            this.WeaponTarget = WeaponTarget;
            OverworldEncounter Encounter = ActingCreature.Combat.CombatEncounter;
            IsOnOwnTurn = Encounter != null && Encounter.Fight.Acting == ActingCreature;
        }

        // An action with the name and the traits of a capability, against one creature or none. One that makes Strikes isn't an attack itself: each of its Strikes is.
        public CreatureAction(Skirmish Fight, PlayerCharacter ActingCreature, Kinds Kind, Scopes Scope, CharacterCapability Capability, PlayerCharacter Target)
            : this(ActingCreature, Kind, Scope, Capability.Name, Capability.ListTraitsRelativePath, CreateFoes(Fight, ActingCreature, Target),
                SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, AttackTrait), null, IsOfferedToAll(ActingCreature, Capability.Name))
        {
        }

        // A Strike with the attack, at a creature, or at an object or an empty space when the target is null.
        public static CreatureAction CreateStrike(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, Scopes Scope)
        {
            List<string> ListStrikeTrait = new List<string>(Attack.ListTraitsRelativePath);
            ListStrikeTrait.Add(AttackTrait);
            return new CreatureAction(Attacker, Kinds.Strike, Scope, Attack.Name, ListStrikeTrait, CreateFoes(Fight, Attacker, Target), true, null, true);
        }

        // A Stride, or another move that no capability describes.
        public static CreatureAction CreateMove(PlayerCharacter Mover, string Name, Scopes Scope)
        {
            return new CreatureAction(Mover, Kinds.Other, Scope, Name, new List<string>() { MoveTrait }, new List<PlayerCharacter>(), false, null, true);
        }

        // An action that only takes thought, as one that Sustains or Dismisses a spell.
        public static CreatureAction CreateConcentration(PlayerCharacter ActingCreature, string Name)
        {
            return new CreatureAction(ActingCreature, Kinds.Other, Scopes.Whole, Name, new List<string>() { ConcentrateTrait }, new List<PlayerCharacter>(), false, null, true);
        }

        public static CreatureAction CreateShieldRaise(PlayerCharacter ShieldUser)
        {
            return new CreatureAction(ShieldUser, Kinds.Other, Scopes.Whole, "Raise a Shield", new List<string>(), new List<PlayerCharacter>(), false, null, true);
        }

        // An action taken on a weapon, as one that draws it, or as a Disarm against the creature that holds it.
        public static CreatureAction CreateWeaponAction(Skirmish Fight, PlayerCharacter WeaponUser, CharacterCapability Capability, EncounterWeaponAction ActionRules,
            EncounterWeaponTarget WeaponTarget)
        {
            return new CreatureAction(WeaponUser, ActionRules.GetActionKind(), Scopes.Whole, Capability.Name, Capability.ListTraitsRelativePath,
                CreateFoes(Fight, WeaponUser, WeaponTarget.Holder), SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, AttackTrait), WeaponTarget,
                IsOfferedToAll(WeaponUser, Capability.Name));
        }

        // A Grapple won by the hit of an attack that grabs, for an action.
        public static CreatureAction CreateGrab(Skirmish Fight, PlayerCharacter Grabber, PlayerCharacter GrabbedCreature)
        {
            return new CreatureAction(Grabber, Kinds.Other, Scopes.Whole, "Grab", new List<string>() { AttackTrait }, CreateFoes(Fight, Grabber, GrabbedCreature), true);
        }

        // By name: the content describes some of them as spells their capability casts, as a Demoralize.
        private static bool IsOfferedToAll(PlayerCharacter ActingCreature, string ActionName)
        {
            OverworldEncounter Encounter = ActingCreature.Combat.CombatEncounter;
            return Encounter != null && Encounter.OffersToAll(ActionName);
        }

        // The target alone when it is a foe: nobody else answers an action.
        private static List<PlayerCharacter> CreateFoes(Skirmish Fight, PlayerCharacter ActingCreature, PlayerCharacter Target)
        {
            List<PlayerCharacter> ListFoe = new List<PlayerCharacter>();
            if (Target != null && Target != ActingCreature && Fight.Relations.IsHostile(ActingCreature, Target))
            {
                ListFoe.Add(Target);
            }

            return ListFoe;
        }

        // True for an action that gives those who watch it an opening because it takes thought alone: one that needs gestures too gives that of a manipulate action. An action
        // taken as a reaction gives none.
        public bool IsConcentrateOpening()
        {
            return Scope != Scopes.Reaction && HasTrait(ConcentrateTrait) && !HasTrait(ManipulateTrait);
        }

        // Compared by name, as Move for Pathfinder 2e/Traits/Move.
        public bool HasTrait(string TraitPath)
        {
            return SaveEffect.HasTraitName(ListTraitPath, TraitPath);
        }

        // A rule about traits, as the content writes it: a trait the action has, or with a minus sign before it a spell that lacks it, as -Subtle.
        public bool FollowsTraitRule(string TraitRule)
        {
            if (TraitRule.StartsWith('-'))
            {
                return Kind == Kinds.Spell && !HasTrait(TraitRule.Substring(1));
            }

            return HasTrait(TraitRule);
        }

        // Each use counts apart: the worst penalty stays until the creature starts another action.
        public void Penalize(int Penalty)
        {
            StatusPenalty = Math.Max(StatusPenalty, Penalty);
        }

        // A part of an activity has the penalty of the whole.
        public int GetStatusPenalty()
        {
            return Math.Max(StatusPenalty, WholeAction.StatusPenalty);
        }

        // A whole action becomes the one in progress of the creature whose turn it is, which its parts then belong to.
        public void Begin(Skirmish Fight)
        {
            ActingCreature.Combat.LatestAction = this;
            ActingCreature.Combat.ActionHistory.Note(this);
            if (Fight.Acting == ActingCreature)
            {
                if (Scope == Scopes.Whole)
                {
                    ActingCreature.Combat.ActionInProgress = this;
                    ActingCreature.Combat.ListTurnAction.Add(NamedAction.CreateFrom(this));
                    if (ActingCreature.Combat.Locked != null)
                    {
                        ActingCreature.Combat.Locked.NoteAction();
                    }
                }
                else if (Scope == Scopes.Part && ActingCreature.Combat.ActionInProgress != null)
                {
                    WholeAction = ActingCreature.Combat.ActionInProgress;
                }
            }

            ListEarlierFoe.AddRange(WholeAction.ListReachedFoe);
            WholeAction.ListReachedFoe.AddRange(ListFoe);
            BeginsHostility = ListFoe.Count > 0 && ListEarlierFoe.Count == 0;
        }

        // True when it is the first hostile thing its activity does against any of the creatures.
        public bool BeginsHostilityAgainst(List<PlayerCharacter> ListCreature)
        {
            foreach (PlayerCharacter EarlierFoe in ListEarlierFoe)
            {
                if (ListCreature.Contains(EarlierFoe))
                {
                    return false;
                }
            }

            foreach (PlayerCharacter ReachedFoe in ListFoe)
            {
                if (ListCreature.Contains(ReachedFoe))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
