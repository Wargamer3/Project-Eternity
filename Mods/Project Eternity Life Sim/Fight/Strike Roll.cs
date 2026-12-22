using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum StrikeDegree { CriticalFailure, Failure, Success, CriticalSuccess, }

    public readonly struct SavingThrowResult
    {
        public readonly StrikeDegree Degree;
        public readonly int DamageDivisor;

        public SavingThrowResult(StrikeDegree Degree, int DamageDivisor)
        {
            this.Degree = Degree;
            this.DamageDivisor = DamageDivisor;
        }
    }

    public struct DamageExpression
    {
        public int Count;
        public int Faces;
        public int Bonus;
    }

    public class DamagePacket
    {
        public int Count;
        public int Faces;
        public int Flat;
        public string Type = "";
        public string When = "Hit";
        // For persistent damage, the degree that attaches it, as a condition's When. Empty for the action's own rule.
        public string PersistentWhen = "";
        public bool Nonlethal;
        public bool Basic;
        public bool IsMagical;
        public RollCondition LinkedCondition;
        // Persistent damage that ends once the creature no longer has a condition of this name, as pain that lasts while the creature stays sickened. Empty for none.
        public string LastsWithCondition = "";
        // The only creatures the damage hurts: those with one of these traits, separated by |, as undead for a weapon infused with vitality. Empty for any creature.
        public string AgainstTraitPaths = "";
        // A persistent damage deals its roll multiplied, then divided, each turn: a basic persistent damage is halved on a success and doubled on a critical failure.
        public int Multiplier = 1;
        public int Divisor = 1;
        // The creature that inflicted a persistent damage, which deals it each turn. Null when no creature did, as an affliction's.
        public PlayerCharacter Source;
    }

    public class RollCondition
    {
        // The misfortune applies to every roll it lists while the condition lasts, instead of ending with the first.
        public bool MisfortuneLasts;
        // Where the creature stood when it got a condition that lasts until it moves, and the map that point is in.
        public Vector3 StartPosition;
        public MapInfo StartFrame;
        public string Name = "";
        public int Value = 1;
        public int Floor;
        public string When = "Hit";
        public string Scope = "Target";
        public string Status = "";
        // The size of the status penalty. 0 for the condition's value.
        public int StatusAmount;
        public string Circumstance = "";
        public int CircumstanceValue;
        public int Actions;
        public string ActionLossOverlap = "";
        public int FlatCheck;
        public int CastCheck;
        // Flat check DC of the creature's own attacks and targeted spells, for a creature that sees poorly, as dazzled or blinded.
        public int SightCheck;
        public int EscapeDifficulty;
        public string Clock = "";
        public int Rounds;
        public string Flag = "";
        public int Speed;
        public bool LosesReaction;
        public bool PreventsActions;
        public bool EndsOnDamage;
        public bool Help;
        public float Weight;
        // The damage types the creature is weak to, by the condition's value, such as fire for a spell's weakness. Empty for none.
        public string WeaknessTypes = "";
        // How many Interact actions end the condition, as rubbing its eyes ends a spell's blindness. 0 when no action ends it.
        public int InteractionsToEnd;
        // The condition lasts as long as the creature has a condition of this name, such as slowed for as long as it's sickened. Empty for none.
        public string LastsWithCondition = "";
        // The creature can't use hostile actions against the creature that gave it the condition.
        public bool NoHostileActionsAgainstSource;
        // The condition's penalties count only for the creature's rolls against the creature that gave it the condition.
        public bool PenaltiesAgainstSourceOnly;
        // The save the creature attempts at the end of each of its turns against the DC, such as Will against a spell's confusion: a success ends the condition,
        // or takes a round off it when the rounds go down, a critical success then ending it. Empty for none.
        public string RecoverySave = "";
        public int RecoveryDifficulty;
        public bool RecoveryReducesRounds;
        // The rank of the incapacitation spell that gave the condition: a creature of more than twice its level gets a better recovery save. 0 for none.
        public int RecoveryIncapacitationRank;
        // The recovery save comes at the start of each turn of the creature that imposed the condition instead of at the end of the bearer's turns, as a hex's.
        public bool RecoveryAtSourceTurnStart;
        // The condition's status penalty counts only against effects with one of these traits, separated by |, such as the emotion effects of its origin creature.
        // Empty for any effect.
        public string StatusPenaltyTraitPaths = "";
        // The DC of the effect that gave the condition, which a save to recover from it is against, as retching from sickened. 0 when it isn't known.
        public int SourceDifficulty;
        // The spell's floor on the condition holds only while the creature that imposed it sees the bearer, as an envious gaze.
        public bool FloorNeedsSourceSight;
        // The skill check against the DC of the effect each Interact action at ending the condition needs, such as Athletics to pull out a spear. Empty for none.
        public string InteractionCheck = "";
        // The actions the extra action of a quickened condition can be used for, separated by |: Strike, Stride, or the path of a capability such as
        // Encounter Actions/Step. Empty for a condition that gives no extra action.
        public string QuickenedActions = "";
        // The rolls the bearer makes twice, keeping the worse, separated by commas: Attack, Perception, or a skill such as Athletics. Only its next such roll: the
        // condition ends once it is used (FightRoll.RollCheckNatural). Empty for none.
        public string Misfortune = "";
        // What the attack that triggered the reaction giving the condition is made with (ReactionTrigger.GetAttackSource): a status penalty to the Same Attack
        // counts only for the attacks with that source, as a recoil's. Empty for a condition given otherwise.
        public string AttackSource = "";
        // The spell the condition belongs to: under the Spell clock the condition ends with it, and its floor lasts while it lasts. Null for another condition.
        public ActiveSpell SourceSpell;
        // The spell that imposed the condition, even after it ended, which a counteract check against the effect reads. Null for a condition imposed without a spell.
        public ActiveSpell OriginSpell;
        // The content of the condition of this name, whose rules it follows, such as the traits it disables. Null for a condition a spell names after itself.
        public Condition Asset;
    }

    public class StrikeRoll
    {

        public PlayerCharacter Who;
        public PlayerCharacter Attacker;
        public Weapon Weapon;
        public bool IsMagical;
        public bool IgnoresResistance;
        public int HardnessDivisor = 1;
        internal List<string> ListStrikeMaterial;
        internal SpellResistanceBypass ResistanceBypass;
        public readonly List<string> ListSpellTraitPath;
        public int StrikesAlreadyMade;
        public int StrikesWithThisWeapon;
        public bool AttackedAnotherTargetWithThisWeapon;
        public bool MissedWithThisWeapon;
        public int UntypedPenalty;
        public int CircumstanceBonus;
        public int CircumstancePenalty;
        public bool NonlethalStrike;
        public bool UseLethalDamage;
        public int LethalCircumstancePenalty;
        public bool WaiveLethalPenalty;
        public int AttackAbility;
        public int DamageAbility;
        public int DiceCount;
        public int DiceFaces;
        public int FlatBonus;
        public int ExtraDamage;
        public int CircumstanceDamageBonus;
        // The best status bonus to damage rolls the spells affecting the creature that deals the damage give it, as an anthem.
        public int StatusDamageBonus;
        public int WeaponSpecializationDamage;
        public int ExtraDiceCount;
        public int ExtraFaces;
        // Precision damage such as Sneak Attack, doubled with the weapon damage on a critical hit.
        public int PrecisionDiceCount;
        // What the precision dice dealt once rolled, doubled on a critical hit, part of the weapon damage. A creature immune to precision damage ignores it.
        public int PrecisionDamage;
        public int PrecisionFaces;
        public bool Critical;
        public bool CriticalSpecializationAvailable;
        public bool Hit;
        public int DamageDealt;
        public float Distance;
        public bool OffGuard;
        public int Potency;
        public int AdditionalCriticalDieFaces;
        public string RequestedType;
        public string VersatileType;
        public string DamageType;
        public List<DamagePacket> Packets;
        public List<RollCondition> Conditions;
        public int IgnoreCircumstance;
        public int SaveDifficulty;
        public bool HoldPenalty;
        public string Save = "";
        public string Activity = "";
        public int ActivityActionCost;
        public string TargetTrait = "";
        // How the damage was rolled, die by die, for the fight record.
        public readonly List<string> ListDamageDetail;
        // How the creatures a spell affects come out of it, such as its incapacitation. Empty rules for a roll that is not a spell's.
        public SpellOutcomeRules SpellOutcome;

        public StrikeRoll()
        {
            SpellOutcome = new SpellOutcomeRules();
            ListDamageDetail = new List<string>();
            ListSpellTraitPath = new List<string>();
            Packets = new List<DamagePacket>();
            Conditions = new List<RollCondition>();
        }

        internal int GetResistanceBypass(string DamageType)
        {
            if (IgnoresResistance)
            {
                return int.MaxValue;
            }
            if (ResistanceBypass != null)
            {
                return ResistanceBypass.GetAmount(DamageType);
            }
            return 0;
        }

        // The roll follows the outcome rules of its spell, and its damage counts as the spell's materials, such as silver.
        public void TakeSpellOutcome(SpellOutcomeRules Outcome)
        {
            SpellOutcome = Outcome.Copy();
            foreach (string DamageMaterial in Outcome.ListDamageMaterial)
            {
                AddStrikeMaterial(DamageMaterial);
            }
        }

        public void AddStrikeMaterial(string Material)
        {
            if (string.IsNullOrWhiteSpace(Material))
            {
                return;
            }

            Material = Material.Trim();
            if (ListStrikeMaterial == null)
            {
                ListStrikeMaterial = new List<string>();
            }
            if (!HasStrikeMaterial(Material))
            {
                ListStrikeMaterial.Add(Material);
            }
        }

        public bool HasStrikeMaterial(string Material)
        {
            if (ListStrikeMaterial == null)
            {
                return false;
            }

            foreach (string ActiveMaterial in ListStrikeMaterial)
            {
                if (string.Equals(ActiveMaterial, Material, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }


        public void RaiseCircumstanceBonus(int Amount)
        {
            if (Amount > CircumstanceBonus)
            {
                CircumstanceBonus = Amount;
            }
        }

        public void RaiseCircumstancePenalty(int Amount)
        {
            if (Amount > CircumstancePenalty)
            {
                CircumstancePenalty = Amount;
            }
        }

        internal void ApplyLethalCircumstancePenalty()
        {
            if (UseLethalDamage && !WaiveLethalPenalty)
            {
                RaiseCircumstancePenalty(LethalCircumstancePenalty);
            }
        }
    }
}
