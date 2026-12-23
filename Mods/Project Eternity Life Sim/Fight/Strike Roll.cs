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
        // A spell inflicted the persistent damage, which a resistance against spells counts for.
        public bool IsSpellDamage;
        // The resistance of the creature to its type doesn't count against a persistent damage, as that of a greater flaming weapon.
        public bool IgnoresResistance;
        // On a critical hit, as much damage arcs from the struck creature to this many creatures around it, as the electricity of a shock weapon (StrikeDamageArc).
        public int ArcCreatureCount;
        public int ArcRadiusFeet;

        // The same dice of the same type, for another roll.
        public DamagePacket CopyDice()
        {
            DamagePacket DicePacket = new DamagePacket();
            DicePacket.Count = Count;
            DicePacket.Faces = Faces;
            DicePacket.Flat = Flat;
            DicePacket.Type = Type;
            DicePacket.When = When;
            DicePacket.IsMagical = IsMagical;
            return DicePacket;
        }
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
        // The faces of the die that sets how many rounds each creature keeps the condition. 0 for a duration that isn't rolled.
        public int RoundsDieFaces;
        // The numbers of the die rolled once for the whole cast that give the condition, as the color of a splash. 0 faces for a condition that needs none.
        public int CastDieFaces;
        public int CastDieMinimum;
        public int CastDieMaximum;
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

        // True when the die of the cast, rolled the first time one of the conditions of the spell is about to be given, shows one of the numbers of the condition.
        public bool IsDrawnByCastDie()
        {
            if (CastDieFaces == 0)
            {
                return true;
            }

            int CastDie = OriginSpell.GetCastDie(CastDieFaces);
            return CastDie >= CastDieMinimum && CastDie <= CastDieMaximum;
        }

        // Rolls the rounds of a duration that a die sets, for the creature about to get the condition.
        public void RollRounds()
        {
            if (RoundsDieFaces > 0)
            {
                Rounds = RandomHelper.Next(RoundsDieFaces) + 1;
            }
        }
    }

    public class StrikeRoll
    {

        public PlayerCharacter Who;
        public PlayerCharacter Attacker;
        // The Strike is made as a reaction.
        public bool IsReaction;
        public Weapon Weapon;
        public bool IsMagical;
        public bool IgnoresResistance;
        public int HardnessDivisor = 1;
        internal List<string> ListStrikeMaterial;
        internal SpellResistanceBypass ResistanceBypass;
        public readonly List<string> ListSpellTraitPath;
        // The types of damage the target's resistance doesn't count against, as the fire of a greater flaming weapon.
        public readonly List<string> ListIgnoredResistanceType;
        public int StrikesAlreadyMade;
        public int StrikesWithThisWeapon;
        // The first Strike with any weapon, and the first with this one, since the attacker's last turn started (RoundStrikes).
        public bool IsFirstWeaponStrikeOfRound;
        public bool IsFirstStrikeOfRoundWithWeapon;
        public bool AttackedAnotherTargetWithThisWeapon;
        // The attacker already attacked this turn with another weapon of the same type, as with the first of a pair of twin blades.
        public bool AttackedWithAnotherWeaponOfType;
        public bool MissedWithThisWeapon;
        public int UntypedPenalty;
        public int CircumstanceBonus;
        // The status bonus to the attack roll that only this Strike has, as one made as a reaction. The best status bonus counts.
        public int StatusBonus;
        public int CircumstancePenalty;
        public bool NonlethalStrike;
        public bool UseLethalDamage;
        public int LethalCircumstancePenalty;
        public bool WaiveLethalPenalty;
        public int AttackAbility;
        public int DamageAbility;
        public int DiceCount;
        // How many of those dice are the weapon's own, which a striking rune raises: the dice other effects add count on top.
        public int WeaponDiceCount;
        public int DiceFaces;
        // How many sizes larger the die of a fatal weapon is, as when both barrels are fired.
        public int FatalDieSteps;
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
        // The natural d20 the attack kept, once the rerolls are over.
        public int Natural;
        public bool CriticalSpecializationAvailable;
        public bool Hit;
        public int DamageDealt;
        public float Distance;
        public bool OffGuard;
        // The item bonus of the weapon to the attack roll, as its potency rune's.
        public int Potency;
        // The lowest natural roll with which a hit is a critical hit, as 19 for a keen blade. A natural 20 has its own rule.
        public int CriticalNatural = 20;
        // The traits the weapon has for this Strike only, as the runes a spell put on it. Their skills act at the later moments of the Strike.
        public readonly List<Trait> ListAddedTrait;
        public int AdditionalCriticalDieFaces;
        public string RequestedType;
        // The attacker threw the weapon.
        public bool IsThrown;
        // It fires every barrel of its weapon at once.
        public bool FiresAllBarrels;
        // The types a versatile weapon can deal instead of its usual one.
        public readonly List<string> ListVersatileType;
        // The type of the weapon damage: the weapon's own, or the one the attacker chose for this Strike.
        public string DamageType;
        // The types whose defenses of the target can count against the weapon damage instead of those of its own type: the ones that protect the target least do
        // (FightRoll.GetWeakestDefenseType), as for a bullet that both crushes and pierces.
        public readonly List<string> ListDefenseType;
        // More damage for a thing the Strike damages, as a wall or the shield that blocks it. A critical hit does not double it.
        public int ObjectDamage;
        // Damage of the weapon's type that a hit also deals to the target and to every creature within the radius of it. A critical hit does not double it.
        public int SplashDamage;
        public int SplashRadiusFeet;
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
        // Its damage comes from a spell, which a resistance against spells counts for.
        public bool DealsSpellDamage;

        public StrikeRoll()
        {
            SpellOutcome = new SpellOutcomeRules();
            ListDamageDetail = new List<string>();
            ListSpellTraitPath = new List<string>();
            ListIgnoredResistanceType = new List<string>();
            ListDefenseType = new List<string>();
            ListVersatileType = new List<string>();
            ListAddedTrait = new List<Trait>();
            Packets = new List<DamagePacket>();
            Conditions = new List<RollCondition>();
        }

        internal int GetResistanceBypass(string DamageType)
        {
            if (IgnoresResistance || ListIgnoredResistanceType.Contains(DamageType))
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
            DealsSpellDamage = true;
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

        // The degree of the attack roll against the Armor Class.
        public StrikeDegree GetDegree(int Natural, int Bonus, int Penalty, int ArmorClass)
        {
            StrikeDegree Degree = PracticeMath.Degree(Natural, Bonus, Penalty, ArmorClass);
            if (Degree == StrikeDegree.Success && Natural >= CriticalNatural)
            {
                return StrikeDegree.CriticalSuccess;
            }

            return Degree;
        }

        // The dice of the weapon itself, before what the attacker adds to them.
        public void SetWeaponDice(StrikeRoll Prepared)
        {
            DiceCount = Prepared.DiceCount;
            WeaponDiceCount = Prepared.WeaponDiceCount;
            DiceFaces = Prepared.DiceFaces;
            FlatBonus = Prepared.FlatBonus;
        }

        // A potency rune gives its item bonus to the attack. The highest counts. The attacks of a polymorph form have their own numbers, which no item changes.
        public void RaisePotency(int ItemBonus)
        {
            if (!Who.BattleForm.IsFormWeapon(Weapon))
            {
                Potency = Math.Max(Potency, ItemBonus);
            }
        }

        // A striking rune sets how many damage dice the weapon has. A weapon with as many keeps its own, and one without dice gets none.
        public void RaiseWeaponDice(int Count)
        {
            if (WeaponDiceCount > 0 && Count > WeaponDiceCount && !Who.BattleForm.IsFormWeapon(Weapon))
            {
                DiceCount += Count - WeaponDiceCount;
                WeaponDiceCount = Count;
            }
        }

        // True when the damage is only that of the packets, with no weapon damage of its own.
        public bool DealsOnlyPackets()
        {
            return Packets.Count > 0 && DiceCount == 0 && FlatBonus == 0;
        }

        // Status bonuses to damage don't add up: the highest counts.
        public void RaiseStatusDamageBonus(int Amount)
        {
            StatusDamageBonus = Math.Max(StatusDamageBonus, Amount);
        }

        // True when the weapon has the trait on its own or for this Strike only.
        public bool HasWeaponTrait(string TraitPath)
        {
            foreach (Trait AddedTrait in ListAddedTrait)
            {
                if (AddedTrait.AssetPath == TraitPath)
                {
                    return true;
                }
            }

            return Weapon.HasTraitAsset(TraitPath);
        }

        // Circumstance bonuses to damage don't add up either.
        public void RaiseCircumstanceDamageBonus(int Amount)
        {
            CircumstanceDamageBonus = Math.Max(CircumstanceDamageBonus, Amount);
        }

        // The splash of the Strike: the highest damage counts, with its radius.
        public void RaiseSplash(int Damage, int RadiusFeet)
        {
            if (Damage > SplashDamage)
            {
                SplashDamage = Damage;
                SplashRadiusFeet = RadiusFeet;
            }
        }

        public void RaiseObjectDamage(int Amount)
        {
            ObjectDamage = Math.Max(ObjectDamage, Amount);
        }

        public void RaiseStatusBonus(int Amount)
        {
            StatusBonus = Math.Max(StatusBonus, Amount);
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
