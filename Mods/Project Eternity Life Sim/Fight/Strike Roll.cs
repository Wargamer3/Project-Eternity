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

        public int Roll()
        {
            int Total = Bonus;
            for (int D = 0; D < Count; D++)
            {
                Total += RandomHelper.Next(Faces) + 1;
            }

            return Total;
        }

        public int GetAverage()
        {
            return Count * (Faces + 1) / 2 + Bonus;
        }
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
        // A weakness of the creature hit, which a critical hit doesn't double.
        public bool IsWeakness;
        // Its dice that show this number or less are rolled once more, and the new number counts. 0 for dice that never are.
        public int HighestRerolledFace;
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
            DicePacket.IsWeakness = IsWeakness;
            DicePacket.HighestRerolledFace = HighestRerolledFace;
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
        // The skill check or the save against the DC of the effect each Interact action at ending the condition needs, such as Athletics to pull out a spear. Empty for none.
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
        // The first Strike of any kind, the first with any weapon, and the first with this one, since the attacker's last turn started (RoundStrikes).
        public bool IsFirstStrikeOfRound;
        public bool IsFirstWeaponStrikeOfRound;
        public bool IsFirstStrikeOfRoundWithWeapon;
        public bool AttackedAnotherTargetWithThisWeapon;
        // The attacker already attacked this turn with another weapon of the same type, as with the first of a pair of twin blades.
        public bool AttackedWithAnotherWeaponOfType;
        public bool MissedWithThisWeapon;
        public int UntypedPenalty;
        // The untyped penalty the action of the Strike gives it, on top of the multiple attack penalty, as for a shot at a weak spot.
        public int ActionPenalty;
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
        // The die before a fatal critical hit made it larger, 0 when none did.
        public int DiceFacesBeforeFatal;
        // How many sizes larger the die of a fatal weapon is, as when both barrels are fired.
        public int FatalDieSteps;
        public int FlatBonus;
        public int ExtraDamage;
        public int CircumstanceDamageBonus;
        // The best status bonus to damage rolls the spells affecting the creature that deals the damage give it, as an anthem.
        public int StatusDamageBonus;
        public int WeaponSpecializationDamage;
        // The attacker adds its Dexterity modifier to the damage instead of its Strength modifier.
        public bool AddsDexterityToDamage;
        public int ExtraDiceCount;
        public int ExtraFaces;
        // How many times these dice count.
        public int ExtraDiceMultiplier = 1;
        // Precision damage such as Sneak Attack, doubled with the weapon damage on a critical hit.
        public int PrecisionDiceCount;
        // What the precision dice dealt once rolled, doubled on a critical hit, part of the weapon damage. A creature immune to precision damage ignores it.
        public int PrecisionDamage;
        public int PrecisionFaces;
        public readonly List<AddedPrecisionDice> ListAddedPrecisionDice;
        // The Strike the spell that makes this one made before it. Null for the first, or one no spell makes.
        public StrikeContext PreviousSpellStrike;
        // A precision die that shows less counts as this. 0 for none.
        public int MinimumPrecisionFace;
        // The immunity and the resistance of the target to precision damage count for nothing.
        public bool IgnoresPrecisionDefenses;
        public bool Critical;
        // The natural d20 the attack kept, once the rerolls are over.
        public int Natural;
        // What the attack roll added up to.
        public int AttackTotal;
        // The attacker has the critical specialization effect of the weapon, and decides whether to use it (UsesCriticalSpecialization).
        public bool CriticalSpecializationAvailable;
        // That effect has its greater form, as with a grievous weapon.
        public bool CriticalSpecializationIncreased;
        // A DC the attacker can use in place of its class DC for this Strike, as the spell DC of a cleric. 0 when it has none.
        public int ClassDCReplacement;
        public bool Hit;
        // The Strike critically failed. Read once it missed (After Strike Missed).
        public bool FailedCritically;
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
        // Damage only a critical hit adds, which it does not double.
        public int CriticalDamage;
        // What the weapon's own dice showed once rolled, before a critical hit doubled it.
        public int WeaponDiceDamage;
        public string RequestedType;
        // The attacker threw the weapon.
        public bool IsThrown;
        // The weapon it threw flies back once the Strike is over, as far as its range increment.
        public bool WeaponRebounds;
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
        // How much of the Hardness of such a thing the Strike ignores.
        public int IgnoredObjectHardness;
        // Damage of the weapon's type that a hit also deals to the target and to every creature within the radius of it. A critical hit does not double it.
        public int SplashDamage;
        public int SplashRadiusFeet;
        // The attacker takes none of the splash, however close it is.
        public bool SplashSparesAttacker;
        public List<DamagePacket> Packets;
        // The packets among them that several effects can raise under one name, as the damage of a rage that an instinct makes stronger.
        private readonly Dictionary<string, NamedDamage> DicNamedDamageByName;
        // How much of the resistance to each of these types the Strike ignores.
        private readonly Dictionary<string, int> DicLoweredResistanceByType;
        // The weaknesses the Strike triggers whatever its damage is, with what each adds, as one its attacker found in the target. One its damage triggers too counts once.
        public readonly Dictionary<string, int> DicWeaknessDamageByName;
        public List<RollCondition> Conditions;
        public int IgnoreCircumstance;
        public int SaveDifficulty;
        public bool HoldPenalty;
        // The Strike doesn't count toward the multiple attack penalty when it fails without critically failing.
        public bool HoldsPenaltyOnFailure;
        public string Save = "";
        public string Activity = "";
        // The spell that has the attacker make the Strike. Null for any other Strike.
        public ActiveSpell MakingSpell;
        // The damage dice it shares with the other Strikes of the same swing. Null for a Strike that rolls its own.
        public SharedDamageDice SharedDice;
        // The attack is a spell attack, rolled with this bonus instead of the attacker's with the weapon (MakeSpellAttack).
        public bool IsSpellAttack;
        public int SpellAttackBonus;
        // A lasting spell the AI weighs, which counts as already cast at the target. Null for a real Strike.
        public ActiveSpell AIPreviewedSpell;
        // How many Strikes of the attacker already hit the target since its turn started, known as this one hits (RoundStrikes).
        public int EarlierHitsOnTarget;
        // The range increment up to which the attack takes no penalty.
        public int LastUnpenalizedIncrement = 1;
        // How much lower the penalty beyond the first range increment is.
        public int RangePenaltyReduction;
        // The attacker hadn't attacked the target since its turn started (RoundStrikes).
        public bool IsFirstAttackOnTarget;
        // The attack roll made the hit critical by itself, not a rule that turns a hit into a critical one.
        public bool IsCriticalByRoll;
        // The attack ignores the concealment of its target, and one its attacker sees as concealed when it is invisible.
        public bool IgnoresConcealment;
        public bool SeesInvisibleAsConcealed;
        // The DC of the flat check to hit a concealed or a hidden target, lower for an attacker whose other senses guide it. 0 when it needs none.
        public int ConcealedDifficulty = EncounterSight.ConcealedDifficulty;
        public int HiddenDifficulty = EncounterSight.HiddenDifficulty;
        // How many degrees lower the cover of the target counts, as greater cover that counts as standard cover.
        public int CoverDegreesRemoved;
        // Cover that is only lesser, once lowered, doesn't count.
        public bool IgnoresLesserCover;
        // A hit deals the most its dice can.
        public bool DealsMaximumDamage;
        // A hit deals no damage at all: only what else the Strike does counts, as a blow that slows.
        public bool DealsNoDamage;
        // What the Strike deals when it fails without a critical failure, each with its type, as the damage of another blade.
        public readonly List<DamagePacket> ListFailureDamage;
        // The precision damage it still deals then. Null for none.
        public FailurePrecisionDice FailurePrecision;
        // The target is off-guard against this Strike alone.
        public bool MakesTargetOffGuard;
        public string TargetTrait = "";
        // How the damage was rolled, die by die, for the fight record.
        public readonly List<string> ListDamageDetail;
        // How the creatures a spell affects come out of it, such as its incapacitation. Empty rules for a roll that is not a spell's.
        public SpellOutcomeRules SpellOutcome;
        // Its damage comes from a spell, which a resistance against spells counts for.
        public bool DealsSpellDamage;
        // Its damage is only the splash of another attack.
        public bool DealsSplashDamage;
        // The target is immune to critical hits: one deals it normal damage.
        public bool TargetIgnoresCriticalHits;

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
            ListFailureDamage = new List<DamagePacket>();
            DicNamedDamageByName = new Dictionary<string, NamedDamage>();
            DicLoweredResistanceByType = new Dictionary<string, int>();
            DicWeaknessDamageByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Conditions = new List<RollCondition>();
            ListAddedPrecisionDice = new List<AddedPrecisionDice>();
        }

        // Whether the one that deals the damage rolls its dice twice, and which roll it keeps.
        public SpellDamageLuck GetDamageLuck()
        {
            if (Who == null)
            {
                return SpellDamageLuck.None;
            }

            return Who.ActiveSpells.GetDamageLuck();
        }

        // Every group of precision dice the Strike deals: the best of its sources, and those that add to it.
        public List<AddedPrecisionDice> GetPrecisionDice()
        {
            List<AddedPrecisionDice> ListPrecisionDice = new List<AddedPrecisionDice>();
            if (PrecisionDiceCount > 0)
            {
                ListPrecisionDice.Add(new AddedPrecisionDice(PrecisionDiceCount, PrecisionFaces, false));
            }

            foreach (AddedPrecisionDice AddedDice in ListAddedPrecisionDice)
            {
                if (PrecisionDiceCount > 0 || !AddedDice.NeedsPrecisionDice)
                {
                    ListPrecisionDice.Add(AddedDice);
                }
            }

            return ListPrecisionDice;
        }

        // The highest of the effects that have the Strike deal precision damage when it fails counts.
        public void RaiseFailurePrecision(FailurePrecisionDice GivenDice)
        {
            if (FailurePrecision == null
                || GivenDice.DiceCount * (GivenDice.DiceFaces + 1) * FailurePrecision.Divisor > FailurePrecision.DiceCount * (FailurePrecision.DiceFaces + 1) * GivenDice.Divisor)
            {
                FailurePrecision = GivenDice;
            }
        }

        public void ClearPrecisionDice()
        {
            PrecisionDiceCount = 0;
            ListAddedPrecisionDice.Clear();
        }

        // Its weapon shoots, or is thrown.
        public bool IsRanged()
        {
            return IsThrown || (Weapon != null && Weapon.WeaponType == Weapon.WeaponTypes.Range);
        }

        // Adds damage under a name. Damage of the same name doesn't add up: the highest counts, with its type. An empty type is that of the Strike.
        public void RaiseNamedDamage(string DamageName, int Amount, string Type, string When)
        {
            NamedDamage RaisedDamage = GetNamedDamage(DamageName);
            if (!RaisedDamage.IsDealt)
            {
                RaisedDamage.IsDealt = true;
                RaisedDamage.Packet.When = When;
                Packets.Add(RaisedDamage.Packet);
            }

            RaisedDamage.Raise(Amount, Type, DamageType);
        }

        // The Strike deals the damage of the name once more, if it deals any, whichever comes first.
        public void RepeatNamedDamage(string DamageName)
        {
            GetNamedDamage(DamageName).Repeat();
        }

        // What the Strike deals under the name so far.
        public int GetNamedDamageAmount(string DamageName)
        {
            NamedDamage FoundDamage;
            if (!DicNamedDamageByName.TryGetValue(DamageName, out FoundDamage))
            {
                return 0;
            }

            return FoundDamage.Packet.Flat;
        }

        private NamedDamage GetNamedDamage(string DamageName)
        {
            NamedDamage FoundDamage;
            if (!DicNamedDamageByName.TryGetValue(DamageName, out FoundDamage))
            {
                FoundDamage = new NamedDamage(new DamagePacket());
                DicNamedDamageByName.Add(DamageName, FoundDamage);
            }

            return FoundDamage;
        }

        // The most of a weakness counts.
        public void TriggerWeakness(string WeaknessName, int Amount)
        {
            int TriggeredAmount;
            if (!DicWeaknessDamageByName.TryGetValue(WeaknessName, out TriggeredAmount) || Amount > TriggeredAmount)
            {
                DicWeaknessDamageByName[WeaknessName] = Amount;
            }
        }

        // The Strike ignores one resistance of its target, against each type of damage it counts for.
        public void PassResistance(DamageResistance PassedResistance)
        {
            foreach (string DamageType in DamageTypeGroups.GetCoveredTypes(PassedResistance.DamageType))
            {
                LowerResistance(DamageType, PassedResistance.Amount);
            }
        }

        // The Strike ignores that much of the resistance to the type: the most counts.
        public void LowerResistance(string LoweredType, int Amount)
        {
            int LoweredAmount;
            if (!DicLoweredResistanceByType.TryGetValue(LoweredType, out LoweredAmount) || Amount > LoweredAmount)
            {
                DicLoweredResistanceByType[LoweredType] = Amount;
            }
        }

        internal int GetResistanceBypass(string DamageType)
        {
            if (IgnoresResistance || ListIgnoredResistanceType.Contains(DamageType))
            {
                return int.MaxValue;
            }

            int BypassedAmount;
            if (!DicLoweredResistanceByType.TryGetValue(DamageType, out BypassedAmount))
            {
                BypassedAmount = 0;
            }

            if (ResistanceBypass != null)
            {
                BypassedAmount = Math.Max(BypassedAmount, ResistanceBypass.GetAmount(DamageType));
            }

            return BypassedAmount;
        }

        // The roll follows the outcome rules of its spell, and its damage counts as the spell's materials, such as silver.
        public void TakeSpellOutcome(SpellOutcomeRules Outcome)
        {
            DealsSpellDamage = true;
            SpellOutcome = Outcome.Copy();
            foreach (KeyValuePair<string, int> LoweredResistance in Outcome.DicLoweredResistanceByType)
            {
                LowerResistance(LoweredResistance.Key, LoweredResistance.Value);
            }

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

        // What the weapon or the spell is made of, as silver, and the kind of the weapon, as Axe Weapons.
        public List<string> GetMaterials()
        {
            List<string> ListMaterial = new List<string>();
            if (ListStrikeMaterial != null)
            {
                ListMaterial.AddRange(ListStrikeMaterial);
            }

            if (Weapon != null)
            {
                ListMaterial.Add(Weapon.WeaponGroup + " Weapons");
            }

            return ListMaterial;
        }

        // What the whole damage is besides its types, by the names the defenses of a creature have for it: magical or not, a spell's, an area's, a splash's or a critical
        // hit's, and the traits of the spell or the weapon, as Holy or Ghost Touch.
        public List<string> GetDamageTraits()
        {
            List<string> ListDamageTrait = new List<string>();
            foreach (string SpellTraitPath in ListSpellTraitPath)
            {
                AddDamageTrait(ListDamageTrait, SaveEffect.GetTraitName(SpellTraitPath));
            }

            foreach (Trait AddedTrait in ListAddedTrait)
            {
                AddDamageTrait(ListDamageTrait, SaveEffect.GetTraitName(AddedTrait.AssetPath));
            }

            if (Weapon != null && Weapon.ListTraitsRelativePath != null)
            {
                foreach (string WeaponTraitPath in Weapon.ListTraitsRelativePath)
                {
                    AddDamageTrait(ListDamageTrait, SaveEffect.GetTraitName(WeaponTraitPath.Replace('\\', '/')));
                }
            }

            if (IsMagical || DealsSpellDamage || DamageTypeGroups.HasTrait(ListDamageTrait, DamageTypeGroups.Magical))
            {
                AddDamageTrait(ListDamageTrait, DamageTypeGroups.Magical);
            }
            else
            {
                AddDamageTrait(ListDamageTrait, DamageTypeGroups.NonmagicalAttacks);
            }

            if (DealsSpellDamage)
            {
                AddDamageTrait(ListDamageTrait, DamageTypeGroups.Spells);
                if (SaveEffect.HasTraitName(ListSpellTraitPath, "Nonlethal"))
                {
                    AddDamageTrait(ListDamageTrait, DamageTypeGroups.NonlethalAttacks);
                }
            }

            if (SpellOutcome.Area != null || SpellOutcome.DealsAreaDamage)
            {
                AddDamageTrait(ListDamageTrait, DamageTypeGroups.AreaDamage);
            }

            if (DealsSplashDamage || SplashDamage > 0)
            {
                AddDamageTrait(ListDamageTrait, DamageTypeGroups.SplashDamage);
            }

            if (Critical)
            {
                AddDamageTrait(ListDamageTrait, DamageTypeGroups.CriticalHits);
            }

            return ListDamageTrait;
        }

        // The defenses against a type of damage count for its type alone, not for a trait of the same name.
        private static void AddDamageTrait(List<string> ListDamageTrait, string TraitName)
        {
            if (!DamageTypeGroups.IsDamageType(TraitName) && !DamageTypeGroups.HasTrait(ListDamageTrait, TraitName))
            {
                ListDamageTrait.Add(TraitName);
            }
        }

        // True when the damage of the hit is doubled, as on a critical hit.
        public bool DoublesDamage()
        {
            return Critical && !TargetIgnoresCriticalHits;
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

        // The status penalty to the damage of a creature whose attribute is weakened: Strength, unless it adds its Dexterity.
        public int GetDamagePenalty(PlayerCharacter Attacker)
        {
            if (AddsDexterityToDamage)
            {
                return Attacker.Combat.StatusPenalty("DEX");
            }

            return Attacker.Combat.StatusPenalty("STR");
        }

        // DamageAttribute: what the spell adds to the damage instead of the attribute of the weapon.
        public void MakeSpellAttack(int SpellAttackBonus, int DamageAttribute)
        {
            IsSpellAttack = true;
            this.SpellAttackBonus = SpellAttackBonus;
            DamageAbility = DamageAttribute;
        }

        // A potency rune gives its item bonus to the attack. The highest counts. The attacks of a polymorph form have their own numbers, which no item changes, unless the form
        // says so.
        public void RaisePotency(int ItemBonus)
        {
            if (!Who.BattleForm.IsFormWeapon(Weapon) || Who.BattleForm.GetFormSpell().Form.AllowsPotency)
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

        // True when a critical hit has the critical specialization effect of the weapon, which the attacker can keep from its Strikes.
        public bool UsesCriticalSpecialization()
        {
            return CriticalSpecializationAvailable && Who.Combat.UseCriticalSpecialization;
        }

        // The splash of the Strike: the highest damage counts, with its radius.
        public void RaiseSplash(int Damage, int RadiusFeet, bool SparesAttacker)
        {
            if (Damage > SplashDamage)
            {
                SplashDamage = Damage;
                SplashRadiusFeet = RadiusFeet;
                SplashSparesAttacker = SparesAttacker;
            }
        }

        public void RaiseObjectDamage(int Amount)
        {
            ObjectDamage = Math.Max(ObjectDamage, Amount);
        }

        public void RaiseIgnoredObjectHardness(int Amount)
        {
            IgnoredObjectHardness = Math.Max(IgnoredObjectHardness, Amount);
        }

        public void LowerSightDifficulties(int LowerConcealedDifficulty, int LowerHiddenDifficulty)
        {
            ConcealedDifficulty = Math.Min(ConcealedDifficulty, LowerConcealedDifficulty);
            HiddenDifficulty = Math.Min(HiddenDifficulty, LowerHiddenDifficulty);
        }

        // The DC of the flat check the attacker needs against a target it doesn't see well, once its other senses guide it.
        public int GetSightDifficulty(int Difficulty)
        {
            if (Difficulty >= EncounterSight.HiddenDifficulty)
            {
                return Math.Min(Difficulty, HiddenDifficulty);
            }

            if (Difficulty >= EncounterSight.ConcealedDifficulty)
            {
                return Math.Min(Difficulty, ConcealedDifficulty);
            }

            return Difficulty;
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
