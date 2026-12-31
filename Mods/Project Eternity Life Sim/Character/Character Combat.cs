using ProjectEternity.Core;
using System.Text;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;
using ProjectEternity.Core.Graphics.Importing;
using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{

    public sealed class CharacterCombat
    {
        public enum PlainMoves : byte { None, Stride, Leap }

        private readonly PlayerCharacter Character;
        private readonly Dictionary<string, Dictionary<StrikeDegree, SavingThrowResult>> DicSaveOutcomeChange;
        private readonly Dictionary<string, int> DicSaveStatusBonus;
        // How much lower the value of each condition is when the character gains it, by the name of the condition.
        private readonly Dictionary<string, int> DicReliefByConditionName;

        public SkirmishSide Side;
        public string CombatFactionId = "";
        public bool PrintedArmor = true;
        // The bestiary entry the character was loaded from, or null for a built character. Its printed numbers replace the
        // ones derived from gear, proficiencies and ability scores.
        public BestiaryEntry Creature;
        public int SpeedFeet = 25;
        public int StatusSpeedBonusFeet { get; internal set; }
        private const string LightArmorCategory = "Light Armor";

        public int Perception;
        public int Fortitude;
        public int Reflex;
        public int Will;
        public int Athletics;
        public int Initiative;
        // The d20 it rolled for its initiative.
        public int InitiativeNatural;
        public int ActionsLeft = 3;
        private readonly HashSet<string> SetQuickenedCapabilityPath;
        private bool QuickenedStride;
        private bool QuickenedStrike;
        // The capabilities that cost nothing as the first action of a turn, and whether the character acted since its turn started.
        private readonly HashSet<string> SetFreeFirstActionPath;
        // The traits whose single actions cost it nothing, as those that shape a spell.
        private readonly List<string> ListFreeActionTraitPath;
        public bool HasActedThisTurn;
        // It completed the last action of its turn, and was asked about it.
        public bool HasCompletedActions;
        // The trait of the capabilities its actions left can only be used for, as one last press. Empty for actions it can use for anything.
        public string OnlyActionTraitPath = string.Empty;
        // The actions it has left can't involve anybody else: Interact actions, items, and these capabilities.
        public bool HasOnlySolitaryActions;
        public readonly HashSet<string> SetSolitaryCapabilityPath;
        internal bool QuickenedActionLeft { get; private set; }
        internal bool ChoosingQuickenedActionLoss { get; private set; }
        internal int EncounterActionsLeft
        {
            get
            {
                return ActionsLeft + Convert.ToInt32(QuickenedActionLeft);
            }
        }
        private SpellResistanceBypass PendingSpellResistanceBypass;
        private readonly List<string> ListDiscountedCapabilityTraitPath;
        // The action it just used that shapes its next spell, as one that makes it reach farther. Null once it does anything else.
        public CastableSpell NextSpellshape;
        // What makes its next spell cost fewer actions. Null once it does anything else.
        public SpellQuickening NextSpellQuickening;
        // The spell it cast that waits for a creature to come near. Null for none.
        public WaitingCast WaitingCast;
        // What changes the rank of its next spell, as long as it does nothing else first. Null for none.
        public SpellRankChange NextSpellRankChange;
        // The spell it cast last, for what it does right after. Null once it does anything else.
        public CastRecord LastCastRecord;
        // The spells it cast during the turn in progress, for a class that casts a single one of a kind each turn.
        public readonly TurnCasts CastsThisTurn;
        // Its breath where there is no air, and whether it stands in the water of a spell (EncounterWater).
        public readonly CreatureBreath Breath;
        public bool IsInConjuredWater;
        // It stands underfoot: it stops nobody, but its space is difficult terrain for the others than its master.
        public bool IsUnderfoot;
        // What its last move along the ground left of its distance, in world units.
        public float LeftMoveUnits;
        // The last spell it cast this turn, whatever it did since. Null before the first.
        public CastRecord TurnCastRecord;
        // How many of its spells it can still Sustain without an action this turn.
        public int FreeSustainsLeft;
        private int CapabilityActionDiscount;
        public int ReactionLeft
        {
            get
            {
                return Character.Vitality.ReactionLeft;
            }

            set
            {
                Character.Vitality.ReactionLeft = value;
            }
        }

        public readonly ExtraReactions ExtraReactions;
        public readonly GrantedReactions GrantedReactions;
        public readonly SightTraining SightTraining;
        public readonly AddedActionTraits AddedActionTraits;
        public readonly CheckTraits CheckTraits;
        // The traits of the checks it rolls twice.
        public readonly List<string> ListCheckFortuneTraitPath;
        // What the results of its checks are worth to it, for the AI.
        public readonly List<CheckWorth> ListCheckWorth;
        public readonly List<ManeuverAttackPenalty> ListManeuverAttackPenalty;
        public readonly WildSkills WildSkills;
        // What the character shares of its lasting casts with its companions.
        public readonly List<CompanionCastShare> ListCompanionCastShare;
        // The skills the character can recall what it knows about any creature with, whatever its kind.
        public readonly List<string> ListAnyCreatureKnowledgeSkillPath;
        public readonly RememberedCreatures RememberedCreatures;
        public bool FlourishUsed;
        public bool UseCriticalSpecialization = true;
        public bool UseStrikeFortune = true;
        public int FirstStrikeFortuneFloor;
        public int StrikesThisTurn
        {
            get
            {
                return Character.Vitality.StrikesThisTurn;
            }

            set
            {
                Character.Vitality.StrikesThisTurn = value;
            }
        }

        // The creatures it damaged since its turn started.
        public readonly List<PlayerCharacter> ListHurtThisTurn;
        public bool Attacked;
        // The circumstance bonus to AC until its next turn, as from a parry.
        public int CircumstanceArmor;
        public int MovementReactionArmor;
        // The saving throws the bonus of the raised shield counts for, separated by commas. Empty for none.
        public string RaisedShieldSavingThrows;
        public int ItemArmor;
        public int DexCap = -1;
        // What its body protects it by while it wears no armor. Null for a body that doesn't.
        public NaturalArmor NaturalArmor;
        // The armor that its body is, as plates of coral: it wears no other. Null for none.
        public Armor BodyArmor;
        // The weapons it uses as simpler ones.
        private readonly List<WeaponFamiliarity> ListWeaponFamiliarity;
        // True for one that adds its level to its attacks with a weapon it isn't trained in.
        public bool AddsLevelWhenUntrained;
        // The base weapons that nothing takes from its hands.
        public readonly List<string> ListSecuredWeaponPath;
        // The bonuses it always has to some rolls.
        public readonly List<PassiveRollBonus> ListPassiveRollBonus;
        public readonly List<SeekBonus> ListSeekBonus;
        public readonly List<RunningSpeed> ListRunningSpeed;
        // Its Speed in water. 0 for one that only swims as it walks, slower.
        public int SwimSpeedFeet;
        // Its Speed on land with fins for feet. 0 without.
        public int FinnedLandSpeedFeet;
        // What it adds to its swim Speed when it has one, and to each action it swims without one.
        public int SwimSpeedBonusFeet;
        public int SwimCheckBonusFeet;
        // Its own fly Speed, as with wings, and whether it flies at its land Speed when that is higher. 0 for a creature that can't fly by itself.
        public int OwnFlySpeedFeet;
        public bool FliesAtLandSpeed;
        // How far it moves under the ground. 0 for a creature that can't burrow.
        public int BurrowSpeedFeet;
        // How far each of its Leaps goes in any direction. 0 for the usual distances.
        public int OwnLeapFeet;
        public bool JumpsWithoutRunUp;
        // Its armor doesn't slow it, and one of its other penalties slows it by so many feet less.
        public bool IgnoresArmorSpeedPenalty;
        public int SpeedPenaltyReliefFeet;
        // The status bonus to its Speeds while it has so many percent of its Hit Points or less. 0 for none.
        public int WoundedSpeedBonusFeet;
        public int WoundedSpeedPercent;
        // Its Strides over water go half as far.
        public bool CrossesWaterSlowly;
        // The traits of the spells whose difficult terrain doesn't slow it.
        public readonly List<string> ListIgnoredTerrainTraitPath;
        // The creatures whose space it can end its moves in.
        public readonly SpaceSharing SpaceSharing;
        // The terrains where it can Take Cover without anything to get behind.
        public readonly List<NaturalSurroundings.Terrains> ListCoverTerrain;
        // Its recovery checks don't get harder as it is closer to death.
        public bool RecoversSteadily;
        // How far from its master it can be in a fight, in feet. 0 for no limit.
        public int MasterTetherFeet;
        public int ArmorProficiency;
        public List<ActiveCondition> Conditions;
        public List<TypedDefense> Defenses;
        public bool OffGuardMelee;
        public PlayerCharacter OffGuardMeleeFrom;
        public bool RaisedShield;
        // The spell whose shield is raised, as a shield of force. Null for a raised shield the character holds (ShieldBlock).
        public ActiveSpell RaisedShieldSpell;
        public int ShieldBonus = 2;
        public int ShieldHardness;
        // What its traits and feats add to the Hardness of the shield it holds.
        public int ShieldHardnessBonus;
        // How much farther its features have it reach with some weapons, as a staff held in both hands.
        public readonly List<WeaponReach> ListWeaponReach;
        // How much farther it reaches with a spell with a range of touch, as one that touches with its tongue.
        public int TouchSpellReachFeet;
        // The clumsiness its traits and feats always give it, as a body too big for it.
        public int PassiveClumsiness;
        // The circumstance penalty to recognize the spells it casts, as those it drums on its belly.
        public int SpellRecognitionPenalty;
        // What a blessing reinforces it by, as the rune would.
        public int ReinforcedShieldHardness;
        // It disarms, grapples, shoves and trips without a free hand, always or while it holds a melee weapon its abilities can use in place of an unarmed attack.
        public bool ManeuversWithoutFreeHand;
        // The other ways it can make its maneuvers, as with a skill that isn't Athletics.
        public readonly List<ManeuverSkill> ListManeuverSkill;
        // What it adds to its skill checks against a creature that is off-guard to it.
        public int OffGuardCheckBonus;
        public bool MonasticManeuversWithoutFreeHand;
        public int BlockHardness;
        public int Hardness { get; internal set; }
        public bool ResistanceSet;
        public int Images;
        public int TempHP;
        internal bool TemporaryHitPointsExpireAtTurnStart { get; private set; }
        public bool SeesConcealed;
        // The vision its traits and feats give the character, set again each time its passive bonuses are refreshed.
        public CreatureVision.Visions Vision;
        public int LeapHorizontalBonusFeet;
        // Each Leap goes twice as far, as on legs with powerful springs.
        public bool LeapsTwiceAsFar;
        public int LeapVerticalBonusFeet;
        public int JumpDistanceBonusFeet;
        // The DC of a High Jump or a Long Jump is this much lower for the character, and a Long Jump that succeeds goes this much farther.
        public int JumpDifficultyReduction;
        public int LongJumpBonusFeet;
        public int FallWallAdjacencyFeet;
        public bool TemporaryStrideSupport;
        public bool InitiativeStanceChoice;
        public bool StartTurnStanceChoice;
        // It isn't off-guard to flanking or hidden creatures, nor to a surprise, of its level or lower.
        public bool DeniesAdvantage;
        // It flanks with an ally wherever they stand around their foe, as long as both reach it.
        public bool FlanksFromAnySide;
        // It doesn't help to flank, as a familiar that can't Strike.
        public bool CannotFlank;
        // The senses other than sight its body or its magic gives it.
        public readonly List<ActiveSpellSense> ListPassiveSense;
        // The persistent damage it recovers from more easily.
        public readonly List<PersistentTolerance> ListPersistentTolerance;
        // What it makes of the treatments it gets, and of the care against its afflictions once it helps.
        public readonly List<TreatmentAid> ListTreatmentAid;
        public readonly List<AfflictionCare> ListPatientCare;
        // Its sight through illusions. Null without one.
        public TrueSight TrueSight;
        // How much higher than usual the dying value it dies at is, and how much lower the DC of its recovery checks is.
        public int AddedDyingLimit;
        public int RecoveryDifficultyReduction;
        public bool StepsIntoDifficultTerrain;
        // Its own circumstance bonus to initiative.
        public int OwnInitiativeBonus;
        // It goes before those with the same initiative.
        public bool WinsInitiativeTies;
        private readonly Dictionary<string, int> DicSofteningByConditionName;
        private readonly Dictionary<string, int> DicRestRecoveryByConditionName;
        // How much the value of some conditions falls at least each time it does.
        private readonly Dictionary<string, int> DicDecreaseByConditionName;
        // It flanks with its companions, and they with it, wherever they stand around a foe next to both.
        public bool FlanksWithCompanions;
        // The creatures with one of these traits understand it whatever it speaks, as animals do a friend of the forest.
        public readonly List<string> ListUnderstandingTraitPath;
        // The DC of the flat check a creature needs to Point it Out. 0 when anybody can.
        public int PointedOutDifficulty;
        // Creatures with one of these conditions are off-guard to it.
        public readonly List<string> ListOpeningConditionName;
        // It foils the reactions of the foes beside it with its own reaction, unless a player that hasn't asked for it controls it.
        // The name of the reaction it does so with. Empty for none.
        public string InterferingReactionName;
        public bool IsReadyToInterfere;
        // Its moves of half its Speed or less leave no opening.
        public bool MovesShortWithoutOpening;
        // Its Leaps, its jumps and its flights give those who watch it no opening.
        public bool JumpsWithoutOpening;
        // Its Strides cross water, thin air and what would break under it.
        public bool StridesOverAir;
        // A Sneak it fails, but not critically, succeeds.
        public bool SneaksSurely;
        // Fog or smoke that conceals it hides it, until a creature finds it.
        public bool HidesInFog;
        // It can Hide and Sneak without cover nor concealment, as one whose double draws the eyes.
        public bool HidesInPlainSight;
        // How many feet farther than half its Speed it Sneaks, up to its Speed.
        public int SneakBonusFeet;
        // It can end a Sneak without cover nor concealment while it does nothing else, as long as it has one of them at the end of its turn: anywhere, or where the light is dim.
        public bool SneaksInOpen;
        public bool SneaksInDimLight;
        // The creatures it can Hide behind though their cover isn't enough for others: its allies, and those larger than it, behind which it Sneaks too.
        public bool HidesBehindAllies;
        public bool HidesBehindLargerCreatures;
        // The cover that creatures give it is one degree better.
        public bool ImprovesCreatureCover;
        // It can attempt the actions that ask for training in a skill it isn't trained in, with this circumstance bonus.
        public bool UsesUntrainedActions;
        public int UntrainedActionBonus;
        // What it makes of its checks for some actions.
        public readonly List<CheckImprovement> ListCheckImprovement;
        // What becomes of the checks others make against it for some actions.
        public readonly List<OpponentCheckChange> ListOpponentCheckChange;
        // The traits of the effects and the names of the conditions its nature makes it immune to.
        public readonly List<string> ListPassiveImmunity;
        // The abilities that spare it a wound as it stops dying, each once a day.
        public readonly List<string> ListSparedWoundName;
        // The flat check to target it is 1 harder while it is concealed or hidden: always, or in smoke and mist.
        public bool BlendsWhenConcealed;
        public bool BlendsInFog;
        // It can Take Cover in difficult terrain.
        public bool CoversInDifficultTerrain;
        // The reaction that has an enemy roll twice to target it while it is concealed. Empty for none.
        public string SeekerDazzleName;
        // The reaction that makes the flat check to target it harder while dim light or darkness conceals it, and by how much. Empty for none.
        public string ShadowReactionName;
        public int ShadowReactionAmount;
        // It saves before the other creatures of an area, whom its reaction can help or spare.
        public bool SavesFirstInAreas;
        // The damage dice of its enemies, and of what belongs to nobody, all show 1 against it.
        public bool TakesLeastDamage;
        // How it helps an ally beside it jump, with its reaction. Null for one that doesn't.
        public JumpBoost AllyJumpBoost;
        // The ally that helps it with the jump whose check it rolls. Null outside of that check, or without help.
        public PlayerCharacter JumpHelper;
        // The maneuvers it needs no free hand for, as those it makes with its tongue.
        public readonly List<string> ListHandlessManeuver;
        // It is only the likeness of a creature: it stands there, and nobody commands it.
        public bool IsDecoy;
        // False for a creature under control that has no enemy left to be sent against (ControlledCreature).
        public bool SidesWithController = true;
        // It is a being a spell called for a moment: it isn't quite there, and neither stops nor covers anything.
        public bool IsIncarnate;
        // It is an image a spell makes, which one can see through (IllusionExamination).
        public bool IsImage;
        // The spell that makes it take someone for what they aren't (SpellDeceit). Null for none.
        public ActiveSpell DeceivingSpell;
        // The image its spells start from. Null when they start from itself.
        public PlayerCharacter CastingImage;
        // The actions it has to use on this turn (LockedActions). Null when it is free.
        public LockedActions Locked;
        // The actions it used on its turn, or on the last one until the next starts, in their order.
        public readonly List<NamedAction> ListTurnAction;
        // It can Feint a creature within the range increment of a weapon it holds to throw.
        public bool FeintsWithThrownWeapons;
        // It can Disarm with Thievery, which leaves the creature open to its next attack.
        public bool DisarmsWithThievery;
        // Added to its checks to Recall Knowledge.
        public int RecallKnowledgeBonus;
        // The conditions the character found a way around for a time.
        private readonly List<SuspendedCondition> ListSuspendedCondition;
        // What its thrown weapons gain to their range increment, and the penalty of a throw for each increment beyond the first.
        public int ThrownRangeBonusFeet;
        public int ThrownIncrementPenalty;
        // How much lower the check penalty to Stealth of the armor it is trained in is.
        public int ArmorStealthReduction;
        // How much of its Speed it Crawls, in percent. 0 for the usual 5 feet.
        public int CrawlSpeedPercent;
        // It isn't off-guard for being prone.
        public bool GuardsWhileProne;
        public bool SneaksAtFullSpeed;
        // The multiple attack penalty of its attempts to Escape with some skills after one attack, doubled after more.
        private readonly Dictionary<string, int> DicEscapeAttackPenaltyBySkill;
        // How many times the usual distance its successful Long Jumps go, and whether its High Jumps go as high as a usual one goes far.
        public int LongJumpMultiplier = 1;
        public bool HighJumpsAsFar;
        // Its jumps that end beside a wall.
        public readonly WallHolds WallHolds;
        // How much of its Speed must go over the ground for its Strides in a straight line to cross water, in percent. Below 0 when they don't.
        private int WaterStrideGroundPercent = -1;
        // It can stop on the water it crosses.
        public bool StandsOnWater;
        // How many checks it makes each time it picks a lock.
        public int LockTries = 1;
        // The skills it can use without rolling.
        public readonly AssuredChecks AssuredChecks;
        // How it recalls what it knows about creatures.
        public readonly KnowledgeTraining KnowledgeTraining;
        // The skills it uses for actions that ask for others.
        private readonly List<SkillSubstitute> ListSkillSubstitute;
        // The scroll or the wand it fooled into working for it. Null for none.
        public TrickedItem FooledItem;
        // How it learns spells from writings: the minutes it takes, 0 for the usual hours, whether a success is a critical one, and after how many days it can try a spell it failed
        // to learn again, 0 for the next level only.
        public int StudyMinutes;
        public bool ImprovesStudySuccess;
        public int StudyRetryDays;
        // The skills it can roll for initiative instead of Perception, and the one it rolls in this fight. Empty for Perception.
        public readonly List<string> ListInitiativeSkill;
        public string InitiativeSkill;
        public int AthleticsManeuverSizeLimit = 1;
        public Weapon UnarmedAttack;
        private readonly HashSet<string> SetRoundUse;
        private int RoundOfUse;
        public int ActivityAttackCount = -1;
        // A success of the skill check the character is making against a creature is a critical one, as part of a feat.
        public bool ImprovesCheckSuccess;
        // If the check it is making against a creature still fails once rolled again, it can use this capability on the creature for free, as a question about it.
        public bool AsksAfterFailedCheck;
        public string AskingCapabilityPath = string.Empty;
        // The degree of the last skill check it made against a creature.
        public StrikeDegree LastCheckDegree;
        public int ManeuverAttackCount
        {
            get
            {
                if (ActivityAttackCount >= 0)
                {
                    return ActivityAttackCount;
                }
                return StrikesThisTurn;
            }
        }
        public Weapon Weapon;
        public Weapon OtherWeapon;
        private readonly Dictionary<Weapon, int> DicWeaponGripPenalty;
        // The creatures that saw the character Cast a Spell, for what they do to a known spellcaster.
        private readonly HashSet<PlayerCharacter> SetSpellWitness;
        // The last Strike of the character on its turn, hit or miss, for what follows it at once. Null once the character spends actions again.
        public StrikeContext LastStrike;
        // The move the action in progress is, or the last one was, and the one the action before it was. None for any other action, even one a move is a part of.
        public PlainMoves LastMove;
        public PlainMoves PreviousMove;
        // The spell the character cast with its last action this turn, and the animal its next one can start from. Null once the character spends actions again.
        public CastableSpell LastCast;
        public PlayerCharacter SpellConduit;
        // What its last action lets the character use for free, one of them in all. Empty once the character spends actions again.
        private readonly List<FreeActionOffer> ListFreeActionOffer;
        // The action the character can still use several times for free. Null for none.
        public RepeatedFreeAction RepeatedFreeAction;
        public bool HasShield;
        public WeaponVisual ShieldVisual;
        private readonly Dictionary<string, SpellcastingSource> DicSpellcastingSourceByName;
        // The source the character casts its slot spells and cantrips from, such as Sorcerer Spellcasting. Empty when the character has none.
        public string SlotSpellcastingSourceName;
        // The spell slots each source gives every day, such as the four 5th-rank slots of a 10th-level sorcerer or the slots of a divine font.
        // A requirement reads the counts of the last complete pass over the unlockables while the next pass reads them again.
        private readonly List<SpellSlotPool> ListSpellSlotPool;
        private readonly List<SpellSlotPool> ListReadSpellSlotPool;
        // The spells each named list holds, such as the curriculum of an arcane school or the heal spell of a healing font.
        // A list named after a source of spells holds the spells added to the spell list of that source, such as those a deity gives its clerics.
        private readonly Dictionary<string, List<string>> DicSpellPathsBySpellListName;
        // The slots any spell can use that are left today, by rank.
        public int[] Slots;
        // The slots left today that only the spells of a list can use, by rank.
        public readonly Dictionary<string, int[]> DicReservedSlotsBySpellListName;
        public CharacterCombatLoadout StartingCombatLoadout;
        // A character read from its file starts with its loadout and its daily preparations. A saved character keeps the state it was saved with.
        internal bool StartingStateApplied;
        public List<Trait> ListCombatTrait;
        public List<DamagePacket> Persistent;
        public PlayerCharacter Owner;
        // The weapon that fights on its own, for the attacker made for its turn (FreedWeapon.CreateStriker). Null for every creature.
        public FreedWeapon FreedWeapon;
        public bool SkipTurn;
        public string CreatureTrait = "";
        public int HandsFree = 2;
        public bool FarShot;
        // The extra feet per foot moved in difficult terrain the character never pays: 1 for difficult terrain, 2 for greater difficult terrain too.
        public int IgnoredMoveCost;
        // The ground that hurts those who cross it doesn't hurt the character.
        public bool IgnoresHazardousTerrain;
        // DC of the flat check that keeps a spell a reaction would disrupt. 0 for a character that loses it. Set again with the other passive bonuses.
        public int SteadyCastingDifficulty;
        // What its allies add to its next initiative roll, as a scout that warns them.
        public int InitiativeCircumstanceBonus;
        public int InitiativeCircumstancePenalty;
        // How close a creature must stand for the Strike of a reaction to be made at it with a ranged weapon, in feet. 0 when only a melee attack can be.
        public int RangedReactionFeet;
        public int SpeedPenaltyFeet;
        public int LeapFeet;
        public int DyingValue;
        // Set once the character gains the dying condition, until it regains consciousness: it can be stable in between.
        public bool HasBeenDying;
        public int Wounded;
        // The maximum Hit Points the character's draining conditions take away, as ConditionRules counts them.
        public int DrainedHitPoints;
        public bool Dead;
        // The round of its fight the character died in, and whether an effect killed it at once, as a death effect.
        public int DeathRound;
        public bool DiedOfKillingEffect;
        public double DyingRecoveryRemaining;
        public double PersistentDamageRemaining;
        public bool KnockedOut;
        public bool HiddenFromBattle;
        public Armor WornArmor;
        public Shield HeldShield;
        public bool IsInCombat;
        public bool InPractice;
        public int AC;
        public int DC;
        public string DCType;

        private CombatStance ActiveStance;
        // Bonuses of the active stance. The trait effects of a stance set them while the character is in it.
        // Read them through their getters, which first end a stance the character can no longer maintain.
        public StepAllowance StanceStepAllowance;
        public int StanceFeintBonus;
        public int StanceRangedArmor;
        public int StanceArmor;
        public int StanceDisarmBonus;
        public int StanceDisarmDefenseBonus;
        public int StanceDisarmSizeLimit;
        public bool StanceShotsGiveNoOpening;
        public bool StanceRaisesShield;
        public int StanceGrappleBonus;
        public int StanceEscapeDifficultyBonus;
        public int StanceItemArmor;
        public int StanceForcedMovementDefenseBonus;
        public int StanceSpeedPenaltyFeet;
        public JumpModifiers StanceJumpModifiers;
        public int StanceIgnoredTerrainFeet;
        private readonly List<StrikeOpening> ListStrikeOpening;
        public int StanceResistance;
        public int StanceResistanceFloor;
        public int StanceDefenseArmor;
        private string ActiveStancePath;
        // Where the character stood as it entered its stance, and the map that point is in.
        private Vector3 StanceStartPosition;
        private MapInfo StanceStartFrame;
        // The weapon its empty hand holds too, for one Strike only (WeaponGrip.JoinFreeHand). Null the rest of the time.
        public Weapon WeaponJoinedByFreeHand;
        private readonly Dictionary<string, int> DicRaisedDexterityCapByStancePath;
        private readonly Dictionary<string, int> DicArmorDexterityCapByStancePath;
        private readonly Dictionary<string, CombatStance> DicKnownStanceByCapabilityPath;
        // The spells the capabilities of the character cast.
        private readonly Dictionary<string, Spell> DicSpellByCapabilityPath;
        // One of its capabilities uses an action that isn't a spell but shares its rules, as a rage (Spell.IsAction).
        public bool HasClassActions;
        private readonly List<WeaponTraining> ListWeaponTraining;
        public readonly SpellSpecialties SpellSpecialties;
        private readonly List<string> ListMeleeStrikeSubstitutionTraitPath;
        private readonly List<string> ListMeleeStrikeSubstitutionWeaponPath;
        private readonly Dictionary<string, int> DicCooldownEndTurn;
        private readonly Dictionary<string, double> DicImmunityEndHour;
        // The temporary immunities that last some rounds of the encounter, by the turn of the character they end at.
        private readonly Dictionary<string, int> DicImmunityEndTurn;
        private readonly Dictionary<string, double> DicTimedCooldownEndHour;
        private int CooldownTurn;
        private readonly List<GrappleHold> ListGrappleHold;
        public int GrantedStrideFeet { get; internal set; }
        private readonly HashSet<Weapon> MissedStrikeWeapons;
        private readonly Dictionary<Weapon, WeaponStrikeHistory> DicStrikesByWeapon;
        // The weapons used since the last turn started, which the reactions of the round count for too.
        public readonly RoundStrikes RoundStrikes;
        public bool EnteredStanceThisTurn;
        // The whole action the character takes or took last on its turn, whose Strikes and moves are parts of it. Null until it takes one.
        public CreatureAction ActionInProgress;
        // The last action it started this turn, a part or a reaction included. Null before the first.
        public CreatureAction LatestAction;
        public readonly CreatureActionHistory ActionHistory;
        internal bool EnteredStanceAtInitiative;

        public OverworldEncounter CombatEncounter { get; internal set; }
        internal readonly CombatFall Fall;
        // True from the moment the creature drops until it lands.
        public bool IsFalling
        {
            get
            {
                return Fall.IsFalling;
            }
        }

        public EncounterFlight Flight;
        private readonly List<EncounterFlight> ListOtherFlight;
        public bool TookMoveAction;
        // How many move actions the character started, counted to tell one move action from the next, as for a zone that hurts once per move action.
        public int MoveActionsStarted;
        // The last move action it started is a Step, which grease doesn't make slip.
        public bool MovesCarefully;
        internal bool StartingMoveAction;
        public readonly FocusPool Focus;
        // The slots of a prepared caster and the spell prepared in each.
        public readonly PreparedSpells PreparedSlots;
        public readonly InnateSpellUses InnateUses;
        public readonly CombatTactics Tactics;

        public bool OffGuard
        {
            get
            {
                return HasFlag("Off-guard");
            }

            set
            {
                SetFlag("Off-guard", value);
            }
        }

        public PlayerCharacter OffGuardFrom
        {
            get
            {
                ActiveCondition Found = FindCondition("Off-guard");
                if (Found == null)
                {
                    return null;
                }
                else
                {
                    return Found.Source;
                }
            }
            set
            {
                if (value != null)
                {
                    SetFlag("Off-guard", true);
                }

                ActiveCondition Found = FindCondition("Off-guard");
                if (Found != null)
                {
                    Found.Source = value;
                    if (value != null)
                    {
                        Found.Clock = "Source";
                    }
                }
            }
        }

        public bool Prone
        {
            get
            {
                return HasFlag("Prone");
            }

            set
            {
                SetFlag("Prone", value);
            }
        }

        public bool Immobilized
        {
            get
            {
                return Grabbed || HasFlag("Immobilized");
            }
        }

        public bool Grabbed
        {
            get
            {
                return HasFlag("Grabbed") || HasGrappleHold(false);
            }

            set
            {
                SetFlag("Grabbed", value);
                if (!value)
                {
                    ListGrappleHold.Clear();
                }
            }
        }

        public int Frightened
        {
            get
            {
                return ConditionValue("Frightened");
            }

            set
            {
                SetConditionValue("Frightened", value);
            }
        }

        public int FrightenedFloor
        {
            get
            {
                return ConditionFloor("Frightened");
            }

            set
            {
                SetConditionFloor("Frightened", value);
            }
        }

        public int Enfeebled
        {
            get
            {
                return ConditionValue("Enfeebled");
            }

            set
            {
                SetConditionValue("Enfeebled", value);
            }
        }

        public bool Muzzled
        {
            get
            {
                return HasFlag("Muzzled");
            }

            set
            {
                SetFlag("Muzzled", value);
            }
        }

        public bool Charmed
        {
            get
            {
                return HasFlag("Charmed");
            }

            set
            {
                SetFlag("Charmed", value);
            }
        }

        public string Commanded
        {
            get
            {
                if (HasFlag("Commanded"))
                {
                    return "Halt";
                }
                else
                {
                    return "";
                }
            }

            set
            {
                SetFlag("Commanded", !string.IsNullOrEmpty(value));
            }
        }

        public bool Concealed
        {
            get
            {
                return HasFlag("Concealed");
            }

            set
            {
                SetFlag("Concealed", value);
            }
        }

        public int ResistanceFire
        {
            get
            {
                return Resistance("Fire");
            }

            set
            {
                SetResistance("Fire", value);
            }
        }

        public bool Dying
        {
            get
            {
                return DyingValue > 0;
            }

            set
            {
                if (value)
                {
                    if (DyingValue == 0)
                    {
                        DyingValue = 1;
                    }
                }
                else
                {
                    DyingValue = 0;
                }
            }
        }

        public bool Incapacitated => Dead || KnockedOut || Dying || Character.MaxHP > 0 && Character.CurrentHP <= 0;

        public List<Weapon> ListWeapon { get; internal set; }

        internal CharacterCombat(PlayerCharacter Character)
        {
            SetQuickenedCapabilityPath = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            SetSolitaryCapabilityPath = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            SetFreeFirstActionPath = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ListFreeActionTraitPath = new List<string>();
            ListTurnAction = new List<NamedAction>();
            CastsThisTurn = new TurnCasts();
            Breath = new CreatureBreath(Character);
            ListPassiveSense = new List<ActiveSpellSense>();
            ListPersistentTolerance = new List<PersistentTolerance>();
            ListTreatmentAid = new List<TreatmentAid>();
            ListPatientCare = new List<AfflictionCare>();
            DicSofteningByConditionName = new Dictionary<string, int>();
            DicRestRecoveryByConditionName = new Dictionary<string, int>();
            DicDecreaseByConditionName = new Dictionary<string, int>();
            ListFreeActionOffer = new List<FreeActionOffer>();
            Focus = new FocusPool();
            PreparedSlots = new PreparedSpells(Character);
            InnateUses = new InnateSpellUses();
            Tactics = new CombatTactics();
            Fall = new CombatFall();
            DicRaisedDexterityCapByStancePath = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicArmorDexterityCapByStancePath = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicKnownStanceByCapabilityPath = new Dictionary<string, CombatStance>(StringComparer.OrdinalIgnoreCase);
            DicSpellByCapabilityPath = new Dictionary<string, Spell>(StringComparer.OrdinalIgnoreCase);
            ListWeaponTraining = new List<WeaponTraining>();
            SpellSpecialties = new SpellSpecialties();
            ListManeuverSkill = new List<ManeuverSkill>();
            ListMeleeStrikeSubstitutionTraitPath = new List<string>();
            ListMeleeStrikeSubstitutionWeaponPath = new List<string>();
            ListDiscountedCapabilityTraitPath = new List<string>();
            DicCooldownEndTurn = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicImmunityEndHour = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            DicImmunityEndTurn = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicTimedCooldownEndHour = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            ListGrappleHold = new List<GrappleHold>();
            SetRoundUse = new HashSet<string>(StringComparer.Ordinal);
            MissedStrikeWeapons = new HashSet<Weapon>();
            ListStrikeOpening = new List<StrikeOpening>();
            ListWeaponReach = new List<WeaponReach>();
            ListWeaponFamiliarity = new List<WeaponFamiliarity>();
            ListSecuredWeaponPath = new List<string>();
            ListPassiveRollBonus = new List<PassiveRollBonus>();
            ListCheckImprovement = new List<CheckImprovement>();
            ListOpponentCheckChange = new List<OpponentCheckChange>();
            ListPassiveImmunity = new List<string>();
            ListSparedWoundName = new List<string>();
            SeekerDazzleName = string.Empty;
            ShadowReactionName = string.Empty;
            ListHandlessManeuver = new List<string>();
            ListSeekBonus = new List<SeekBonus>();
            ListRunningSpeed = new List<RunningSpeed>();
            ListCoverTerrain = new List<NaturalSurroundings.Terrains>();
            ListInitiativeSkill = new List<string>();
            AssuredChecks = new AssuredChecks(Character);
            KnowledgeTraining = new KnowledgeTraining();
            ListSkillSubstitute = new List<SkillSubstitute>();
            DicEscapeAttackPenaltyBySkill = new Dictionary<string, int>(StringComparer.Ordinal);
            WallHolds = new WallHolds();
            ListIgnoredTerrainTraitPath = new List<string>();
            SpaceSharing = new SpaceSharing();
            ListSuspendedCondition = new List<SuspendedCondition>();
            ListOpeningConditionName = new List<string>();
            ListUnderstandingTraitPath = new List<string>();
            ThrownIncrementPenalty = PracticeMath.IncrementPenalty;
            InitiativeSkill = string.Empty;
            DicWeaponGripPenalty = new Dictionary<Weapon, int>();
            DicStrikesByWeapon = new Dictionary<Weapon, WeaponStrikeHistory>();
            RoundStrikes = new RoundStrikes();
            ActionHistory = new CreatureActionHistory();
            this.Character = Character;
            DicSaveOutcomeChange = new Dictionary<string, Dictionary<StrikeDegree, SavingThrowResult>>(StringComparer.OrdinalIgnoreCase);
            DicSaveStatusBonus = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicReliefByConditionName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            ListOtherFlight = new List<EncounterFlight>();
            Conditions = new List<ActiveCondition>();
            ListHurtThisTurn = new List<PlayerCharacter>();
            SetSpellWitness = new HashSet<PlayerCharacter>();
            ExtraReactions = new ExtraReactions();
            GrantedReactions = new GrantedReactions();
            SightTraining = new SightTraining();
            AddedActionTraits = new AddedActionTraits();
            CheckTraits = new CheckTraits();
            ListCheckFortuneTraitPath = new List<string>();
            ListCheckWorth = new List<CheckWorth>();
            ListManeuverAttackPenalty = new List<ManeuverAttackPenalty>();
            WildSkills = new WildSkills(Character);
            ListCompanionCastShare = new List<CompanionCastShare>();
            ListAnyCreatureKnowledgeSkillPath = new List<string>();
            RememberedCreatures = new RememberedCreatures();
            Defenses = new List<TypedDefense>();
            DicSpellcastingSourceByName = new Dictionary<string, SpellcastingSource>(StringComparer.OrdinalIgnoreCase);
            SlotSpellcastingSourceName = "";
            ListSpellSlotPool = new List<SpellSlotPool>();
            ListReadSpellSlotPool = new List<SpellSlotPool>();
            DicSpellPathsBySpellListName = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            Slots = new int[11];
            DicReservedSlotsBySpellListName = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
            ListCombatTrait = new List<Trait>();
            Persistent = new List<DamagePacket>();
        }

        public void Equip(Weapon Weapon)
        {
            if (!Character.Inventory.CanEquipWeapon(Weapon))
            {
                Character.Logs.AddLog("Cannot equip " + Weapon.Name + ": maximum Bulk exceeded.");
                return;
            }

            if (this.Weapon != Weapon)
            {
                ClearWeaponGripPenalty(this.Weapon);
            }
            ClearWeaponGripPenalty(OtherWeapon);
            Character.Combat.Weapon = Weapon;
            GetActiveStance();
            OtherWeapon = null;
            if (ListWeapon == null)
            {
                ListWeapon = new List<Weapon>();
            }

            ListWeapon.Clear();
            if (Weapon != null)
            {
                ListWeapon.Add(Weapon);
            }

            WeaponGrip.Settle(Character, Weapon);
            Character.Animation.PrepareWeaponClips();
        }

        public void Hold(Weapon Weapon)
        {
            if (!Character.Inventory.CanCarryAdditionalWeapon(Weapon))
            {
                Character.Logs.AddLog("Cannot carry " + Weapon.Name + ": maximum Bulk exceeded.");
                return;
            }

            if (ListWeapon == null)
            {
                ListWeapon = new List<Weapon>();
            }

            if (Weapon != null)
            {
                ListWeapon.Add(Weapon);
                if (Character.Combat.Weapon == null)
                {
                    Character.Combat.Weapon = Weapon;
                }
                else if (OtherWeapon == null)
                {
                    OtherWeapon = Weapon;
                }

                WeaponGrip.Settle(Character, Weapon);
            }
            Character.Animation.PrepareWeaponClips();
        }

        // Puts a carried weapon in the main hand and first in the carried list. The weapon it replaces goes to the other hand when the new one
        // came from there.
        public void HoldAsPrimary(Weapon CarriedWeapon)
        {
            ClearWeaponGripPenalty(Weapon);
            ClearWeaponGripPenalty(OtherWeapon);
            if (OtherWeapon == CarriedWeapon)
            {
                OtherWeapon = Weapon;
            }
            Weapon = CarriedWeapon;
            ListWeapon.Remove(CarriedWeapon);
            ListWeapon.Insert(0, CarriedWeapon);
            WeaponGrip.Settle(Character, CarriedWeapon);
            GetActiveStance();
            Character.Animation.PrepareWeaponClips();
        }

        // Takes a carried weapon away. The other hand's weapon moves to the main hand when the main one goes.
        public void DiscardWeapon(Weapon CarriedWeapon)
        {
            ClearWeaponGripPenalty(CarriedWeapon);
            ListWeapon.Remove(CarriedWeapon);
            if (Weapon == CarriedWeapon)
            {
                Weapon = OtherWeapon;
                OtherWeapon = null;
            }
            else if (OtherWeapon == CarriedWeapon)
            {
                OtherWeapon = null;
            }

            WeaponGrip.Settle(Character, null);
            GetActiveStance();
            Character.ActiveSpells.EndSpellsOnReleasedWeapon(CarriedWeapon);
            Character.Animation.PrepareWeaponClips();
        }

        public bool IsHoldingWeapon(Weapon HeldWeapon)
        {
            return HeldWeapon != null && HeldWeapon.WeaponCategory != Weapon.WeaponCategories.Unarmed && (HeldWeapon == Weapon || HeldWeapon == OtherWeapon);
        }

        // The weapon in the main hand first.
        public List<Weapon> GetHeldWeapons()
        {
            List<Weapon> ListHeldWeapon = new List<Weapon>();
            if (IsHoldingWeapon(Weapon))
            {
                ListHeldWeapon.Add(Weapon);
            }

            if (OtherWeapon != Weapon && IsHoldingWeapon(OtherWeapon))
            {
                ListHeldWeapon.Add(OtherWeapon);
            }

            return ListHeldWeapon;
        }

        // The hands that hold the weapon now.
        public int CountHandsOn(Weapon HeldWeapon)
        {
            if (WeaponGrip.IsWorn(HeldWeapon))
            {
                return 0;
            }

            if (HeldWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                return 2;
            }

            return 1;
        }

        public int GetFreeHandCount()
        {
            return Math.Max(0, 2 - WeaponGrip.CountBusyHands(Character));
        }

        public int GetWeaponGripPenalty(Weapon HeldWeapon)
        {
            if (IsHoldingWeapon(HeldWeapon) && DicWeaponGripPenalty.TryGetValue(HeldWeapon, out int Penalty))
            {
                return Penalty;
            }
            return 0;
        }

        public void RaiseWeaponGripPenalty(Weapon HeldWeapon, int Penalty)
        {
            if (IsHoldingWeapon(HeldWeapon) && Penalty > GetWeaponGripPenalty(HeldWeapon))
            {
                DicWeaponGripPenalty[HeldWeapon] = Penalty;
            }
        }

        public void ClearWeaponGripPenalty(Weapon HeldWeapon)
        {
            if (HeldWeapon != null)
            {
                DicWeaponGripPenalty.Remove(HeldWeapon);
            }
        }

        public void RemoveHeldWeapon(Weapon HeldWeapon)
        {
            ClearWeaponGripPenalty(HeldWeapon);
            if (ListWeapon != null)
            {
                ListWeapon.Remove(HeldWeapon);
            }
            if (HeldWeapon == Weapon)
            {
                Weapon = OtherWeapon;
            }
            OtherWeapon = null;
            WeaponGrip.Settle(Character, null);
            GetActiveStance();
            Character.ActiveSpells.EndSpellsOnReleasedWeapon(HeldWeapon);
        }

        // A weapon the character carries out of its hands is gone, as one that falls as it is drawn.
        public void LoseCarriedWeapon(Weapon CarriedWeapon)
        {
            ListWeapon.Remove(CarriedWeapon);
            GetActiveStance();
            Character.ActiveSpells.EndSpellsOnReleasedWeapon(CarriedWeapon);
        }

        // The weapon leaves the hand that holds it and stays among those the character carries, as one thrown or put away.
        public void ReleaseWeapon(Weapon HeldWeapon)
        {
            ClearWeaponGripPenalty(HeldWeapon);
            if (ListWeapon == null)
            {
                ListWeapon = new List<Weapon>();
            }

            if (!ListWeapon.Contains(HeldWeapon))
            {
                ListWeapon.Add(HeldWeapon);
            }

            if (Weapon == HeldWeapon)
            {
                Weapon = OtherWeapon;
                OtherWeapon = null;
            }
            else
            {
                OtherWeapon = null;
            }

            WeaponGrip.Settle(Character, null);
        }

        // A weapon the character carries comes to its free hands, as one it catches or draws. False when they aren't free.
        public bool TakeInHand(Weapon CarriedWeapon)
        {
            if (WeaponGrip.CountUsableHands(Character) < CarriedWeapon.GetRequiredHandCount() || Character.CurrentHP <= 0)
            {
                return false;
            }

            WeaponGrip.MakeRoom(Character, CarriedWeapon);
            if (Weapon == null || Weapon.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                Weapon = CarriedWeapon;
            }
            else
            {
                OtherWeapon = CarriedWeapon;
            }

            WeaponGrip.Settle(Character, CarriedWeapon);
            return true;
        }

        internal void PickUpHeldWeapon(Weapon PickedUpWeapon)
        {
            if (Weapon != null && Weapon.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                Weapon = OtherWeapon;
                OtherWeapon = null;
            }
            if (OtherWeapon != null && OtherWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                OtherWeapon = null;
            }

            WeaponGrip.MakeRoom(Character, PickedUpWeapon);
            Hold(PickedUpWeapon);
            GetActiveStance();
        }

        public bool EquipArmor(Armor Armor)
        {
            if (BodyArmor != null || !Character.Inventory.CanEquipArmor(Armor))
            {
                return false;
            }

            WornArmor = Armor;
            GetActiveStance();
            Character.RefreshPassiveBonuses();
            WriteCombatScores();
            return true;
        }

        public CombatStance GetActiveStance()
        {
            if (ActiveStance != null && (Character.CurrentHP <= 0 || KnockedOut || !ActiveStance.CanMaintain(Character)))
            {
                EndStance();
            }
            return ActiveStance;
        }

        /// <summary>
        /// The passive bonuses are applied again so the trait effects of the stance set its bonuses.
        /// </summary>
        internal void EnterStance(CombatStance Stance, string StancePath)
        {
            StanceResistanceFloor = 0;
            Character.ActiveSpells.EndSpellsWithStance();
            ActiveStance = Stance;
            ActiveStancePath = StancePath;
            StanceStartPosition = Character.Position;
            StanceStartFrame = CombatFrame.FrameOf(Character);
            EnteredStanceThisTurn = true;
            Character.RefreshPassiveBonuses();
            if (StanceRaisesShield)
            {
                ShieldBlock.Raise(Character);
            }
        }

        public void EndStance()
        {
            StanceResistanceFloor = 0;
            ActiveStance = null;
            ActiveStancePath = null;
            ClearStanceBonuses();
            Character.ActiveSpells.EndSpellsWithStance();
            Character.ActiveSpells.EndSpellsWithoutNeededWeapons();
        }

        // Ends a stance that keeps the character in place once it stands somewhere else, by a move of its own, a push or a teleportation.
        public void EndStanceOnMove()
        {
            CombatStance Stance = GetActiveStance();
            if (Stance == null || !Stance.EndsOnMove)
            {
                return;
            }

            Vector3 Moved = CombatFrame.PositionIn(Character, StanceStartFrame) - StanceStartPosition;
            if (Moved.Length() > PracticeMath.ToUnits(2.5f))
            {
                EndStance();
            }
        }

        /// <summary>
        /// Removes the bonuses the trait effects of a stance set while the character is in it.
        /// </summary>
        internal void ClearStanceBonuses()
        {
            StanceStepAllowance = default;
            StanceFeintBonus = 0;
            StanceRangedArmor = 0;
            StanceArmor = 0;
            StanceDisarmBonus = 0;
            StanceDisarmDefenseBonus = 0;
            StanceDisarmSizeLimit = 0;
            StanceShotsGiveNoOpening = false;
            StanceRaisesShield = false;
            StanceResistance = 0;
            StanceGrappleBonus = 0;
            StanceEscapeDifficultyBonus = 0;
            StanceItemArmor = 0;
            StanceForcedMovementDefenseBonus = 0;
            StanceSpeedPenaltyFeet = 0;
            StanceJumpModifiers = default;
            StanceIgnoredTerrainFeet = 0;
            DicArmorDexterityCapByStancePath.Clear();
        }

        public int GetStanceGrappleBonus()
        {
            GetActiveStance();
            return StanceGrappleBonus;
        }

        public int GetStanceEscapeDifficultyBonus()
        {
            GetActiveStance();
            return StanceEscapeDifficultyBonus;
        }

        public ActiveCondition GetEscapableCondition()
        {
            foreach (ActiveCondition Condition in Conditions)
            {
                if (Condition.EscapeDifficulty > 0)
                {
                    return Condition;
                }
            }
            return null;
        }

        internal int GetStanceRangedArmor()
        {
            GetActiveStance();
            return StanceRangedArmor;
        }

        public int GetStanceArmor()
        {
            GetActiveStance();
            return StanceArmor;
        }

        public int GetStanceDisarmBonus()
        {
            GetActiveStance();
            return StanceDisarmBonus;
        }

        public int GetStanceDisarmDefenseBonus()
        {
            GetActiveStance();
            return StanceDisarmDefenseBonus;
        }

        public int GetStanceDisarmSizeLimit()
        {
            GetActiveStance();
            return StanceDisarmSizeLimit;
        }

        public bool GivesOpeningWithShots()
        {
            GetActiveStance();
            return !StanceShotsGiveNoOpening;
        }

        // True when the stance of the character holds its shield raised from turn to turn.
        public bool KeepsShieldRaised()
        {
            GetActiveStance();
            return StanceRaisesShield || Character.ActiveSpells.HasStandingShield();
        }

        /// <summary>
        /// Resistance to all damage of the active stance. The floor an ability sets raises that resistance; it gives none to a stance without one.
        /// </summary>
        public int GetStanceResistance()
        {
            GetActiveStance();
            if (StanceResistance <= 0)
            {
                return 0;
            }

            return Math.Max(StanceResistance, StanceResistanceFloor);
        }

        // True when the character can contest the move of an opponent now.
        public bool CanContestMovement()
        {
            return !PreventsActions() && !WaitsForActionRecovery();
        }

        public JumpModifiers GetJumpModifiers()
        {
            GetActiveStance();
            return StanceJumpModifiers;
        }

        public bool IsInStance(string StancePath)
        {
            if (string.IsNullOrEmpty(StancePath))
            {
                return false;
            }
            return IncludesStancePath(GetActiveStance(), StancePath);
        }

        private bool IncludesStancePath(CombatStance Stance, string StancePath)
        {
            return Stance != null && (string.Equals(ActiveStancePath, StancePath, StringComparison.OrdinalIgnoreCase) || GetStanceComponent(Stance, StancePath) != null);
        }

        public Weapon GetStanceStrikeWeapon(string StancePath)
        {
            CombatStance Stance = GetActiveStance();
            if (Stance == null)
            {
                return null;
            }
            if (string.Equals(ActiveStancePath, StancePath, StringComparison.OrdinalIgnoreCase))
            {
                return Stance.GetStrikeWeapon(Character);
            }
            CombatStance Component = GetStanceComponent(Stance, StancePath);
            if (Component != null)
            {
                return Component.GetStrikeWeapon(Character);
            }
            return null;
        }

        private CombatStance GetStanceComponent(CombatStance Stance, string StancePath)
        {
            if (Stance.ListComponent != null)
            {
                foreach (CharacterCapability Component in Stance.ListComponent)
                {
                    if (string.Equals(Component.RelativePath, StancePath, StringComparison.OrdinalIgnoreCase))
                    {
                        return GetKnownStance(Component);
                    }
                }
            }
            return null;
        }

        public void ClearKnownStances()
        {
            DicKnownStanceByCapabilityPath.Clear();
        }

        /// <summary>
        /// Records the stance a capability of the character lets it enter. A stance effect calls it when the character receives the capability.
        /// </summary>
        public void AddKnownStance(CharacterCapability StanceCapability, CombatStance Stance)
        {
            if (!DicKnownStanceByCapabilityPath.ContainsKey(StanceCapability.RelativePath))
            {
                DicKnownStanceByCapabilityPath.Add(StanceCapability.RelativePath, Stance);
            }
        }

        /// <summary>
        /// The stance the capability lets the character enter, or null when the capability is not a stance the character knows.
        /// </summary>
        public CombatStance GetKnownStance(CharacterCapability StanceCapability)
        {
            DicKnownStanceByCapabilityPath.TryGetValue(StanceCapability.RelativePath, out CombatStance KnownStance);

            return KnownStance;
        }

        public void ClearSpellCapabilities()
        {
            DicSpellByCapabilityPath.Clear();
            HasClassActions = false;
        }

        /// <summary>
        /// Records that a capability of the character casts the spell. An effect that casts a spell calls it when the character receives the capability.
        /// </summary>
        public void AddSpellCapability(CharacterCapability SpellCapability, Spell CastSpell)
        {
            DicSpellByCapabilityPath[SpellCapability.RelativePath] = CastSpell;
        }

        /// <summary>
        /// Whether the capability casts a spell the character knows or the spell a carried item holds.
        /// </summary>
        public bool CastsSpell(CharacterCapability ActiveCapability)
        {
            return ActiveCapability.SourceItemSpell != null || DicSpellByCapabilityPath.ContainsKey(ActiveCapability.RelativePath);
        }

        // What the character does with the capability: cast a spell, or anything else, as a rage.
        public CreatureAction.Kinds GetActionKind(CharacterCapability ActiveCapability)
        {
            Spell CapabilitySpell;
            if (ActiveCapability.SourceItemSpell != null || (DicSpellByCapabilityPath.TryGetValue(ActiveCapability.RelativePath, out CapabilitySpell) && !CapabilitySpell.IsAction()))
            {
                return CreatureAction.Kinds.Spell;
            }

            return CreatureAction.Kinds.Other;
        }

        // True for a capability used on the character's own turn that costs its reaction instead of actions, as playing a pipe that points out a foe.
        public bool CostsReaction(CharacterCapability ActiveCapability)
        {
            Spell CapabilitySpell;
            return DicSpellByCapabilityPath.TryGetValue(ActiveCapability.RelativePath, out CapabilitySpell) && CharacterReaction.IsWithoutTrigger(CapabilitySpell);
        }

        // What the character lacks for the reaction, the Strikes or the moves of the spell the capability casts, when it could cast it otherwise. Empty when nothing is missing, or when
        // something else keeps it from casting the spell.
        public string GetSpellActionError(CharacterCapability ActiveCapability)
        {
            Spell CapabilitySpell;
            DicSpellByCapabilityPath.TryGetValue(ActiveCapability.RelativePath, out CapabilitySpell);
            if (CapabilitySpell == null || ActionsLeft < GetDiscountedActionCost(ActiveCapability))
            {
                return string.Empty;
            }

            if (CostsReaction(ActiveCapability) && !CombatEncounter.Fight.HasReaction(Character, CapabilitySpell.Name))
            {
                return "You have no reaction left.";
            }

            if (CapabilitySpell.CastingTime != Spell.CastingTimes.Actions)
            {
                return string.Empty;
            }

            CastableSpell SpellToCast = new CastableSpell(Character, CapabilitySpell);
            if (!SpellToCast.CanCast())
            {
                return string.Empty;
            }

            return SpellToCast.GetUserActionError(ActiveCapability.ActionCost);
        }

        public IEnumerable<Weapon> GetStanceWeapons()
        {
            CombatStance Stance = GetActiveStance();
            if (Stance == null)
            {
                yield break;
            }
            Weapon MainWeapon = Stance.GetStrikeWeapon(Character);
            if (MainWeapon != null)
            {
                yield return MainWeapon;
            }

            Weapon SecondWeapon = Stance.GetSecondWeapon(Character);
            if (SecondWeapon != null)
            {
                yield return SecondWeapon;
            }

            if (Stance.ListComponent != null && !Stance.RestrictsStrikes)
            {
                foreach (CharacterCapability Component in Stance.ListComponent)
                {
                    Weapon ComponentWeapon = GetKnownStance(Component).GetStrikeWeapon(Character);
                    if (ComponentWeapon != null && ComponentWeapon != MainWeapon)
                    {
                        yield return ComponentWeapon;
                    }
                }
            }
        }

        public void RaiseStanceDexterityCap(string StancePath, int Cap)
        {
            if (!DicRaisedDexterityCapByStancePath.TryGetValue(StancePath, out int CurrentCap) || Cap > CurrentCap)
            {
                DicRaisedDexterityCapByStancePath[StancePath] = Cap;
            }
        }

        internal void ClearStanceDexterityCaps()
        {
            DicRaisedDexterityCapByStancePath.Clear();
        }

        public void PrepareSpellResistanceBypass(SpellResistanceBypass Bypass)
        {
            PendingSpellResistanceBypass = Bypass;
        }

        /// <summary>
        /// The next capability that has every listed trait and costs two actions or more costs fewer actions.
        /// </summary>
        public void PrepareCapabilityActionDiscount(List<string> ListCapabilityTraitPath, int Discount)
        {
            ListDiscountedCapabilityTraitPath.Clear();
            ListDiscountedCapabilityTraitPath.AddRange(ListCapabilityTraitPath);
            CapabilityActionDiscount = Discount;
        }

        /// <summary>
        /// The actions the capability costs the character now: none for one that is free as the first action of the turn, or its cost with the prepared discount when the
        /// capability has every discounted trait.
        /// </summary>
        public int GetDiscountedActionCost(CharacterCapability Capability)
        {
            if (IsFreeByTrait(Capability) || (!HasActedThisTurn && SetFreeFirstActionPath.Contains(Capability.RelativePath)))
            {
                return 0;
            }

            if (NextSpellQuickening != null)
            {
                Spell CapabilitySpell;
                DicSpellByCapabilityPath.TryGetValue(Capability.RelativePath, out CapabilitySpell);
                if (NextSpellQuickening.Quickens(Character, CapabilitySpell))
                {
                    return Math.Max(1, Capability.ActionCost - NextSpellQuickening.Actions);
                }
            }

            if (Capability.ActionCost <= 1 || CapabilityActionDiscount <= 0)
            {
                return Capability.ActionCost;
            }

            foreach (string DiscountedTraitPath in ListDiscountedCapabilityTraitPath)
            {
                if (!Capability.HasTraitAsset(DiscountedTraitPath))
                {
                    return Capability.ActionCost;
                }
            }

            return Math.Max(1, Capability.ActionCost - CapabilityActionDiscount);
        }

        // The character can use an action for free on one creature until it does anything else. A later offer of the action on the creature replaces it.
        public void OfferFreeAction(FreeActionOffer Offer)
        {
            for (int O = ListFreeActionOffer.Count - 1; O >= 0; O--)
            {
                if (ListFreeActionOffer[O].CapabilityPath == Offer.CapabilityPath && ListFreeActionOffer[O].Target == Offer.Target)
                {
                    ListFreeActionOffer.RemoveAt(O);
                }
            }

            ListFreeActionOffer.Add(Offer);
        }

        public void CloseFreeActionOffer(FreeActionOffer Offer)
        {
            ListFreeActionOffer.Remove(Offer);
        }

        public bool HasFreeActionOffer()
        {
            return ListFreeActionOffer.Count > 0;
        }

        // True when the character can use the capability for free on the creature.
        public bool HasFreeActionOffer(string CapabilityPath, PlayerCharacter Target)
        {
            foreach (FreeActionOffer OpenOffer in ListFreeActionOffer)
            {
                if (OpenOffer.CapabilityPath == CapabilityPath && OpenOffer.Target == Target)
                {
                    return true;
                }
            }

            return false;
        }

        // The offer to use the capability for free on the creature. Null for none.
        public FreeActionOffer GetFreeActionOffer(CharacterCapability Capability, PlayerCharacter Target)
        {
            foreach (FreeActionOffer OpenOffer in ListFreeActionOffer)
            {
                if (OpenOffer.CapabilityPath == Capability.RelativePath && OpenOffer.Target == Target)
                {
                    return OpenOffer;
                }
            }

            return null;
        }

        // True when the character can use the capability for free on one creature.
        public bool IsOfferedForFree(CharacterCapability Capability)
        {
            foreach (FreeActionOffer OpenOffer in ListFreeActionOffer)
            {
                if (OpenOffer.CapabilityPath == Capability.RelativePath)
                {
                    return true;
                }
            }

            return false;
        }

        // The capability costs nothing as the first action of a turn, as a hunter that sizes up its prey at a glance.
        public void MakeFreeAsFirstAction(string CapabilityPath)
        {
            SetFreeFirstActionPath.Add(CapabilityPath);
        }

        public void ClearFreeFirstActions()
        {
            SetFreeFirstActionPath.Clear();
            ListFreeActionTraitPath.Clear();
        }

        // The single actions with the trait cost nothing.
        public void MakeTraitFree(string TraitPath)
        {
            ListFreeActionTraitPath.Add(TraitPath);
        }

        private bool IsFreeByTrait(CharacterCapability Capability)
        {
            foreach (string FreeTraitPath in ListFreeActionTraitPath)
            {
                bool HasFreeTrait = Capability.HasTraitAsset(FreeTraitPath)
                    || (Capability.SourceItem != null && SaveEffect.HasTraitName(Capability.SourceItem.ListTraitsRelativePath, FreeTraitPath));
                if (Capability.ActionCost == 1 && HasFreeTrait)
                {
                    return true;
                }
            }

            return false;
        }

        // The last Strike of the character when it was a melee one that hit. Null otherwise.
        public StrikeContext GetLandedMeleeStrike()
        {
            if (LastStrike == null || LastStrike.Ranged || !LastStrike.Roll.Hit)
            {
                return null;
            }

            return LastStrike;
        }

        public void RememberSpellWitnesses(Skirmish Fight)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Character && EncounterAwareness.GetDetectionState(Fight, Combatant, Character) == EncounterAwareness.DetectionStates.Observed)
                {
                    SetSpellWitness.Add(Combatant);
                }
            }
        }

        public bool WasSeenCasting(PlayerCharacter Witness)
        {
            return SetSpellWitness.Contains(Witness);
        }

        // The Strike an effect that comes after one follows: the last one its user made since it began, or else the one the action itself follows.
        public StrikeContext GetStrikeFollowed(StrikeContext FollowedStrike)
        {
            if (LastStrike != null)
            {
                return LastStrike;
            }

            return FollowedStrike;
        }

        internal void ClearNextActionEffects()
        {
            PendingSpellResistanceBypass = null;
            PreviousMove = LastMove;
            LastMove = PlainMoves.None;
            LastStrike = null;
            LastCast = null;
            LastCastRecord = null;
            NextSpellshape = null;
            NextSpellQuickening = null;
            NextSpellRankChange = null;
            SpellConduit = null;
            ListFreeActionOffer.Clear();
            RepeatedFreeAction = null;
            ListDiscountedCapabilityTraitPath.Clear();
            CapabilityActionDiscount = 0;
        }

        // The character starts to move. A move that is a part of another action, or that it is granted, is not an action of its own.
        public void NotePlainMove(bool IsStride, bool IsLeap)
        {
            LastMove = PlainMoves.None;
            if (GrantedMoveQueue.GetMoveOf(Character) != null)
            {
                return;
            }

            if (IsLeap)
            {
                LastMove = PlainMoves.Leap;
            }
            else if (IsStride)
            {
                LastMove = PlainMoves.Stride;
            }
        }

        // An action other than one that keeps its user unseen, such as a Step: every combatant knows the character's space again.
        public void SpendEncounterActions(int Cost)
        {
            SpendStealthyEncounterActions(Cost);
            if (CombatEncounter != null)
            {
                CombatEncounter.Fight.Awareness.RevealActing(CombatEncounter.Fight, Character);
            }
        }

        // The actions of one that keeps its user hidden or undetected, as a Step. A spell its previous hostile action ends, such as invisibility, ends first.
        public void SpendStealthyEncounterActions(int Cost)
        {
            Character.ActiveSpells.EndSpellsAfterHostileAction();
            ActionsLeft -= Cost;
            HasActedThisTurn = true;
            ClearNextActionEffects();
        }

        // A combatant starts its turn with 3 actions, and a minion is given 2 when its master commands it. Quickened, from an ability or a condition, adds one.
        internal void StartEncounterActions(int BaseActions, bool PlayerChoosesActionLoss)
        {
            LastCast = null;
            LastCastRecord = null;
            TurnCastRecord = null;
            NextSpellshape = null;
            NextSpellQuickening = null;
            NextSpellRankChange = null;
            SpellConduit = null;
            ListFreeActionOffer.Clear();
            RepeatedFreeAction = null;
            HasActedThisTurn = false;
            HasCompletedActions = false;
            OnlyActionTraitPath = string.Empty;
            ActionInProgress = null;
            HasOnlySolitaryActions = false;
            LatestAction = null;
            bool HasQuickenedAction = QuickenedStride || QuickenedStrike || SetQuickenedCapabilityPath.Count > 0 || ConditionRules.HasQuickenedCondition(Character) || HoldsQuickeningWeapon();
            int AvailableActions = BaseActions + Convert.ToInt32(HasQuickenedAction);
            int LostActions = ConsumeActionLoss(AvailableActions);
            QuickenedActionLeft = HasQuickenedAction && LostActions == 0;
            ChoosingQuickenedActionLoss = PlayerChoosesActionLoss && HasQuickenedAction && LostActions > 0 && LostActions < AvailableActions;
            ActionsLeft = AvailableActions - LostActions - Convert.ToInt32(QuickenedActionLeft);
            if (PreventsActions())
            {
                ActionsLeft = 0;
                QuickenedActionLeft = false;
                ChoosingQuickenedActionLoss = false;
            }
        }

        // The companion that lives by its life starts the turn with it: they have the same actions, less what the worse of the two loses, and one extra action at most
        // when they are quickened.
        public void StartSharedTurn(CharacterCombat CompanionCombat, int BaseActions)
        {
            CompanionCombat.StartEncounterActions(BaseActions, false);
            if (!CompanionCombat.PreventsActions())
            {
                ActionsLeft = Math.Min(ActionsLeft, CompanionCombat.ActionsLeft);
            }

            CompanionCombat.ActionsLeft = 0;
            if (QuickenedActionLeft)
            {
                CompanionCombat.QuickenedActionLeft = false;
            }
        }

        // Its turn is over once what it is doing is.
        public void LoseRemainingActions()
        {
            ActionsLeft = 0;
            QuickenedActionLeft = false;
        }

        internal void ChooseActionToKeep(bool KeepQuickened)
        {
            if (KeepQuickened)
            {
                ActionsLeft--;
                QuickenedActionLeft = true;
            }
            ChoosingQuickenedActionLoss = false;
        }

        public void GrantQuickenedActions(bool AllowsStride, bool AllowsStrike, IReadOnlyList<string> ListCapabilityPath)
        {
            QuickenedStride |= AllowsStride;
            QuickenedStrike |= AllowsStrike;
            foreach (string CapabilityPath in ListCapabilityPath)
            {
                SetQuickenedCapabilityPath.Add(CapabilityPath);
            }
        }

        internal void ClearQuickenedActions()
        {
            QuickenedStride = false;
            QuickenedStrike = false;
            SetQuickenedCapabilityPath.Clear();
        }

        internal bool CanSpendQuickenedStride(int Cost)
        {
            return Cost > 0 && QuickenedActionLeft && (QuickenedStride || ConditionRules.AllowsQuickenedAction(Character, "Stride"));
        }

        public bool CanSpendQuickenedCapability(CharacterCapability Capability)
        {
            return Capability.ActionCost > 0 && QuickenedActionLeft
                && (SetQuickenedCapabilityPath.Contains(Capability.RelativePath) || ConditionRules.AllowsQuickenedAction(Character, Capability.RelativePath));
        }

        // True when the extra action can be spent on a Strike with one of the attacks of the character.
        public bool CanSpendQuickenedStrike()
        {
            return QuickenedActionLeft && (QuickenedStrike || ConditionRules.AllowsQuickenedAction(Character, "Strike") || HoldsQuickeningWeapon());
        }

        // True when the extra action can be spent on a Strike with the attack: a feature or a quickened condition allows any Strike, and a swift weapon only its own.
        public bool CanSpendQuickenedStrike(Weapon Attack)
        {
            return QuickenedActionLeft && (QuickenedStrike || ConditionRules.AllowsQuickenedAction(Character, "Strike") || IsQuickeningWeapon(Attack));
        }

        private bool HoldsQuickeningWeapon()
        {
            foreach (Weapon HeldWeapon in GetHeldWeapons())
            {
                if (IsQuickeningWeapon(HeldWeapon))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsQuickeningWeapon(Weapon Attack)
        {
            if (!IsHoldingWeapon(Attack) || Character.BattleForm.HasForm())
            {
                return false;
            }

            Attack.EnsureTraits();
            return Attack.GivesQuickenedStrike;
        }

        // True when the character has an action a Strike can use: one of its actions, or the extra action of a quickened condition that allows Strikes.
        public bool HasStrikeAction()
        {
            return ActionsLeft > 0 || CanSpendQuickenedStrike();
        }

        public bool HasStrikeAction(Weapon Attack)
        {
            return ActionsLeft > 0 || CanSpendQuickenedStrike(Attack);
        }

        internal void SpendEncounterActions(int Cost, bool UsesQuickenedAction)
        {
            if (UsesQuickenedAction)
            {
                QuickenedActionLeft = false;
                Cost--;
            }
            SpendEncounterActions(Cost);
        }

        internal void SpendStealthyEncounterActions(int Cost, bool UsesQuickenedAction)
        {
            if (UsesQuickenedAction)
            {
                QuickenedActionLeft = false;
                Cost--;
            }
            SpendStealthyEncounterActions(Cost);
        }

        public SpellResistanceBypass SpendSpellActions(int Cost, IReadOnlyList<string> ListSpellTraitPath, bool HasDuration)
        {
            SpellResistanceBypass Bypass = PendingSpellResistanceBypass;
            SpendEncounterActions(Cost);
            if (!HasDuration && Bypass != null && Bypass.AppliesToSpell(ListSpellTraitPath))
            {
                return Bypass;
            }
            return null;
        }

        public bool HasTemporaryImmunity(string Key)
        {
            if (DicImmunityEndTurn.TryGetValue(Key, out int EndTurn) && CooldownTurn < EndTurn)
            {
                return true;
            }

            if (!DicImmunityEndHour.TryGetValue(Key, out double EndHour))
            {
                return false;
            }
            if (Character.SimHour < EndHour)
            {
                return true;
            }
            DicImmunityEndHour.Remove(Key);
            return false;
        }

        public void SetTemporaryImmunity(string Key, double Hours)
        {
            DicImmunityEndHour[Key] = Character.SimHour + Hours;
        }

        // The Hit Points the character regains besides when the treatment heals it.
        public int GetTreatmentHitPoints(string ActionPath)
        {
            int HitPoints = 0;
            foreach (TreatmentAid OwnAid in ListTreatmentAid)
            {
                if (OwnAid.IsFor(ActionPath))
                {
                    HitPoints += OwnAid.GetHitPoints(Character.Level);
                }
            }

            return HitPoints;
        }

        // How long the character stays immune to the treatment of one healer.
        public double GetTreatmentImmunityHours(string ActionPath, double UsualHours)
        {
            double ImmunityHours = UsualHours;
            foreach (TreatmentAid OwnAid in ListTreatmentAid)
            {
                if (OwnAid.ImmunityHours > 0 && OwnAid.IsFor(ActionPath))
                {
                    ImmunityHours = Math.Min(ImmunityHours, OwnAid.ImmunityHours);
                }
            }

            return ImmunityHours;
        }

        // The immunities without an end hour last until the character's daily preparations.
        private void EndImmunitiesAtDailyPreparations()
        {
            foreach (KeyValuePair<string, double> HeldImmunity in new List<KeyValuePair<string, double>>(DicImmunityEndHour))
            {
                if (double.IsPositiveInfinity(HeldImmunity.Value))
                {
                    DicImmunityEndHour.Remove(HeldImmunity.Key);
                }
            }
        }

        // The immunities and cooldowns that last hours of the world, saved with the character as the hours they have left. Those already over are left out.
        internal void WriteWorldTimers(BinaryWriter BW)
        {
            WriteHoursLeft(BW, DicImmunityEndHour);
            WriteHoursLeft(BW, DicTimedCooldownEndHour);
            foreach (Weapon SavedWeapon in CharacterSave.GetSavedWeapons(Character))
            {
                BW.Write(SavedWeapon.GetFreedWaitHours(Character.SimHour));
            }
        }

        internal void ReadWorldTimers(BinaryReader BR)
        {
            ReadHoursLeft(BR, DicImmunityEndHour);
            ReadHoursLeft(BR, DicTimedCooldownEndHour);
            foreach (Weapon SavedWeapon in ListWeapon)
            {
                SavedWeapon.FreedWaitEndHour = Character.SimHour + BR.ReadDouble();
            }
        }

        private void WriteHoursLeft(BinaryWriter BW, Dictionary<string, double> DicEndHourByKey)
        {
            List<string> ListRunningKey = new List<string>();
            foreach (KeyValuePair<string, double> TimerEntry in DicEndHourByKey)
            {
                if (Character.SimHour < TimerEntry.Value)
                {
                    ListRunningKey.Add(TimerEntry.Key);
                }
            }

            BW.Write(ListRunningKey.Count);
            foreach (string RunningKey in ListRunningKey)
            {
                BW.Write(RunningKey);
                BW.Write(DicEndHourByKey[RunningKey] - Character.SimHour);
            }
        }

        private void ReadHoursLeft(BinaryReader BR, Dictionary<string, double> DicEndHourByKey)
        {
            DicEndHourByKey.Clear();
            int TimerCount = BR.ReadInt32();
            for (int T = 0; T < TimerCount; T++)
            {
                string TimerKey = BR.ReadString();
                DicEndHourByKey[TimerKey] = Character.SimHour + BR.ReadDouble();
            }
        }

        // A temporary immunity that lasts some rounds of the encounter, counted on the character's turns. It ends with the encounter.
        public void StartEncounterImmunity(string Key, int Rounds)
        {
            DicImmunityEndTurn[Key] = CooldownTurn + Rounds;
        }

        // The farthest of what its features add to the reach of a weapon it holds. 0 for a null one, as its bare hands.
        public int GetWeaponReachFeet(Weapon Attack)
        {
            int LongestFeet = 0;
            if (Attack == null)
            {
                return LongestFeet;
            }

            foreach (WeaponReach GivenReach in ListWeaponReach)
            {
                if (GivenReach.AppliesTo(Attack, CountHandsOn(Attack)))
                {
                    LongestFeet = Math.Max(LongestFeet, GivenReach.Feet);
                }
            }

            return LongestFeet;
        }

        public bool HasAbilityCooldown(string Key)
        {
            if (DicCooldownEndTurn.TryGetValue(Key, out int EndTurn))
            {
                return CooldownTurn < EndTurn;
            }
            return DicTimedCooldownEndHour.TryGetValue(Key, out double EndHour) && Character.SimHour < EndHour;
        }

        public void StartAbilityCooldown(string Key, int Rounds, double Hours)
        {
            if (CombatEncounter != null)
            {
                StartEncounterCooldown(Key, Rounds);
            }

            DicTimedCooldownEndHour[Key] = Character.SimHour + Hours;
        }

        // A cooldown in time alone, which goes on out of fights.
        public void StartTimedCooldown(string Key, double Hours)
        {
            DicTimedCooldownEndHour[Key] = Character.SimHour + Hours;
        }

        public bool HasTimedCooldown(string Key)
        {
            double EndHour;
            return DicTimedCooldownEndHour.TryGetValue(Key, out EndHour) && Character.SimHour < EndHour;
        }

        // The character can use the ability again at once.
        public void EndAbilityCooldown(string Key)
        {
            DicCooldownEndTurn.Remove(Key);
            DicTimedCooldownEndHour.Remove(Key);
        }

        public bool HasEncounterCooldown(string Key)
        {
            return DicCooldownEndTurn.TryGetValue(Key, out int EndTurn) && CooldownTurn < EndTurn;
        }

        public void StartEncounterCooldown(string Key, int Rounds)
        {
            DicCooldownEndTurn[Key] = CooldownTurn + Rounds;
        }

        internal void AdvanceEncounterCooldowns()
        {
            CooldownTurn++;
        }

        // True from the start of the first turn of the character in the fight to the start of its second.
        public bool HasOnlyStartedFirstTurn()
        {
            return CooldownTurn == 1;
        }

        // True once the creature started a turn in the fight.
        public bool HasStartedTurn()
        {
            return CooldownTurn > 0;
        }

        internal void ClearEncounterCooldowns()
        {
            DicCooldownEndTurn.Clear();
            DicImmunityEndTurn.Clear();
            CooldownTurn = 0;
            SetRoundUse.Clear();
        }

        public bool HasSpentOncePerRound(string Source, int Round)
        {
            return RoundOfUse == Round && SetRoundUse.Contains(Source);
        }

        public bool SpendOncePerRound(string Source, int Round)
        {
            if (RoundOfUse != Round)
            {
                SetRoundUse.Clear();
                RoundOfUse = Round;
            }
            return SetRoundUse.Add(Source);
        }

        // Temporary Hit Points don't add up: the creature keeps the most it is given.
        internal void GainTemporaryHitPoints(int Amount, bool ExpiresAtTurnStart)
        {
            if (Amount > TempHP)
            {
                SetTemporaryHitPoints(Amount, ExpiresAtTurnStart);
            }
        }

        internal void SetTemporaryHitPoints(int Amount, bool ExpiresAtTurnStart)
        {
            TempHP = Amount;
            TemporaryHitPointsExpireAtTurnStart = ExpiresAtTurnStart;
        }

        internal void ExpireTemporaryHitPoints()
        {
            if (TemporaryHitPointsExpireAtTurnStart)
            {
                SetTemporaryHitPoints(0, false);
            }
        }

        public StepAllowance GetStanceStepAllowance()
        {
            GetActiveStance();
            return StanceStepAllowance;
        }

        public int GetStanceFeintBonus()
        {
            GetActiveStance();
            return StanceFeintBonus;
        }

        public void GrantStrikeOpening(PlayerCharacter Attacker, PlayerCharacter TurnOwner, int RemainingEnds, bool SingleUse, Weapon RequiredWeapon)
        {
            int AttackCount = 0;
            if (SingleUse)
            {
                AttackCount = 1;
            }

            GrantStrikeOpening(Attacker, TurnOwner, RemainingEnds, AttackCount, RequiredWeapon);
        }

        // AttackCount: how many attacks can use the opening. 0 for every one of them until it closes.
        public void GrantStrikeOpening(PlayerCharacter Attacker, PlayerCharacter TurnOwner, int RemainingEnds, int AttackCount, Weapon RequiredWeapon)
        {
            for (int O = ListStrikeOpening.Count - 1; O >= 0; O--)
            {
                StrikeOpening Opening = ListStrikeOpening[O];
                if (Opening.Attacker == Attacker && Opening.TurnOwner == TurnOwner && Opening.RequiredWeapon == RequiredWeapon && Opening.IsLimited == (AttackCount > 0))
                {
                    ListStrikeOpening.RemoveAt(O);
                }
            }
            ListStrikeOpening.Add(new StrikeOpening(Attacker, TurnOwner, RemainingEnds, AttackCount, RequiredWeapon));
        }

        // True when the next melee attack of the attacker finds it off-guard.
        public bool HasStrikeOpening(PlayerCharacter Attacker, Weapon Attack)
        {
            foreach (StrikeOpening GivenOpening in ListStrikeOpening)
            {
                if ((GivenOpening.Attacker == null || GivenOpening.Attacker == Attacker) && (GivenOpening.RequiredWeapon == null || GivenOpening.RequiredWeapon == Attack))
                {
                    return true;
                }
            }

            return false;
        }

        internal bool UseStrikeOpening(PlayerCharacter Attacker, Weapon Attack)
        {
            bool Found = false;
            for (int O = ListStrikeOpening.Count - 1; O >= 0; O--)
            {
                StrikeOpening Opening = ListStrikeOpening[O];
                if ((Opening.Attacker == null || Opening.Attacker == Attacker) && (Opening.RequiredWeapon == null || Opening.RequiredWeapon == Attack))
                {
                    Found = true;
                    Opening.AttacksLeft--;
                    if (Opening.IsLimited && Opening.AttacksLeft <= 0)
                    {
                        ListStrikeOpening.RemoveAt(O);
                    }
                }
            }
            return Found;
        }

        internal void TickStrikeOpenings(PlayerCharacter TurnOwner)
        {
            for (int O = ListStrikeOpening.Count - 1; O >= 0; O--)
            {
                StrikeOpening Opening = ListStrikeOpening[O];
                if (Opening.TurnOwner == TurnOwner && --Opening.RemainingEnds <= 0)
                {
                    ListStrikeOpening.RemoveAt(O);
                }
            }
        }

        internal void ClearStrikeOpenings()
        {
            ListStrikeOpening.Clear();
        }

        private sealed class StrikeOpening
        {
            // Null when every attacker can use it.
            public readonly PlayerCharacter Attacker;
            public readonly PlayerCharacter TurnOwner;
            // Only some attacks can use it, rather than every one until it closes.
            public readonly bool IsLimited;
            public readonly Weapon RequiredWeapon;
            public int RemainingEnds;
            public int AttacksLeft;

            public StrikeOpening(PlayerCharacter Attacker, PlayerCharacter TurnOwner, int RemainingEnds, int AttackCount, Weapon RequiredWeapon)
            {
                this.Attacker = Attacker;
                this.TurnOwner = TurnOwner;
                this.RemainingEnds = RemainingEnds;
                AttacksLeft = AttackCount;
                IsLimited = AttackCount > 0;
                this.RequiredWeapon = RequiredWeapon;
            }
        }

        internal int GetIgnoredStrideTerrainFeet()
        {
            GetActiveStance();
            return StanceIgnoredTerrainFeet;
        }

        internal void ClearWeaponStrikeHistory()
        {
            MissedStrikeWeapons.Clear();
            DicStrikesByWeapon.Clear();
            RoundStrikes.Clear();
            ActionHistory.StartRound();
            foreach (Weapon CarriedWeapon in FightRoll.WeaponsOf(Character))
            {
                CarriedWeapon.Load.ReloadedThisTurn = false;
            }
        }

        internal void RecordWeaponStrike(Weapon Attack, PlayerCharacter Target, StrikeRoll Roll)
        {
            Roll.AttackedWithAnotherWeaponOfType = HasAttackedWithAnotherWeaponOfType(Attack);
            if (!DicStrikesByWeapon.TryGetValue(Attack, out WeaponStrikeHistory History))
            {
                History = new WeaponStrikeHistory(Target);
                DicStrikesByWeapon.Add(Attack, History);
            }

            History.AttackedMultipleTargets |= History.FirstTarget != Target;
            Roll.AttackedAnotherTargetWithThisWeapon = History.AttackedMultipleTargets;
            Roll.StrikesWithThisWeapon = History.StrikeCount;
            History.StrikeCount++;
        }

        // An attack other than a Strike, as a spell attack or a Trip, counts for the multiple attack penalty and as one against the creature.
        public void CountAttack(PlayerCharacter AttackedCreature)
        {
            StrikesThisTurn++;
            RoundStrikes.NoteAttack(AttackedCreature);
            TakenCover.End(Character);
        }

        // True once the character attacked with the weapon this turn.
        public bool HasAttackedWith(Weapon Attack)
        {
            return DicStrikesByWeapon.ContainsKey(Attack);
        }

        private bool HasAttackedWithAnotherWeaponOfType(Weapon Attack)
        {
            foreach (Weapon UsedWeapon in DicStrikesByWeapon.Keys)
            {
                if (UsedWeapon != Attack && UsedWeapon.IsSameTypeAs(Attack))
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class WeaponStrikeHistory
        {
            internal readonly PlayerCharacter FirstTarget;
            internal bool AttackedMultipleTargets;
            internal int StrikeCount;

            internal WeaponStrikeHistory(PlayerCharacter FirstTarget)
            {
                this.FirstTarget = FirstTarget;
            }
        }

        internal bool UseStrikeMiss(Weapon Attack)
        {
            return MissedStrikeWeapons.Remove(Attack);
        }

        internal void RecordStrikeMiss(Weapon Attack)
        {
            MissedStrikeWeapons.Add(Attack);
        }

        public bool AllowsStrike(Weapon Attack)
        {
            if (IsRestrained() || HasFlag(ConditionRules.CannotStrikeFlag))
            {
                return false;
            }

            // In a polymorph form, the creature Strikes only with the form's attacks: a form without any, such as a tree, makes none.
            if (Character.BattleForm.HasForm() && !Character.BattleForm.IsFormWeapon(Attack))
            {
                return false;
            }

            if (StrikesWithBodyOnly() && Attack != null && Attack.WeaponCategory != Weapon.WeaponCategories.Unarmed)
            {
                return false;
            }

            CombatStance Stance = GetActiveStance();
            if (Stance == null || !Stance.RestrictsStrikes)
            {
                return true;
            }
            Weapon AllowedAttack = Stance.GetStrikeWeapon(Character);
            return AllowedAttack == Attack || (Stance.ListComponent != null && Attack != null && AllowedAttack != null && !string.IsNullOrEmpty(Attack.RelativePath)
                && string.Equals(Attack.RelativePath, AllowedAttack.RelativePath, StringComparison.OrdinalIgnoreCase));
        }

        // True when a condition keeps the creature from using weapons, as the rage of an animal.
        public bool StrikesWithBodyOnly()
        {
            return HasFlag("UnarmedOnly");
        }

        // True when the creature has the condition, or is in a grapple that gives it.
        public bool HasConditionOrHold(string ConditionName)
        {
            switch (ConditionName)
            {
                case "Grabbed":
                    return Grabbed;

                case "Restrained":
                    return IsRestrained();

                default:
                    return FindCondition(ConditionName) != null;
            }
        }

        public bool IsRestrained()
        {
            return HasGrappleHold(true) || HasFlag("Restrained");
        }

        private bool HasGrappleHold(bool RequireRestraint)
        {
            foreach (GrappleHold ActiveHold in ListGrappleHold)
            {
                if ((!RequireRestraint || ActiveHold.Restrained) && ActiveHold.Holds(Character))
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsHeldBy(PlayerCharacter Grappler)
        {
            return IsHeldBy(Grappler, false);
        }

        public bool IsHeldByHand(PlayerCharacter Grappler)
        {
            return IsHeldBy(Grappler, true);
        }

        // True when the grappler holds the creature with an attack of this name, as its jaws.
        public bool IsHeldByAttack(PlayerCharacter Grappler, string AttackName)
        {
            foreach (GrappleHold ActiveHold in ListGrappleHold)
            {
                bool IsWithAttack = ActiveHold.GripWeapon != null && string.Equals(ActiveHold.GripWeapon.Name, AttackName, StringComparison.OrdinalIgnoreCase);
                if (ActiveHold.Grappler == Grappler && IsWithAttack && ActiveHold.Holds(Character))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsHeldBy(PlayerCharacter Grappler, bool RequireHand)
        {
            foreach (GrappleHold ActiveHold in ListGrappleHold)
            {
                if (ActiveHold.Grappler == Grappler && (!RequireHand || ActiveHold.UsesHand) && ActiveHold.Holds(Character))
                {
                    return true;
                }
            }
            return false;
        }

        // True when the creature is still held once the turn of that grappler ends: a new Grapple would add nothing.
        public bool StaysHeldAfterTurnOf(PlayerCharacter Grappler)
        {
            foreach (GrappleHold ActiveHold in ListGrappleHold)
            {
                if (ActiveHold.Holds(Character) && (ActiveHold.Grappler != Grappler || ActiveHold.TurnEndsLeft > 1))
                {
                    return true;
                }
            }

            return false;
        }

        // GripWeapon: the weapon or the attack that holds, as jaws. Null for a hand.
        public void HoldWithGrapple(PlayerCharacter Grappler, bool Restrained, float Reach, Weapon GripWeapon)
        {
            ReleaseGrapple(Grappler);
            ListGrappleHold.Add(new GrappleHold(Grappler, Restrained, Reach, GripWeapon));
        }

        // A weapon driven through the creature holds it as a Grapple does, until it comes out: the creature bleeds then.
        public void ImpaleWith(PlayerCharacter Attacker, Weapon ImpalingWeapon, int BleedDamage, float Reach)
        {
            ReleaseGrapple(Attacker);
            ListGrappleHold.Add(new GrappleHold(Attacker, Reach, ImpalingWeapon, BleedDamage));
        }

        // The attacker pulls the weapon out of the creature, as to strike with it again.
        public void WithdrawImpalingWeapon(PlayerCharacter Attacker, Weapon WithdrawnWeapon)
        {
            for (int H = ListGrappleHold.Count - 1; H >= 0; H--)
            {
                GrappleHold ActiveHold = ListGrappleHold[H];
                if (ActiveHold.ImpalingWeapon != null && ActiveHold.Grappler == Attacker && ActiveHold.ImpalingWeapon == WithdrawnWeapon)
                {
                    EndGrappleHold(H);
                }
            }
        }

        public void ReleaseGrapple(PlayerCharacter Grappler)
        {
            for (int H = ListGrappleHold.Count - 1; H >= 0; H--)
            {
                if (ListGrappleHold[H].Grappler == Grappler)
                {
                    EndGrappleHold(H);
                }
            }
        }

        private void EndGrappleHold(int HoldIndex)
        {
            GrappleHold EndedHold = ListGrappleHold[HoldIndex];
            ListGrappleHold.RemoveAt(HoldIndex);
            if (EndedHold.ImpalingWeapon != null && Character.CurrentHP > 0 && CombatEncounter != null)
            {
                DamagePacket Bleed = new DamagePacket();
                Bleed.Flat = EndedHold.BleedDamage;
                Bleed.Type = "Bleed";
                Bleed.When = "Persistent";
                List<DamagePacket> ListBleed = new List<DamagePacket>();
                ListBleed.Add(Bleed);
                CombatEncounter.Fight.Spells.InflictAutomaticPersistentDamage(EndedHold.Grappler, Character, ListBleed);
            }
        }

        internal void MoveGrappleAnchor(PlayerCharacter Grappler, Vector3 PreviousPosition)
        {
            foreach (GrappleHold ActiveHold in ListGrappleHold)
            {
                if (ActiveHold.Grappler == Grappler)
                {
                    ActiveHold.MoveAnchor(PreviousPosition);
                }
            }
        }

        internal void TickGrappleHolds(PlayerCharacter EndingTurn)
        {
            for (int H = ListGrappleHold.Count - 1; H >= 0; H--)
            {
                GrappleHold ActiveHold = ListGrappleHold[H];
                if (ActiveHold.Grappler == EndingTurn)
                {
                    ActiveHold.TurnEndsLeft--;
                }
                if (!ActiveHold.Holds(Character))
                {
                    EndGrappleHold(H);
                }
            }
        }

        internal void ClearGrappleHolds()
        {
            ListGrappleHold.Clear();
            GrantedStrideFeet = 0;
        }

        public void GrantStride(int Feet)
        {
            GrantedStrideFeet = Math.Max(GrantedStrideFeet, Feet);
        }

        private sealed class GrappleHold
        {
            public readonly PlayerCharacter Grappler;
            public readonly bool Restrained;
            // The weapon or the attack that holds. Null for a hand.
            public readonly Weapon GripWeapon;
            public readonly bool UsesHand;
            private readonly float ReachSquared;
            // Where the grappler stood as it grabbed, in the frame of the chunk it stood in. The hold ends once it moves away from there.
            private Vector3 GrapplerPosition;
            private MapInfo GrapplerFrame;
            public int TurnEndsLeft = 2;
            // The weapon in the creature, null for a Grapple, and how much it bleeds each round once the weapon is out. It holds as long as it is held there.
            public readonly Weapon ImpalingWeapon;
            public readonly int BleedDamage;

            public GrappleHold(PlayerCharacter Grappler, float Reach, Weapon ImpalingWeapon, int BleedDamage)
                : this(Grappler, false, Reach, ImpalingWeapon)
            {
                this.ImpalingWeapon = ImpalingWeapon;
                this.BleedDamage = BleedDamage;
            }

            public GrappleHold(PlayerCharacter Grappler, bool Restrained, float Reach, Weapon GripWeapon)
            {
                this.Grappler = Grappler;
                this.Restrained = Restrained;
                this.GripWeapon = GripWeapon;
                UsesHand = GripWeapon == null;
                ReachSquared = Reach * Reach;
                GrapplerPosition = Grappler.Position;
                GrapplerFrame = CombatFrame.FrameOf(Grappler);
            }

            public bool Holds(PlayerCharacter Target)
            {
                if (ImpalingWeapon != null)
                {
                    bool KeepsHold = ImpalingWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed || Grappler.Combat.IsHoldingWeapon(ImpalingWeapon);
                    return Target.CurrentHP > 0 && Grappler.CurrentHP > 0 && KeepsHold
                        && Vector3.DistanceSquared(Grappler.Position, CombatFrame.PositionSeenBy(Grappler, Target)) <= ReachSquared;
                }

                return TurnEndsLeft > 0 && !Grappler.Combat.Incapacitated && Target.CurrentHP > 0 && !Grappler.Combat.PreventsActions()
                    && Vector3.DistanceSquared(CombatFrame.PointForCreature(Grappler, GrapplerPosition, GrapplerFrame), Grappler.Position) <= 1f
                    && Vector3.DistanceSquared(Grappler.Position, CombatFrame.PositionSeenBy(Grappler, Target)) <= ReachSquared;
            }

            // The grappler moved from the position, in the frame of its chunk, carrying its hold: the hold anchors where it stands now.
            public void MoveAnchor(Vector3 PreviousPosition)
            {
                if (Vector3.DistanceSquared(CombatFrame.PointForCreature(Grappler, GrapplerPosition, GrapplerFrame), PreviousPosition) <= 1f)
                {
                    GrapplerPosition = Grappler.Position;
                    GrapplerFrame = CombatFrame.FrameOf(Grappler);
                }
            }
        }

        public void RaiseHardness(int Hardness)
        {
            this.Hardness = Math.Max(this.Hardness, Hardness);
        }

        public void RaiseStatusSpeedBonus(int BonusFeet)
        {
            StatusSpeedBonusFeet = Math.Max(StatusSpeedBonusFeet, BonusFeet);
        }

        public int GetSpeedFeet()
        {
            int BaseSpeed = SpeedFeet;
            if (Character.BattleForm.HasForm())
            {
                BaseSpeed = Character.BattleForm.GetLandSpeedFeet();
            }
            return Math.Max(0, BaseSpeed + Character.ActiveSpells.GetStatusSpeedBonusFeet() - GetStanceSpeedPenaltyFeet());
        }

        internal int GetStanceSpeedPenaltyFeet()
        {
            GetActiveStance();
            return StanceSpeedPenaltyFeet;
        }

        public int GetForcedMovementDefenseDC(int BaseDC, int CircumstanceBonus = 0)
        {
            GetActiveStance();
            return BaseDC + Math.Max(CircumstanceBonus, StanceForcedMovementDefenseBonus);
        }

        public int GetArmorClass()
        {
            if (Character.BattleForm.SetsArmorClass())
            {
                return Character.BattleForm.GetArmorClass();
            }

            GetActiveStance();
            int StanceDexterityCap = -1;
            foreach (KeyValuePair<string, int> CappedStance in DicArmorDexterityCapByStancePath)
            {
                int StanceCap = CappedStance.Value;
                if (DicRaisedDexterityCapByStancePath.TryGetValue(CappedStance.Key, out int RaisedCap))
                {
                    StanceCap = Math.Max(StanceCap, RaisedCap);
                }
                if (StanceDexterityCap < 0 || StanceCap < StanceDexterityCap)
                {
                    StanceDexterityCap = StanceCap;
                }
            }

            int MaximumDexterity = DexCap;
            if (StanceDexterityCap >= 0 && (MaximumDexterity < 0 || StanceDexterityCap < MaximumDexterity))
            {
                MaximumDexterity = StanceDexterityCap;
            }

            int ArmorWithStance = PracticeMath.GearArmorClass(Character.DEX, MaximumDexterity, ItemArmor + StanceItemArmor, ArmorProficiency, 0);
            if (PrintedArmor)
            {
                return AC + ArmorWithStance - PracticeMath.GearArmorClass(Character.DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            }

            // Armor made by a spell replaces the armor worn when it protects better.
            SpellArmor WornSpellArmor = Character.ActiveSpells.GetSpellArmor();
            if (WornSpellArmor != null)
            {
                int AddedItemArmor = StanceItemArmor;
                if (WornSpellArmor.AddsToWornArmor)
                {
                    AddedItemArmor += ItemArmor;
                }

                return Math.Max(ArmorWithStance, WornSpellArmor.GetArmorClass(Character.DEX, GetArmorTraining("Unarmored"), AddedItemArmor, StanceDexterityCap));
            }

            return ArmorWithStance;
        }

        /// <summary>
        /// Caps the Dexterity modifier added to Armor Class while the character is in the stance. A cap raised for that stance still applies.
        /// </summary>
        public void CapStanceArmorDexterity(string StancePath, int Cap)
        {
            if (!DicArmorDexterityCapByStancePath.TryGetValue(StancePath, out int CurrentCap) || Cap < CurrentCap)
            {
                DicArmorDexterityCapByStancePath[StancePath] = Cap;
            }
        }

        public bool EquipShield(Shield Shield)
        {
            if (!Character.Inventory.CanEquipShield(Shield))
            {
                return false;
            }

            HeldShield = Shield;
            HasShield = Shield != null;
            ShieldBlock.Lower(Character);
            BlockHardness = 0;
            if (Shield != null)
            {
                ShieldBonus = Shield.RaisedBonus;
                ShieldHardness = Shield.Hardness;
            }
            else
            {
                ShieldBonus = 0;
                ShieldHardness = 0;
            }

            WeaponGrip.Settle(Character, null);
            WriteCombatScores();
            return true;
        }

        public Weapon EquippedWeapon()
        {
            if (ListWeapon == null || ListWeapon.Count == 0)
            {
                return null;
            }

            return ListWeapon[0];
        }

        public WeaponVisual CarriedShieldVisual()
        {
            if (!HasShield)
            {
                return null;
            }

            // Another form has no arm for a shield, and a bow or a weapon in two hands leaves none free. An empty right hand does, as after a Disarm.
            Weapon HeldWeapon = CurrentWeapon();
            if (Character.BattleForm.HasForm() || (IsHoldingWeapon(HeldWeapon) && !LeavesLeftHandFree(HeldWeapon)))
            {
                return null;
            }

            if (ShieldVisual == null)
            {
                string WeaponModelPath = Path.Combine("Content", "Life Sim", "Assets", "Models", "Weapons", "Heater Shield.glb");
                ShieldVisual = WeaponVisual.LoadModelGrip(WeaponModelPath);
                ShieldVisual.IsStrapped = true;
            }

            if (string.IsNullOrWhiteSpace(ShieldVisual.ModelPath))
            {
                return null;
            }

            return ShieldVisual;
        }

        private static bool LeavesLeftHandFree(Weapon HeldWeapon)
        {
            if (HeldWeapon.HandType != Weapon.HandTypes.OneHand)
            {
                return false;
            }

            // A weapon without a look shows in neither hand, and a blow of the shield is made with the one it carries.
            return HeldWeapon.WeaponGroup == Weapon.WeaponGroups.Shield || HeldWeapon.GetShownVisual() == null || HeldWeapon.GetShownVisual().IsInRightHand();
        }

        public Weapon GetEquippedMeleeStrikeSubstitution()
        {
            CombatStance Stance = GetActiveStance();
            Weapon Equipped = CurrentWeapon();
            if ((Stance != null && Stance.RestrictsStrikes) || Equipped == null || Equipped.WeaponType != Weapon.WeaponTypes.Melee
                || Equipped.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                return null;
            }

            if (ListMeleeStrikeSubstitutionWeaponPath.Contains(Equipped.GetBaseWeaponPath()))
            {
                return Equipped;
            }

            foreach (string SubstitutionTraitPath in ListMeleeStrikeSubstitutionTraitPath)
            {
                if (Equipped.HasTraitAsset(SubstitutionTraitPath))
                {
                    return Equipped;
                }
            }
            return null;
        }

        public void ClearMeleeStrikeSubstitutions()
        {
            ListMeleeStrikeSubstitutionTraitPath.Clear();
            ListMeleeStrikeSubstitutionWeaponPath.Clear();
        }

        /// <summary>
        /// Lets melee weapons with the trait, and these base weapons, stand in for the unarmed attack an ability asks for.
        /// </summary>
        public void AllowMeleeStrikeSubstitution(string WeaponTraitPath, List<string> ListBaseWeaponPath)
        {
            ListMeleeStrikeSubstitutionTraitPath.Add(WeaponTraitPath);
            ListMeleeStrikeSubstitutionWeaponPath.AddRange(ListBaseWeaponPath);
        }

        public void ClearWeaponTrainings()
        {
            ListWeaponTraining.Clear();
            ListWeaponFamiliarity.Clear();
            ListSecuredWeaponPath.Clear();
            AddsLevelWhenUntrained = false;
        }

        public void AddWeaponFamiliarity(WeaponFamiliarity LearnedFamiliarity)
        {
            ListWeaponFamiliarity.Add(LearnedFamiliarity);
        }

        // True for a weapon it uses as one of a simpler category.
        public bool IsFamiliarWith(Weapon KnownWeapon)
        {
            foreach (WeaponFamiliarity LearnedFamiliarity in ListWeaponFamiliarity)
            {
                if (LearnedFamiliarity.Includes(KnownWeapon))
                {
                    return true;
                }
            }

            return false;
        }

        // True for a weapon it is familiar with and uses as a simple one, even an advanced one.
        public bool UsesAsSimple(Weapon KnownWeapon)
        {
            foreach (WeaponFamiliarity LearnedFamiliarity in ListWeaponFamiliarity)
            {
                if (LearnedFamiliarity.CountAsSimple && LearnedFamiliarity.Includes(KnownWeapon))
                {
                    return true;
                }
            }

            return false;
        }

        // True when its critical hits with the weapon have their critical specialization effect because it is familiar with it.
        public bool HasFamiliarSpecialization(Weapon KnownWeapon)
        {
            foreach (WeaponFamiliarity LearnedFamiliarity in ListWeaponFamiliarity)
            {
                if (LearnedFamiliarity.SpecializationLevel > 0 && Character.Level >= LearnedFamiliarity.SpecializationLevel && LearnedFamiliarity.Includes(KnownWeapon))
                {
                    return true;
                }
            }

            return false;
        }

        // The best bonus of the kind it always has to the roll. 0 for none.
        public int GetPassiveRollBonus(string Kind, string Roll)
        {
            if (ConditionRules.IgnoresBonuses(Character, Kind))
            {
                return 0;
            }

            int Best = 0;
            foreach (PassiveRollBonus OwnBonus in ListPassiveRollBonus)
            {
                bool CountsForRoll = BattleCondition.Listed(OwnBonus.Rolls, Roll) || CheckTraits.HasOneOf(Roll, OwnBonus.Rolls);
                if (OwnBonus.Kind == Kind && OwnBonus.Value > Best && CountsForRoll)
                {
                    Best = OwnBonus.Value;
                }
            }

            return Best;
        }

        // True when the creature rolls the checks of the action twice and keeps the better roll.
        public bool RollsCheckTwice(string ActionName)
        {
            foreach (string FortuneTraitPath in ListCheckFortuneTraitPath)
            {
                if (CheckTraits.Has(ActionName, FortuneTraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // What the result of a check of the action is worth to the creature besides what the action does, in average damage.
        public int GetAICheckWorth(string ActionName, AIDegreeOdds Odds)
        {
            int Worth = 0;
            foreach (CheckWorth WantedResult in ListCheckWorth)
            {
                Worth += WantedResult.GetAIDamage(Character, ActionName, Odds);
            }

            return Worth;
        }

        // What its sharp senses add to Seek the creature. 0 for none.
        public int GetSeekBonus(PlayerCharacter SoughtCreature)
        {
            int Best = 0;
            foreach (SeekBonus OwnBonus in ListSeekBonus)
            {
                bool IsLost = OwnBonus.NeedsHearing && FindCondition("Deafened") != null;
                if (!IsLost && OwnBonus.Bonus > Best && OwnBonus.CountsFor(SoughtCreature) && CombatFrame.Distance(Character, SoughtCreature) <= PracticeMath.ToUnits(OwnBonus.DistanceFeet))
                {
                    Best = OwnBonus.Bonus;
                }
            }

            return Best;
        }

        // What its wounds add to its Speeds now.
        public int GetWoundedSpeedBonusFeet()
        {
            if (WoundedSpeedBonusFeet > 0 && Character.CurrentHP * 100 <= Character.MaxHP * WoundedSpeedPercent)
            {
                return WoundedSpeedBonusFeet;
            }

            return 0;
        }

        // The most its own ways to run add to its land Speed now.
        public int GetRunningSpeedFeet()
        {
            int MostFeet = 0;
            foreach (RunningSpeed OwnSpeed in ListRunningSpeed)
            {
                if (OwnSpeed.Feet > MostFeet && OwnSpeed.Counts(Character))
                {
                    MostFeet = OwnSpeed.Feet;
                }
            }

            return MostFeet;
        }

        // The body that is an armor is worn from now on.
        public void WearBodyArmor()
        {
            if (BodyArmor != null)
            {
                WornArmor = BodyArmor;
            }
        }

        public void AddWeaponTraining(WeaponTraining ReceivedTraining)
        {
            ListWeaponTraining.Add(ReceivedTraining);
        }

        /// <summary>
        /// The highest rank the weapon trainings of the character give with the weapon, or None when no training applies to it.
        /// </summary>
        public Proficiency.ProficiencyRanks GetWeaponTrainingRank(Weapon TrainedWeapon)
        {
            Proficiency.ProficiencyRanks HighestRank = Proficiency.ProficiencyRanks.None;
            foreach (WeaponTraining ActiveTraining in ListWeaponTraining)
            {
                if (ActiveTraining.Rank > HighestRank && ActiveTraining.AppliesTo(TrainedWeapon))
                {
                    HighestRank = ActiveTraining.Rank;
                }
            }

            return HighestRank;
        }

        public Weapon CurrentWeapon()
        {
            if (Character.BattleForm.HasForm() && Character.BattleForm.GetWeapons().Count > 0)
            {
                return Character.BattleForm.GetWeapons()[0];
            }

            if (StrikesWithBodyOnly())
            {
                return UnarmedAttack;
            }

            return Weapon;
        }

        internal void WriteCombatScores()
        {
            if (Creature != null)
            {
                AC = Creature.ArmorClass;
                SpeedFeet = Creature.SpeedFeet;
                Perception = Creature.Perception;
                Fortitude = Creature.Fortitude;
                Reflex = Creature.Reflex;
                Will = Creature.Will;
                Athletics = Score("Athletics", Character.STR);
                return;
            }
            if (!PrintedArmor || AC <= 0)
            {
                if (WornArmor != null)
                {
                    ItemArmor = WornArmor.ItemBonus;
                    DexCap = GetArmorDexterityCap(WornArmor);
                    ArmorProficiency = GetArmorTraining(WornArmor.Category);
                }
                else if (NaturalArmor != null)
                {
                    ItemArmor = NaturalArmor.ItemBonus;
                    DexCap = NaturalArmor.DexterityCap;
                    ArmorProficiency = GetArmorTraining("Unarmored");
                }
                else
                {
                    DexCap = -1;
                    ItemArmor = 0;
                    ArmorProficiency = GetArmorTraining("Unarmored");
                }

                AC = PracticeMath.GearArmorClass(Character.DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            }

            if (Character.Ancestry == null || Character.Ancestry.Speed == 0)
            {
                SpeedFeet = 25;
            }
            else
            {
                SpeedFeet = Character.Ancestry.Speed;
            }
            SpeedFeet += Character.AutomaticBonuses.GetSpeedBonusFeet() - GetGearSpeedPenaltyFeet();
            Perception = Score("Perception", Character.WIS);
            Fortitude = Score("Fortitude", Character.CON);
            Reflex = Score("Reflex", Character.DEX);
            Will = Score("Will", Character.WIS);
            Athletics = Score("Athletics", Character.STR);
            Character.MasterStatistics.WriteCombatScores();
        }

        public PlayerCharacter PrepareForFight()
        {
            if (string.IsNullOrEmpty(Character.Name))
            {
                Character.Name = "Creature";
            }

            Side = SkirmishSide.Monster;
            PrintedArmor = false;
            if (Character.Class != null)
            {
                Character.MergeProficiencies(Character.Class.DicProficiencyLevelByName);
            }

            Character.ApplyTraitUnlockables();
            int AncestryHP;
            if (Character.Ancestry == null)
            {
                AncestryHP = 0;
            }
            else
            {
                AncestryHP = Character.Ancestry.BaseHP;
            }

            AncestryHP += Character.AutomaticBonuses.GetHitPointBonus();
            int ClassHP;
            if (Character.Class == null)
            {
                ClassHP = 0;
            }
            else
            {
                ClassHP = Character.Class.BaseHP;
            }
            Character.MaxHP = PracticeMath.LevelHitPoints(AncestryHP, ClassHP, Character.CON, Character.Level);
            Character.CurrentHP = Character.MaxHP;
            DyingValue = 0;
            HasBeenDying = false;
            Wounded = 0;
            Dead = false;
            DyingRecoveryRemaining = 0;
            PersistentDamageRemaining = 0;
            KnockedOut = false;
            if (Character.Ancestry == null || Character.Ancestry.Speed == 0)
            {
                SpeedFeet = 25;
            }
            else
            {
                SpeedFeet = Character.Ancestry.Speed;
            }
            SpeedFeet += Character.AutomaticBonuses.GetSpeedBonusFeet() - GetGearSpeedPenaltyFeet();
            if (WornArmor != null)
            {
                ItemArmor = WornArmor.ItemBonus;
                DexCap = GetArmorDexterityCap(WornArmor);
                ArmorProficiency = GetArmorTraining(WornArmor.Category);
            }
            else
            {
                ArmorProficiency = GetArmorTraining("Unarmored");
            }

            AC = PracticeMath.GearArmorClass(Character.DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            Perception = Score("Perception", Character.WIS);
            Fortitude = Score("Fortitude", Character.CON);
            Reflex = Score("Reflex", Character.DEX);
            Will = Score("Will", Character.WIS);
            Athletics = Score("Athletics", Character.STR);
            List<Trait> ListSelectedTraits;

            if (Character.Ancestry == null)
            {
                ListSelectedTraits = null;
            }
            else
            {
                ListSelectedTraits = Character.Ancestry.ListTraits;
            }

            TakeTraits(ListSelectedTraits);
            List<Trait> ListSelectedTraits2;

            if (Character.Heritage == null)
            {
                ListSelectedTraits2 = null;
            }
            else
            {
                ListSelectedTraits2 = Character.Heritage.ListTraits;
            }

            TakeTraits(ListSelectedTraits2);
            List<Trait> ListSelectedTraits3;

            if (Character.Background == null)
            {
                ListSelectedTraits3 = null;
            }
            else
            {
                ListSelectedTraits3 = Character.Background.ListTraits;
            }

            TakeTraits(ListSelectedTraits3);
            List<Trait> ListSelectedTraits4;

            if (Character.Class == null)
            {
                ListSelectedTraits4 = null;
            }
            else
            {
                ListSelectedTraits4 = Character.Class.ListTraits;
            }

            TakeTraits(ListSelectedTraits4);
            if (Character.ArrayCapability != null)
            {
                for (int C = 0; C < Character.ArrayCapability.Length; C++)
                {
                    CharacterCapability Capability = Character.ArrayCapability[C];
                    if (Capability != null)
                    {
                        TakeTraits(Capability.ListTraits);
                    }
                }
            }

            Character.RefreshPassiveBonuses();

            if (ListWeapon != null)
            {
                for (int W = 0; W < ListWeapon.Count; W++)
                {
                    Weapon Held = ListWeapon[W];
                    if (Held == null)
                    {
                        continue;
                    }

                    if (Weapon == null)
                    {
                        Weapon = Held;
                    }
                    else if (OtherWeapon == null)
                    {
                        OtherWeapon = Held;
                    }
                }
            }

            return Character;
        }

        private void TakeTraits(List<Trait> ListSourceTrait)
        {
            if (ListSourceTrait == null)
            {
                return;
            }

            for (int T = 0; T < ListSourceTrait.Count; T++)
            {
                Trait SourceTrait = ListSourceTrait[T];
                if (SourceTrait == null)
                {
                    continue;
                }

                bool Empty = SourceTrait.ListUnlockable.Count == 0 && SourceTrait.ListActiveSkill.Count == 0;
                if (Empty && string.IsNullOrEmpty(CreatureTrait))
                {
                    CreatureTrait = SourceTrait.Name;
                    continue;
                }

                if (!Empty)
                {
                    ListCombatTrait.Add(SourceTrait);
                }
            }
        }

        // The Speed the worn armor and the held shield take away, in feet.
        public int GetGearSpeedPenaltyFeet()
        {
            int PenaltyFeet = 0;
            if (WornArmor != null && !IgnoresArmorSpeedPenalty)
            {
                PenaltyFeet += WornArmor.GetSpeedPenaltyFeet(Character.STR);
            }
            if (HeldShield != null)
            {
                PenaltyFeet += HeldShield.SpeedPenaltyFeet;
            }

            return PenaltyFeet;
        }

        // The most Dexterity the armor lets its wearer add, below 0 for no limit. The rules of the world can raise that of light armor.
        private static int GetArmorDexterityCap(Armor CoveringArmor)
        {
            if (CoveringArmor.DexCap >= 0 && CoveringArmor.Category == LightArmorCategory)
            {
                return CoveringArmor.DexCap + LifeSimCharacterParams.Rules.LightArmorDexterityBonus;
            }

            return CoveringArmor.DexCap;
        }

        // What the character adds to its armor class for its training in a kind of armor, and for its level under the rules of the world.
        private int GetArmorTraining(string ArmorCategory)
        {
            return Training(ArmorCategory) + Character.AutomaticBonuses.GetArmorClassBonus();
        }

        // Every condition the spell gave the character goes away.
        public void EndConditionsFrom(ActiveSpell OriginSpell)
        {
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                if (Conditions[C].OriginSpell == OriginSpell)
                {
                    EndCondition(Conditions[C]);
                }
            }
        }

        // The level and the rank the character adds to a roll, by the name of the proficiency. 0 for one it isn't trained in.
        public int GetProficiencyBonus(string Name)
        {
            return Training(Name);
        }

        private int Training(string Name)
        {
            if (Character.DicProficiencyLevelByName == null || string.IsNullOrEmpty(Name))
            {
                return 0;
            }

            ProficiencyLink Link;
            if (!Character.DicProficiencyLevelByName.TryGetValue(Name, out Link) || Link == null || Link.ProficiencyRank == Proficiency.ProficiencyRanks.None)
            {
                return 0;
            }

            int Level;
            if (Character.Level < 1)
            {
                Level = 1;
            }
            else
            {
                Level = Character.Level;
            }
            return Level + PracticeMath.RankBonus(Link.ProficiencyRank);
        }

        public void ClearSpellcastingSources()
        {
            DicSpellcastingSourceByName.Clear();
            SlotSpellcastingSourceName = "";
        }

        // The class and its subclass are read before feats, so their source keeps the slot spells; a feat's source casts them only for a character without one.
        public void SetSpellcastingSource(string SourceName, SpellcastingSource Source, bool CastsSlotSpells)
        {
            DicSpellcastingSourceByName[SourceName] = Source;
            if (CastsSlotSpells && SlotSpellcastingSourceName.Length == 0)
            {
                SlotSpellcastingSourceName = SourceName;
            }
        }

        public void ClearSpellSlots()
        {
            ListSpellSlotPool.Clear();
            ListReadSpellSlotPool.Clear();
            DicSpellPathsBySpellListName.Clear();
        }

        // The pool the pass being read fills for a source and a spell list, created on first use.
        private SpellSlotPool GetReadSpellSlotPool(string SourceName, string SpellListName)
        {
            foreach (SpellSlotPool ReadPool in ListReadSpellSlotPool)
            {
                if (string.Equals(ReadPool.SourceName, SourceName, StringComparison.OrdinalIgnoreCase) && string.Equals(ReadPool.SpellListName, SpellListName, StringComparison.OrdinalIgnoreCase))
                {
                    return ReadPool;
                }
            }

            SpellSlotPool NewPool = new SpellSlotPool(SourceName, SpellListName, Slots.Length);
            ListReadSpellSlotPool.Add(NewPool);
            return NewPool;
        }

        // Slots of a rank for a source. An empty list name lets any spell use them.
        public void AddSpellSlots(string SourceName, string SpellListName, int Rank, int Count)
        {
            GetReadSpellSlotPool(SourceName, SpellListName).ArrayCountByRank[Rank] += Count;
        }

        // Slots at the highest rank the source's slots for any spell reach, such as the heal spells of a healing font.
        public void AddHighestRankSpellSlots(string SourceName, string SpellListName, int Count)
        {
            GetReadSpellSlotPool(SourceName, SpellListName).HighestRankCount += Count;
        }

        public void AddSpellToSpellList(string SpellListName, string SpellPath)
        {
            if (!DicSpellPathsBySpellListName.TryGetValue(SpellListName, out List<string> ListSpellPath))
            {
                ListSpellPath = new List<string>();
                DicSpellPathsBySpellListName.Add(SpellListName, ListSpellPath);
            }

            if (!ListSpellPath.Contains(SpellPath))
            {
                ListSpellPath.Add(SpellPath);
            }
        }

        public bool IsInSpellList(string SpellListName, string SpellPath)
        {
            return DicSpellPathsBySpellListName.TryGetValue(SpellListName, out List<string> ListSpellPath) && ListSpellPath.Contains(SpellPath);
        }

        // The spell list of a source has the spells of its tradition and those added to the list named after the source.
        public bool IsOnSourceSpellList(string SourceName, Spell ListedSpell)
        {
            return ListedSpell.IsInTradition(GetSpellcastingSource(SourceName).Tradition) || IsInSpellList(SourceName, ListedSpell.RelativePath);
        }

        // Whether the pass that just ended read other slot counts than the previous one.
        public bool HasSpellSlotChanges()
        {
            if (ListReadSpellSlotPool.Count != ListSpellSlotPool.Count)
            {
                return true;
            }

            foreach (SpellSlotPool ReadPool in ListReadSpellSlotPool)
            {
                SpellSlotPool PreviousPool = GetSpellSlotPool(ReadPool.SourceName, ReadPool.SpellListName);
                if (PreviousPool == null || !PreviousPool.HasSameSlots(ReadPool))
                {
                    return true;
                }
            }

            return false;
        }

        // The counts read in the pass that just ended become the ones the character has, and the next pass reads them again from nothing.
        public void CompleteSpellSlotPass()
        {
            ListSpellSlotPool.Clear();
            ListSpellSlotPool.AddRange(ListReadSpellSlotPool);
            ListReadSpellSlotPool.Clear();
        }

        // The pool of the last complete pass for a source and a spell list, or null when the character has none.
        private SpellSlotPool GetSpellSlotPool(string SourceName, string SpellListName)
        {
            foreach (SpellSlotPool OwnedPool in ListSpellSlotPool)
            {
                if (string.Equals(OwnedPool.SourceName, SourceName, StringComparison.OrdinalIgnoreCase) && string.Equals(OwnedPool.SpellListName, SpellListName, StringComparison.OrdinalIgnoreCase))
                {
                    return OwnedPool;
                }
            }

            return null;
        }

        // True when the source has spell slots, such as the spellcasting of a class or of an archetype, unlike innate or focus spells.
        public bool HasSpellSlots(string SourceName)
        {
            foreach (SpellSlotPool OwnedPool in ListSpellSlotPool)
            {
                if (string.Equals(OwnedPool.SourceName, SourceName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasDailySpellSlots()
        {
            for (int R = 1; R < Slots.Length; ++R)
            {
                if (GetDailySpellSlots(R) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // Whether one of the character's sources casts spells of the tradition, such as Divine.
        public bool HasSpellcastingTradition(string Tradition)
        {
            foreach (SpellcastingSource OwnedSource in DicSpellcastingSourceByName.Values)
            {
                if (string.Equals(OwnedSource.Tradition, Tradition, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasSpellcastingSources()
        {
            return DicSpellcastingSourceByName.Count > 0;
        }

        public List<string> GetSpellcastingSourceNames()
        {
            return new List<string>(DicSpellcastingSourceByName.Keys);
        }

        public int GetHighestSpellcastingAttributeModifier()
        {
            int HighestModifier = int.MinValue;
            foreach (SpellcastingSource OwnedSource in DicSpellcastingSourceByName.Values)
            {
                HighestModifier = Math.Max(HighestModifier, Character.GetAttributeModifier(OwnedSource.Attribute));
            }

            return HighestModifier;
        }

        // The slots of a rank any spell can use that the character has every day. Only the source it casts its slot spells from counts.
        public int GetDailySpellSlots(int Rank)
        {
            SpellSlotPool AnySpellPool = GetSpellSlotPool(SlotSpellcastingSourceName, "");
            if (AnySpellPool == null)
            {
                return 0;
            }

            return AnySpellPool.ArrayCountByRank[Rank];
        }

        // The highest rank of the slots any spell can use, or 0 when the character has none.
        public int GetHighestDailySpellSlotRank()
        {
            for (int R = Slots.Length - 1; R > 0; R--)
            {
                if (GetDailySpellSlots(R) > 0)
                {
                    return R;
                }
            }

            return 0;
        }

        // The slots spent today that can come back, from the highest rank to the lowest: each spell of a character that prepares them, and each rank for the others.
        public List<string> GetSpentSlotNames(int MaximumRank)
        {
            if (PreparedSlots.PreparesSlotSpells())
            {
                return PreparedSlots.GetSpentSpellNames(MaximumRank);
            }

            List<string> ListSpentName = new List<string>();
            for (int R = MaximumRank; R > 0; R--)
            {
                if (Slots[R] < GetDailySpellSlots(R))
                {
                    ListSpentName.Add("Rank " + R);
                }
            }

            return ListSpentName;
        }

        // The spent slot with that name (GetSpentSlotNames) can be used again.
        public void RecoverSpellSlot(string SpentName)
        {
            if (PreparedSlots.PreparesSlotSpells())
            {
                PreparedSlots.RecoverSlot(SpentName);
                return;
            }

            for (int R = 1; R < Slots.Length; R++)
            {
                if ("Rank " + R == SpentName)
                {
                    ++Slots[R];
                }
            }
        }

        // Its companions prepare theirs with it.
        private void PrepareCompanionSpells()
        {
            foreach (CharacterCompanion OwnCompanion in Character.Companions.ListCompanion)
            {
                OwnCompanion.Creature.Combat.PrepareSpellSlots();
            }
        }

        // The slots of a rank that only the spells of a list can use, every day.
        public int GetDailyReservedSpellSlots(string SpellListName, int Rank)
        {
            SpellSlotPool ReservedPool = GetSpellSlotPool(SlotSpellcastingSourceName, SpellListName);
            if (ReservedPool == null)
            {
                return 0;
            }

            int SlotCount = ReservedPool.ArrayCountByRank[Rank];
            if (Rank > 0 && Rank == GetHighestDailySpellSlotRank())
            {
                SlotCount += ReservedPool.HighestRankCount;
            }

            return SlotCount;
        }

        // Daily preparations: every slot the character has each day is available again, a prepared caster prepares a spell in each, innate spells can be cast again,
        // and so can the carried items with daily uses, such as wands. The character prepares a staff. Its spells that last until then end.
        public void PrepareSpellSlots()
        {
            PrepareCompanionSpells();
            Character.ActiveSpells.EndSpellsAtDailyPreparations();
            EndImmunitiesAtDailyPreparations();
            for (int R = 0; R < Slots.Length; ++R)
            {
                Slots[R] = GetDailySpellSlots(R);
            }

            DicReservedSlotsBySpellListName.Clear();
            foreach (SpellSlotPool OwnedPool in ListSpellSlotPool)
            {
                if (OwnedPool.SpellListName.Length == 0 || !string.Equals(OwnedPool.SourceName, SlotSpellcastingSourceName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int[] ArrayReservedSlot = new int[Slots.Length];
                for (int R = 0; R < Slots.Length; ++R)
                {
                    ArrayReservedSlot[R] = GetDailyReservedSpellSlots(OwnedPool.SpellListName, R);
                }

                DicReservedSlotsBySpellListName.Add(OwnedPool.SpellListName, ArrayReservedSlot);
            }

            InnateUses.Refresh();
            Character.Inventory.RefreshDailyUses();
            bool PreparedSpellsChanged = PreparedSlots.Prepare();
            Character.Inventory.PrepareStaff(PreparedSlots.SpendSlotForStaff());
            if (PreparedSpellsChanged || Character.Spells.HasDrawnSpells())
            {
                Character.UpdateStats();
            }
        }

        public bool HasSpellcastingSource(string SourceName)
        {
            return DicSpellcastingSourceByName.ContainsKey(SourceName) || IsFooledItemSource(SourceName);
        }

        public bool HasAnySpellcastingSource()
        {
            return DicSpellcastingSourceByName.Count > 0;
        }

        public SpellcastingSource GetSpellcastingSource(string SourceName)
        {
            if (IsFooledItemSource(SourceName))
            {
                return FooledItem.Source;
            }

            return DicSpellcastingSourceByName[SourceName];
        }

        public bool HasSlotSpellcastingSource()
        {
            return SlotSpellcastingSourceName.Length > 0;
        }

        // The bonus to spell attack rolls of a source: its attribute plus the character's Spell Attack proficiency.
        public int SpellAttackModifier(string SourceName)
        {
            if (Character.MasterStatistics.SharesSpellcasting)
            {
                return Owner.Combat.GetBestSpellAttackModifier();
            }

            int AttackModifier = Score("Spell Attack", Character.GetAttributeModifier(GetSpellcastingSource(SourceName).Attribute));
            if (IsFooledItemSource(SourceName))
            {
                return FooledItem.GetModifier(Character, AttackModifier);
            }

            return AttackModifier;
        }

        // The best bonus to spell attack rolls among the sources the character casts from. 0 without one.
        public int GetBestSpellAttackModifier()
        {
            int BestModifier = 0;
            foreach (string SourceName in DicSpellcastingSourceByName.Keys)
            {
                BestModifier = Math.Max(BestModifier, SpellAttackModifier(SourceName));
            }

            return BestModifier;
        }

        // The best spell DC among the sources the character casts from. 0 without one.
        public int GetBestSpellDifficultyClass()
        {
            int BestDifficulty = 0;
            foreach (string SourceName in DicSpellcastingSourceByName.Keys)
            {
                BestDifficulty = Math.Max(BestDifficulty, SpellDifficultyClass(SourceName));
            }

            return BestDifficulty;
        }

        // The DC of the spells of a source: 10 plus its attribute plus the character's Spell DC proficiency, less the status penalty its conditions give its spells.
        public int SpellDifficultyClass(string SourceName)
        {
            if (Character.MasterStatistics.SharesSpellcasting)
            {
                return Owner.Combat.GetBestSpellDifficultyClass() - StatusPenalty("Spell");
            }

            int DifficultyModifier = Score("Spell DC", Character.GetAttributeModifier(GetSpellcastingSource(SourceName).Attribute));
            if (IsFooledItemSource(SourceName))
            {
                DifficultyModifier = FooledItem.GetModifier(Character, DifficultyModifier);
            }

            return 10 + DifficultyModifier - StatusPenalty("Spell");
        }

        private int Score(string Name, int Ability)
        {
            int UntrainedScore = Ability + Character.AutomaticBonuses.GetProficiencyBonus(Name);
            if (Character.DicProficiencyLevelByName == null)
            {
                return UntrainedScore;
            }

            ProficiencyLink Link;
            if (!Character.DicProficiencyLevelByName.TryGetValue(Name, out Link) || Link == null)
            {
                return UntrainedScore + GetUntrainedBonus(Name);
            }

            if (Link.ProficiencyRank == Proficiency.ProficiencyRanks.None)
            {
                return UntrainedScore + GetUntrainedBonus(Name);
            }

            if (Link.HasPrintedModifier)
            {
                return Link.GetValue();
            }

            return UntrainedScore + Character.Level + PracticeMath.RankBonus(Link.ProficiencyRank);
        }

        // What the character adds to a check it isn't trained for: only those of skills have such a bonus.
        public int GetUntrainedBonus(string ProficiencyPath)
        {
            if (Character.AutomaticBonuses.GetUntrainedSkillBonus() == 0 || !LifeSimCharacterParams.DicProficiencyByPath.TryGetValue(ProficiencyPath, out Proficiency CheckedProficiency))
            {
                return 0;
            }

            if (CheckedProficiency.Category != Proficiency.ProficiencyCategories.Skill && CheckedProficiency.Category != Proficiency.ProficiencyCategories.Lore)
            {
                return 0;
            }

            return Character.AutomaticBonuses.GetUntrainedSkillBonus();
        }

        // The modifier of a skill the character isn't trained in: its attributes, its bonuses to the skill and the worst status penalty to it.
        private int GetUntrainedSkillModifier(string SkillPath)
        {
            int Modifier = Character.AutomaticBonuses.GetProficiencyBonus(SkillPath) + GetUntrainedBonus(SkillPath) + Character.GetProficiencyItemBonus(SkillPath)
                + Character.ActiveSpells.GetSkillBonus(SkillPath);
            int WorstPenalty = StatusPenalty(SkillPath);
            foreach (PlayerCharacter.CharacterStats SkillAttribute in LifeSimCharacterParams.DicProficiencyByPath[SkillPath].ListStatModifier)
            {
                Modifier += Character.GetAttributeModifier(SkillAttribute);
                WorstPenalty = Math.Max(WorstPenalty, StatusPenalty(SkillAttribute.ToString()));
            }

            return Modifier - WorstPenalty;
        }

        internal void ClearSaveOutcomeChanges()
        {
            DicSaveOutcomeChange.Clear();
        }

        internal bool HasStrikeFortune()
        {
            return FirstStrikeFortuneFloor > 0;
        }

        internal int ApplyStrikeFortune(int Natural, bool FirstStrikeOfTurn)
        {
            if (!UseStrikeFortune || !FirstStrikeOfTurn || Natural >= 20)
            {
                return Natural;
            }

            return Math.Max(Natural, FirstStrikeFortuneFloor);
        }

        internal void ClearSaveStatusBonuses()
        {
            DicSaveStatusBonus.Clear();
        }

        public void RaiseSaveStatusBonus(string SavingThrow, int Bonus)
        {
            DicSaveStatusBonus.TryGetValue(SavingThrow, out int CurrentBonus);
            DicSaveStatusBonus[SavingThrow] = Math.Max(CurrentBonus, Bonus);
        }

        public void ClearConditionReliefs()
        {
            DicReliefByConditionName.Clear();
        }

        public void RaiseConditionRelief(string ConditionName, int Amount)
        {
            DicReliefByConditionName.TryGetValue(ConditionName, out int CurrentAmount);
            DicReliefByConditionName[ConditionName] = Math.Max(CurrentAmount, Amount);
        }

        public void ClearConditionSoftenings()
        {
            DicSofteningByConditionName.Clear();
        }

        public void RaiseConditionSoftening(string ConditionName, int Amount)
        {
            DicSofteningByConditionName[ConditionName] = Math.Max(GetConditionSoftening(ConditionName), Amount);
        }

        // How much lower than its value a condition counts for the character.
        public int GetConditionSoftening(string ConditionName)
        {
            DicSofteningByConditionName.TryGetValue(ConditionName, out int Amount);
            return Amount;
        }

        public void ClearRestRecoveries()
        {
            DicRestRecoveryByConditionName.Clear();
        }

        public void RaiseRestRecovery(string ConditionName, int AddedValue)
        {
            DicRestRecoveryByConditionName[ConditionName] = Math.Max(GetRestRecovery(ConditionName), AddedValue);
        }

        // How much more than usual a night of rest lowers a condition of the character.
        public int GetRestRecovery(string ConditionName)
        {
            DicRestRecoveryByConditionName.TryGetValue(ConditionName, out int AddedValue);
            return AddedValue;
        }

        public void CopyConditionReliefs(CharacterCombat SourceCombat)
        {
            foreach (KeyValuePair<string, int> SourceRelief in SourceCombat.DicReliefByConditionName)
            {
                DicReliefByConditionName.Add(SourceRelief.Key, SourceRelief.Value);
            }
        }

        // Lessens the condition the character is about to gain by what its own traits and the spells affecting it take from it.
        private void RelieveGainedCondition(ActiveCondition GainedCondition)
        {
            if (DicReliefByConditionName.TryGetValue(GainedCondition.Name, out int Amount))
            {
                GainedCondition.Value = Math.Max(0, GainedCondition.Value - Amount);
            }

            Character.ActiveSpells.RelieveGainedCondition(GainedCondition);
        }

        public void RaiseConditionDecrease(string ConditionName, int Amount)
        {
            DicDecreaseByConditionName[ConditionName] = Math.Max(Amount, GetConditionDecrease(ConditionName, 0));
        }

        public void ClearConditionDecreases()
        {
            DicDecreaseByConditionName.Clear();
        }

        private int GetConditionDecrease(string ConditionName, int UsualAmount)
        {
            if (DicDecreaseByConditionName.TryGetValue(ConditionName, out int OwnAmount))
            {
                return Math.Max(OwnAmount, UsualAmount);
            }

            return UsualAmount;
        }

        // The value of a condition the character has falls, and the condition ends at 0.
        public void LowerCondition(ActiveCondition LoweredCondition, int Amount)
        {
            LoweredCondition.Value = Math.Max(0, LoweredCondition.Value - GetConditionDecrease(LoweredCondition.Name, Amount));
            if (LoweredCondition.Value == 0)
            {
                EndCondition(LoweredCondition);
            }
        }

        internal void CopySaveModifiers(CharacterCombat SourceCombat)
        {
            foreach (KeyValuePair<string, int> SourceBonus in SourceCombat.DicSaveStatusBonus)
            {
                DicSaveStatusBonus.Add(SourceBonus.Key, SourceBonus.Value);
            }
            foreach (KeyValuePair<string, Dictionary<StrikeDegree, SavingThrowResult>> ActiveSave in SourceCombat.DicSaveOutcomeChange)
            {
                DicSaveOutcomeChange.Add(ActiveSave.Key, new Dictionary<StrikeDegree, SavingThrowResult>(ActiveSave.Value));
            }
        }

        // True for a character whose successes with the save are critical ones, as those of a seasoned fighter.
        public bool ImprovesSaveSuccess(string SavingThrow)
        {
            return DicSaveOutcomeChange.TryGetValue(SavingThrow, out Dictionary<StrikeDegree, SavingThrowResult> DicChange)
                && DicChange.TryGetValue(StrikeDegree.Success, out SavingThrowResult ChangedOutcome) && ChangedOutcome.Degree == StrikeDegree.CriticalSuccess;
        }

        public void SetSaveOutcome(string SavingThrow, StrikeDegree OriginalDegree, StrikeDegree NewDegree, int DamageDivisor)
        {
            if (!DicSaveOutcomeChange.TryGetValue(SavingThrow, out Dictionary<StrikeDegree, SavingThrowResult> DicChange))
            {
                DicChange = new Dictionary<StrikeDegree, SavingThrowResult>();
                DicSaveOutcomeChange.Add(SavingThrow, DicChange);
            }
            DicChange[OriginalDegree] = new SavingThrowResult(NewDegree, DamageDivisor);
        }

        public StrikeDegree GetSaveDegree(string SavingThrow, int Natural, int Bonus, int Penalty, int DC)
        {
            return GetSaveResult(SavingThrow, Natural, Bonus, Penalty, DC).Degree;
        }

        // The creature's modifier to the save, less the worst of its status penalties to it and the status penalty of the effect it saves against, and less its
        // circumstance and untyped penalties to it. GetSaveResult adds the bonuses its spells give.
        public int GetSaveModifier(string Save, int EffectStatusPenalty)
        {
            int Modifier = Fortitude;
            if (Save == "Reflex")
            {
                Modifier = Reflex;
            }
            else if (Save == "Will")
            {
                Modifier = Will;
            }

            int SaveCircumstancePenalty = Math.Max(CircumstancePenalty(Save), CircumstancePenalty("Save"));
            int UntypedPenalty = Math.Max(Character.ActiveSpells.GetPenalty("Untyped", Save), Character.ActiveSpells.GetPenalty("Untyped", "Save"));
            Modifier += Character.ActiveSpells.GetMythicBonus(Save, Training(Save));
            return Modifier - Math.Max(GetSaveStatusPenalty(Save), EffectStatusPenalty) - SaveCircumstancePenalty - UntypedPenalty;
        }

        // The best status bonus to the save, from the character's own effects or the spells affecting it.
        public int GetSaveStatusBonus(string Save)
        {
            DicSaveStatusBonus.TryGetValue(Save, out int StatusBonus);
            return Math.Max(StatusBonus, Character.ActiveSpells.GetBonus("Status", Save));
        }

        // The worst status penalty to the save, counting penalties to all saves.
        public int GetSaveStatusPenalty(string Save)
        {
            return Math.Max(StatusPenalty(Save), StatusPenalty("Save"));
        }

        public SavingThrowResult GetSaveResult(string SavingThrow, int Natural, int Bonus, int Penalty, int DC)
        {
            return GetSaveResult(SavingThrow, Natural, Bonus, Penalty, DC, 0);
        }

        internal SavingThrowResult GetSaveResult(string SavingThrow, int Natural, int Bonus, int Penalty, int DC, int EffectStatusBonus)
        {
            return GetSaveResult(SavingThrow, Natural, Bonus, Penalty, DC, EffectStatusBonus, 0);
        }

        // EffectStatusBonus and EffectCircumstanceBonus: bonuses to this save only, as a reaction's, which don't stack with the character's own of the same kind.
        public SavingThrowResult GetSaveResult(string SavingThrow, int Natural, int Bonus, int Penalty, int DC, int EffectStatusBonus, int EffectCircumstanceBonus)
        {
            int StatusBonus = Math.Max(GetSaveStatusBonus(SavingThrow), EffectStatusBonus);
            int CircumstanceBonus = Math.Max(Character.ActiveSpells.GetBonus("Circumstance", SavingThrow), EffectCircumstanceBonus);
            CircumstanceBonus = Math.Max(CircumstanceBonus, ShieldBlock.GetRaisedSaveBonus(Character, SavingThrow));
            if (HasFlag(ConditionRules.NoBonusesFlag))
            {
                StatusBonus = 0;
                CircumstanceBonus = 0;
            }

            int ItemBonus = Character.ActiveSpells.GetBonus("Item", SavingThrow);
            StrikeDegree Degree = PracticeMath.Degree(Natural, Bonus + StatusBonus + CircumstanceBonus + ItemBonus, Penalty, DC);
            if (DicSaveOutcomeChange.TryGetValue(SavingThrow, out Dictionary<StrikeDegree, SavingThrowResult> DicChange)
                && DicChange.TryGetValue(Degree, out SavingThrowResult ChangedOutcome))
            {
                return ChangedOutcome;
            }
            return new SavingThrowResult(Degree, 1);
        }

        public ActiveCondition FindCondition(string Name)
        {
            return FindCondition(Name, true);
        }

        private ActiveCondition FindCondition(string Name, bool IncludePersistent, bool IncludeIndependent = true)
        {
            ActiveCondition Strongest = null;
            foreach (ActiveCondition Condition in Conditions)
            {
                if (Condition.Name == Name && (IncludePersistent || Condition.PersistentDamage == null) && (IncludeIndependent || !Condition.Independent)
                    && (Strongest == null || Condition.Value > Strongest.Value))
                {
                    Strongest = Condition;
                }
            }
            return Strongest;
        }

        // Keeps the creature among those it damaged since its turn started.
        public void NoteHurt(PlayerCharacter HurtCreature)
        {
            if (HurtCreature != Character && !ListHurtThisTurn.Contains(HurtCreature))
            {
                ListHurtThisTurn.Add(HurtCreature);
            }
        }

        public void TakeCondition(RollCondition Incoming, PlayerCharacter Source)
        {
            TakeCondition(Incoming, Source, null);
        }

        // The attacker knocks the character down, which the character can answer, as one that takes it down with it.
        public void KnockProne(PlayerCharacter Attacker)
        {
            RollCondition ProneCondition = new RollCondition();
            ProneCondition.Name = "Prone";
            TakeCondition(ProneCondition, Attacker);
        }

        public ActiveCondition AddIndependentCondition(RollCondition Incoming, PlayerCharacter Source)
        {
            BattleCondition.Ensure(Incoming);
            ActiveCondition Condition = ActiveCondition.From(Incoming, Source);
            Condition.Independent = true;
            Condition.Source = Source;
            Conditions.Add(Condition);
            RaiseSpeed(Condition.Speed);
            return Condition;
        }

        internal void TakeCondition(RollCondition Incoming, PlayerCharacter Source, DamagePacket PersistentDamage)
        {
            if (Incoming == null || !Incoming.IsDrawnByCastDie())
            {
                return;
            }

            if (IsImmune(Incoming.Name))
            {
                EffectImmunity.ReportImmunity(Character, Incoming.Name);
                return;
            }

            BattleCondition.Ensure(Incoming);
            Incoming.RollRounds();
            if (Incoming.Clock == ConditionRules.MoveClock)
            {
                Incoming.StartPosition = Character.Position;
                Incoming.StartFrame = CombatFrame.FrameOf(Character);
            }

            if (Incoming.Scope == "Sight")
            {
                SeesConcealed = true;
                return;
            }

            if (Incoming.SourceSpell != null && !Incoming.SourceSpell.ListConditionBearer.Contains(Character))
            {
                Incoming.SourceSpell.ListConditionBearer.Add(Character);
            }

            // Turning invisible: each combatant that sees the character now knows its space, the others lose it.
            if (CombatEncounter != null && BattleCondition.Listed(Incoming.Flag, EncounterSight.InvisibleFlag) && !ConditionRules.IsInvisible(Character))
            {
                CombatEncounter.Fight.Awareness.NoteBecomingInvisible(CombatEncounter.Fight, Character);
            }

            ActiveCondition Have = null;
            foreach (ActiveCondition ExistingCondition in Conditions)
            {
                if (ExistingCondition.Independent || ExistingCondition.Name != Incoming.Name || ExistingCondition.PersistentDamage != PersistentDamage)
                {
                    continue;
                }

                if (BattleCondition.IsTimedBySource(Incoming.Clock))
                {
                    if (ExistingCondition.Clock == Incoming.Clock && ExistingCondition.Source == Source)
                    {
                        Have = ExistingCondition;
                        break;
                    }
                }
                else if (!BattleCondition.IsTimedBySource(ExistingCondition.Clock))
                {
                    Have = ExistingCondition;
                    break;
                }
            }
            if (Have == null)
            {
                Have = ActiveCondition.From(Incoming, Source);
                Have.PersistentDamage = PersistentDamage;
                RelieveGainedCondition(Have);
                if (Incoming.Value > 0 && Have.Value <= 0)
                {
                    return;
                }

                Conditions.Add(Have);
                if (CombatEncounter != null)
                {
                    CombatEncounter.Fight.OfferGainedCondition(Character, Have);
                }
            }
            else
            {
                if (Incoming.Value > Have.Value)
                {
                    ActiveCondition GainedCondition = ActiveCondition.From(Incoming, Source);
                    RelieveGainedCondition(GainedCondition);
                    Have.Value = Math.Max(Have.Value, GainedCondition.Value);
                }

                if (Incoming.Floor > Have.Floor)
                {
                    Have.Floor = Incoming.Floor;
                }

                int Kept = Have.Value;
                int KeptFloor = Have.Floor;
                int KeptRounds = Math.Max(Have.Rounds, Incoming.Rounds);
                Have.Copy(Incoming, Source);
                Have.Value = Kept;
                Have.Floor = KeptFloor;
                if (Incoming.Clock == "ActionRecovery")
                {
                    Have.Actions = Kept;
                }
                if (BattleCondition.IsTimedBySource(Incoming.Clock))
                {
                    Have.Rounds = KeptRounds;
                }
            }

            RaiseSpeed(Have.Speed);
            ConditionRules.RefreshDrainedHitPoints(Character);
        }

        internal void RemovePersistentDamageAt(int Index)
        {
            DamagePacket Packet = Persistent[Index];
            Persistent.RemoveAt(Index);
            bool SpeedChanged = false;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                if (Condition.PersistentDamage == Packet)
                {
                    SpeedChanged |= Condition.Speed > 0;
                    Conditions.RemoveAt(C);
                }
            }
            if (SpeedChanged)
            {
                RefreshSpeed();
            }
        }

        internal void ClearPersistentDamage()
        {
            for (int P = Persistent.Count - 1; P >= 0; P--)
            {
                RemovePersistentDamageAt(P);
            }
            PersistentDamageRemaining = 0d;
        }

        public int StatusPenalty(string Roll)
        {
            int Worst = Character.ActiveSpells.GetPenalty("Status", Roll);
            if (LatestAction != null && RollNames.IsOfAction(Roll))
            {
                Worst = Math.Max(Worst, LatestAction.GetStatusPenalty());
            }

            if (Roll == "AC" || Roll == "Reflex" || Roll == "DEX")
            {
                if (Character.Inventory.IsEncumbered())
                {
                    Worst = Math.Max(Worst, 1);
                }

                // A battle form has its own body.
                if (!Character.BattleForm.HasForm())
                {
                    Worst = Math.Max(Worst, PassiveClumsiness);
                }

                foreach (Weapon HeldWeapon in GetHeldWeapons())
                {
                    Worst = Math.Max(Worst, HeldWeapon.WielderClumsiness);
                }
            }

            for (int C = 0; C < Conditions.Count; C++)
            {
                ActiveCondition Condition = Conditions[C];
                if (BattleCondition.AffectsRoll(Condition.Status, Roll) && !Condition.PenaltiesAgainstSourceOnly && Condition.StatusPenaltyTraitPaths.Length == 0)
                {
                    Worst = Math.Max(Worst, Condition.GetStatusPenalty() - GetConditionSoftening(Condition.Name));
                }
            }

            return Worst;
        }

        public int GetAcrobaticsModifier()
        {
            int OwnModifier = Score("Acrobatics", Character.DEX) + Character.GetProficiencyItemBonus("Acrobatics");
            return Character.BattleForm.GetSkillModifier("Acrobatics", OwnModifier) + Character.ActiveSpells.GetSkillBonus("Acrobatics")
                - Math.Max(StatusPenalty("Acrobatics"), StatusPenalty("DEX")) - GetArmorCheckPenalty("Acrobatics");
        }

        public int GetPerceptionDC()
        {
            return 10 + Perception + Character.ActiveSpells.GetPerceptionBonus() - StatusPenalty("Perception") - CircumstancePenalty("Perception");
        }

        public int GetStealthModifier()
        {
            int OwnModifier = Score("Stealth", Character.DEX) + Character.GetProficiencyItemBonus("Stealth");
            return Character.BattleForm.GetSkillModifier("Stealth", OwnModifier) + Character.ActiveSpells.GetSkillBonus("Stealth")
                - Math.Max(StatusPenalty("Stealth"), StatusPenalty("DEX")) - GetArmorCheckPenalty("Stealth");
        }

        public int GetPerformanceModifier()
        {
            int OwnModifier = Score("Performance", Character.CHA) + Character.GetProficiencyItemBonus("Performance");
            return Character.BattleForm.GetSkillModifier("Performance", OwnModifier) + Character.ActiveSpells.GetSkillBonus("Performance")
                - Math.Max(StatusPenalty("Performance"), StatusPenalty("CHA"));
        }

        // The modifier of a check with the skill, by its name. 0 for one the character never trained, but for Acrobatics, Athletics, Performance and Stealth.
        // The condition of that name the creature gave to this one. Null when it didn't.
        public ActiveCondition FindConditionFrom(string ConditionName, PlayerCharacter OriginCreature)
        {
            foreach (ActiveCondition HeldCondition in Conditions)
            {
                if (HeldCondition.Name == ConditionName && HeldCondition.OriginCreature == OriginCreature)
                {
                    return HeldCondition;
                }
            }

            return null;
        }

        // The first of the named conditions the character has from an effect with the trait, which it never put aside. Null for none.
        // ConditionNames: separated by |, the worst first.
        public ActiveCondition FindConditionFromTrait(string ConditionNames, string TraitPath)
        {
            foreach (string ConditionName in ConditionNames.Split('|'))
            {
                ActiveCondition HeldCondition = FindCondition(ConditionName);
                if (HeldCondition != null && !HeldCondition.WasSuspended && HeldCondition.OriginSpell != null && HeldCondition.OriginSpell.CastSpell.HasTrait(TraitPath))
                {
                    return HeldCondition;
                }
            }

            return null;
        }

        // The condition does nothing to the character until so many of its turns end, as one it found a way around. It can be put aside only once.
        public void SuspendCondition(ActiveCondition HeldCondition, int TurnEnds)
        {
            HeldCondition.WasSuspended = true;
            EndCondition(HeldCondition);
            ListSuspendedCondition.Add(new SuspendedCondition(HeldCondition, TurnEnds));
        }

        // The character suffers nothing from the condition until so many of its turns end, however often it is put aside, as while it listens to a song.
        public void PutConditionAside(string ConditionName, int TurnEnds)
        {
            foreach (SuspendedCondition PutAsideCondition in ListSuspendedCondition)
            {
                if (PutAsideCondition.HeldCondition.Name == ConditionName)
                {
                    PutAsideCondition.TurnEndsLeft = Math.Max(PutAsideCondition.TurnEndsLeft, TurnEnds);
                }
            }

            ActiveCondition HeldCondition = FindCondition(ConditionName);
            if (HeldCondition != null)
            {
                EndCondition(HeldCondition);
                ListSuspendedCondition.Add(new SuspendedCondition(HeldCondition, TurnEnds));
            }
        }

        // The condition put aside comes back at once, as when the spell that held it ends.
        public void ReturnConditionAside(string ConditionName)
        {
            for (int S = ListSuspendedCondition.Count - 1; S >= 0; S--)
            {
                SuspendedCondition PutAsideCondition = ListSuspendedCondition[S];
                if (PutAsideCondition.HeldCondition.Name == ConditionName)
                {
                    ListSuspendedCondition.RemoveAt(S);
                    Conditions.Add(PutAsideCondition.HeldCondition);
                    RefreshSpeed();
                }
            }
        }

        public bool HasConditionAside(string ConditionName)
        {
            foreach (SuspendedCondition PutAsideCondition in ListSuspendedCondition)
            {
                if (PutAsideCondition.HeldCondition.Name == ConditionName)
                {
                    return true;
                }
            }

            return false;
        }

        // As a turn of the character ends: the conditions put aside long enough come back.
        public void ReturnSuspendedConditions()
        {
            for (int S = ListSuspendedCondition.Count - 1; S >= 0; S--)
            {
                SuspendedCondition PutAsideCondition = ListSuspendedCondition[S];
                PutAsideCondition.TurnEndsLeft--;
                if (PutAsideCondition.TurnEndsLeft <= 0)
                {
                    ListSuspendedCondition.RemoveAt(S);
                    Conditions.Add(PutAsideCondition.HeldCondition);
                    RefreshSpeed();
                }
            }
        }

        // True when the creature suffers from a condition this one takes advantage of.
        public bool FindsOpeningIn(PlayerCharacter Target)
        {
            foreach (string OpeningConditionName in ListOpeningConditionName)
            {
                if (Target.Combat.FindCondition(OpeningConditionName) != null)
                {
                    return true;
                }
            }

            return false;
        }

        // The skill it can roll for initiative when it is as good as Perception, the best of them.
        public void ChooseInitiativeSkill()
        {
            InitiativeSkill = string.Empty;
            int BestModifier = Perception;
            foreach (string UsableSkill in ListInitiativeSkill)
            {
                int SkillModifier = GetSkillCheckModifier(UsableSkill);
                if (SkillModifier > BestModifier || (SkillModifier == BestModifier && InitiativeSkill.Length == 0))
                {
                    BestModifier = SkillModifier;
                    InitiativeSkill = UsableSkill;
                }
            }
        }

        public int GetInitiativeModifier()
        {
            int ArmorPenalty = 0;
            if (WornArmor != null && !PrintedArmor)
            {
                ArmorPenalty = WornArmor.GetInitiativePenalty(Character.STR);
            }

            if (InitiativeSkill.Length == 0)
            {
                return Perception - ArmorPenalty;
            }

            return GetSkillCheckModifier(InitiativeSkill) - ArmorPenalty;
        }

        public bool DeniesAdvantageOf(PlayerCharacter Attacker)
        {
            return DeniesAdvantage && Attacker.Level <= Character.Level;
        }

        public int GetSkillCheckModifier(string SkillName)
        {
            switch (SkillName)
            {
                case "Acrobatics":
                    return GetAcrobaticsModifier();

                case "Athletics":
                    return GetAthleticsModifier();

                case "Stealth":
                    return GetStealthModifier();

                case "Performance":
                    return GetPerformanceModifier();

                default:
                    if (!Character.DicProficiencyLevelByName.TryGetValue(SkillName, out ProficiencyLink Training) || Training.ProficiencyRank == Proficiency.ProficiencyRanks.None)
                    {
                        return GetUntrainedSkillModifier(SkillName) - GetArmorCheckPenalty(SkillName);
                    }

                    return Training.GetCheckModifier(Character) - GetArmorCheckPenalty(SkillName);
            }
        }

        // The modifier of a check with the skill that is an attack, as to Trip or to Escape: the armor doesn't hinder it.
        public int GetSkillAttackModifier(string SkillName)
        {
            return GetSkillCheckModifier(SkillName) + GetArmorCheckPenalty(SkillName);
        }

        // The rank it has with the skill now, which a spell can raise.
        public Proficiency.ProficiencyRanks GetSkillRank(string SkillPath)
        {
            return Character.ActiveSpells.GetRaisedSkillRank(SkillPath, GetOwnSkillRank(SkillPath));
        }

        // The rank it learned.
        public Proficiency.ProficiencyRanks GetOwnSkillRank(string SkillPath)
        {
            ProficiencyLink Training;
            if (!Character.DicProficiencyLevelByName.TryGetValue(SkillPath, out Training))
            {
                return Proficiency.ProficiencyRanks.None;
            }

            return Training.ProficiencyRank;
        }

        // True when it can attempt an action that asks for training in the skill, as to Disarm: it is trained in it, or does without.
        public bool CanUseTrainedAction(string SkillPath)
        {
            return UsesUntrainedActions || GetSkillRank(SkillPath) > Proficiency.ProficiencyRanks.None || Character.ActiveSpells.UsesSkillUntrained(SkillPath);
        }

        // Its circumstance bonus to such an action with a skill it isn't trained in.
        public int GetUntrainedActionBonus(string SkillPath)
        {
            if (GetSkillRank(SkillPath) > Proficiency.ProficiencyRanks.None)
            {
                return 0;
            }

            return UntrainedActionBonus;
        }

        // What becomes of the degree another creature rolled against it for an action, as a Grapple.
        public StrikeDegree GetOpponentDegree(string ActionName, StrikeDegree RolledDegree)
        {
            StrikeDegree ChangedDegree = RolledDegree;
            foreach (OpponentCheckChange CheckChange in ListOpponentCheckChange)
            {
                ChangedDegree = CheckChange.GetDegree(Character, ActionName, ChangedDegree);
            }

            return ChangedDegree;
        }

        // What it makes of the degree it rolled for an action, as Escape. SkillName: empty for an attack roll or a Perception check.
        public StrikeDegree GetImprovedDegree(string ActionName, string SkillName, StrikeDegree RolledDegree)
        {
            StrikeDegree BestDegree = RolledDegree;
            foreach (CheckImprovement KnownImprovement in ListCheckImprovement)
            {
                if (KnownImprovement.FinalDegree > BestDegree && KnownImprovement.Improves(ActionName, GetSkillRank(SkillName), RolledDegree))
                {
                    BestDegree = KnownImprovement.FinalDegree;
                }
            }

            return BestDegree;
        }

        public void ClearSkillSubstitutes()
        {
            ListSkillSubstitute.Clear();
        }

        public void AddSkillSubstitute(SkillSubstitute LearnedSubstitute)
        {
            ListSkillSubstitute.Add(LearnedSubstitute);
        }

        // The skills it can use for an action that asks for the skill.
        public List<string> GetSubstituteSkills(string AskedSkillPath)
        {
            List<string> ListSkillPath = new List<string>();
            foreach (SkillSubstitute LearnedSubstitute in ListSkillSubstitute)
            {
                if (LearnedSubstitute.Replaces(AskedSkillPath))
                {
                    ListSkillPath.Add(LearnedSubstitute.SkillPath);
                }
            }

            return ListSkillPath;
        }

        // The skill itself, or the one it uses instead when it is better with it.
        public string GetUsableSkill(string AskedSkillPath)
        {
            string BestSkillPath = AskedSkillPath;
            foreach (string SubstitutePath in GetSubstituteSkills(AskedSkillPath))
            {
                if (GetSkillCheckModifier(SubstitutePath) > GetSkillCheckModifier(BestSkillPath))
                {
                    BestSkillPath = SubstitutePath;
                }
            }

            return BestSkillPath;
        }

        // True when the source is the item it fooled, which still works for it.
        private bool IsFooledItemSource(string SourceName)
        {
            return SourceName == TrickedItem.SourceName && FooledItem != null && FooledItem.IsActive(Character);
        }

        public bool HasFooled(Item CastItem)
        {
            return FooledItem != null && FooledItem.FooledItem == CastItem && FooledItem.IsActive(Character);
        }

        // What the worn armor takes from a check with the skill, for one that isn't an attack. 0 for a skill that is neither of Strength nor of Dexterity.
        // The printed skills of a creature count its armor already, and a battle form absorbs it.
        public int GetArmorCheckPenalty(string SkillName)
        {
            if (WornArmor == null || PrintedArmor || Character.BattleForm.HasForm())
            {
                return 0;
            }

            switch (SkillName)
            {
                case "Acrobatics":
                case "Athletics":
                    return WornArmor.GetAgilityPenalty(Character.STR, WildSkills.Surroundings.IsIn(NaturalSurroundings.Terrains.Aquatic));

                case "Stealth":
                    int QuietReduction = 0;
                    if (Training(WornArmor.Category) > 0)
                    {
                        QuietReduction = ArmorStealthReduction;
                    }

                    return WornArmor.GetStealthPenalty(Character.STR, QuietReduction);

                case "Thievery":
                    return WornArmor.GetCheckPenalty(Character.STR);

                default:
                    return 0;
            }
        }

        // What the worn armor adds to a save against an effect that damages. 0 for a save other than Reflex.
        public int GetCoveringBonus(string Save)
        {
            if (Save != "Reflex" || WornArmor == null || PrintedArmor || Character.BattleForm.HasForm())
            {
                return 0;
            }

            return WornArmor.GetCoveringBonus(Character.DEX);
        }

        // How far a Crawl goes. 0 for a creature too slow for it.
        public int GetCrawlFeet()
        {
            int SpeedFeet = PracticeMath.LandSpeedFeet(Character);
            if (SpeedFeet < 10)
            {
                return 0;
            }

            return Math.Max(5, SpeedFeet * CrawlSpeedPercent / 100);
        }

        public void ClearEscapeAttackPenalties()
        {
            DicEscapeAttackPenaltyBySkill.Clear();
        }

        public void LowerEscapeAttackPenalty(string SkillName, int Penalty)
        {
            int KnownPenalty;
            if (DicEscapeAttackPenaltyBySkill.TryGetValue(SkillName, out KnownPenalty))
            {
                Penalty = Math.Min(Penalty, KnownPenalty);
            }

            DicEscapeAttackPenaltyBySkill[SkillName] = Penalty;
        }

        // The multiple attack penalty of an attempt to Escape with the skill now. SkillName: that of an unarmed attack isn't one.
        public int GetEscapeAttackPenalty(string SkillName)
        {
            int AttackPenalty = PracticeMath.MapPenalty(StrikesThisTurn);
            int PracticedPenalty;
            if (DicEscapeAttackPenaltyBySkill.TryGetValue(SkillName, out PracticedPenalty))
            {
                return Math.Min(AttackPenalty, PracticedPenalty * Math.Min(2, StrikesThisTurn));
            }

            return AttackPenalty;
        }

        public void ClearWaterStride()
        {
            WaterStrideGroundPercent = -1;
            StandsOnWater = false;
        }

        public void LowerWaterStrideGround(int GroundPercent)
        {
            if (WaterStrideGroundPercent < 0 || GroundPercent < WaterStrideGroundPercent)
            {
                WaterStrideGroundPercent = GroundPercent;
            }
        }

        public bool StridesOverWater()
        {
            return WaterStrideGroundPercent >= 0;
        }

        // True when a Stride that goes so far over the ground has the momentum to cross water.
        public bool HasWaterMomentum(float GroundUnits)
        {
            return StridesOverWater() && GroundUnits >= PracticeMath.StrideUnits(Character) * WaterStrideGroundPercent / 100f - 1f;
        }

        public int GetAthleticsModifier()
        {
            int OwnModifier = Athletics + Character.GetProficiencyItemBonus("Athletics");
            return Character.BattleForm.GetSkillModifier("Athletics", OwnModifier) + Character.ActiveSpells.GetSkillBonus("Athletics") - GetAthleticsStatusPenalty()
                - GetArmorCheckPenalty("Athletics");
        }

        public int GetAthleticsStatusPenalty()
        {
            return Math.Max(StatusPenalty("Athletics"), StatusPenalty("STR"));
        }

        public int CircumstancePenalty(string Roll)
        {
            int Worst = Character.ActiveSpells.GetPenalty("Circumstance", Roll);
            if (Roll == "AC" && HasGrappleHold(false))
            {
                Worst = 2;
            }
            for (int C = 0; C < Conditions.Count; C++)
            {
                ActiveCondition Condition = Conditions[C];
                if (!BattleCondition.Listed(Condition.Circumstance, Roll) || Condition.PenaltiesAgainstSourceOnly || IsGuardedFrom(Condition, Roll))
                {
                    continue;
                }

                int Amount;
                if (Condition.CircumstanceValue > 0)
                {
                    Amount = Condition.CircumstanceValue;
                }
                else
                {
                    Amount = Condition.Value;
                }
                if (Amount > Worst)
                {
                    Worst = Amount;
                }
            }

            return Worst;
        }

        // The worst circumstance penalty to an attempt to Escape made with the roll: one to the roll, or one to Escape alone, as in a firm grasp.
        public int GetEscapePenalty(string Roll)
        {
            return Math.Max(CircumstancePenalty(Roll), CircumstancePenalty(RollNames.Escape));
        }

        // Being prone doesn't open the guard of a creature that knows how to fight from the ground.
        private bool IsGuardedFrom(ActiveCondition HeldCondition, string Roll)
        {
            return GuardsWhileProne && Roll == "AC" && HeldCondition.Name == "Prone";
        }

        internal int ConsumeActionLoss(int AvailableActions)
        {
            Dictionary<string, int> DicActionLoss = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (ActiveCondition ExistingCondition in Conditions)
            {
                if (ExistingCondition.Clock != "ActionRecovery" && ExistingCondition.Actions > 0
                    && (!DicActionLoss.TryGetValue(ExistingCondition.Name, out int Loss) || Loss < ExistingCondition.Actions))
                {
                    DicActionLoss[ExistingCondition.Name] = ExistingCondition.Actions;
                }
            }

            int Total = 0;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                if (Condition.Clock != "ActionRecovery")
                {
                    continue;
                }

                int Lost = Math.Min(AvailableActions - Total, Condition.Actions);
                Total += Lost;
                Condition.Actions -= Lost;
                Condition.Value -= Lost;
                if (DicActionLoss.TryGetValue(Condition.ActionLossOverlap, out int OtherLoss))
                {
                    DicActionLoss[Condition.ActionLossOverlap] = Math.Max(0, OtherLoss - Lost);
                }
                if (Condition.Actions == 0)
                {
                    Conditions.RemoveAt(C);
                }
            }
            foreach (int Loss in DicActionLoss.Values)
            {
                Total += Loss;
            }
            return Math.Min(AvailableActions, Total);
        }

        internal bool WaitsForActionRecovery()
        {
            foreach (ActiveCondition Condition in Conditions)
            {
                if (Condition.Clock == "ActionRecovery" && Condition.Actions > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public bool LosesReaction()
        {
            for (int C = 0; C < Conditions.Count; C++)
            {
                bool StopsReactions = Conditions[C].LosesReaction || Conditions[C].PreventsActions || LifeSimCharacterParams.Rules.StopsReactions(Conditions[C].Name);
                if (StopsReactions && Conditions[C].Value > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public bool PreventsActions()
        {
            foreach (ActiveCondition Condition in Conditions)
            {
                if (Condition.PreventsActions && Condition.Value > 0)
                {
                    return true;
                }
            }
            return false;
        }

        internal void EndConditionsOnDamage(bool AllowsFlatCheck)
        {
            bool SpeedChanged = false;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                // A condition such as confused ends on a flat check each time the character takes damage.
                bool EndsByFlatCheck = AllowsFlatCheck && Condition.Asset != null && Condition.Asset.DamageFlatCheck > 0 && RandomHelper.Next(20) + 1 >= Condition.Asset.DamageFlatCheck;
                if (Condition.EndsOnDamage || EndsByFlatCheck)
                {
                    SpeedChanged |= Condition.Speed > 0;
                    Conditions.RemoveAt(C);
                }
            }
            if (SpeedChanged)
            {
                RefreshSpeed();
            }
        }

        // The flat check DC its conditions give to target the character, such as concealed. EncounterSight adds its invisibility and the light where it stands.
        // Hiding leaves out the concealment that makes the location of the character obvious.
        public int GetConditionFlatCheckDC(bool IgnoreConcealment, bool Hiding)
        {
            return HighestCheck(IgnoreConcealment, Hiding);
        }

        public int GetConditionFlatCheckDC(bool IgnoreConcealment)
        {
            return HighestCheck(IgnoreConcealment, false);
        }

        public void AddFlight(EncounterFlight AddedFlight)
        {
            for (int F = ListOtherFlight.Count - 1; F >= 0; F--)
            {
                if (ListOtherFlight[F].HasSameSource(AddedFlight))
                {
                    ListOtherFlight.RemoveAt(F);
                }
            }
            if (Flight != null && !Flight.HasSameSource(AddedFlight))
            {
                if (Flight.Rule.PassableThicknessFeet > AddedFlight.Rule.PassableThicknessFeet)
                {
                    ListOtherFlight.Add(AddedFlight);
                    return;
                }
                ListOtherFlight.Add(Flight);
            }
            bool Held = Flight != null && Flight.Holding;
            Flight = AddedFlight;
            if (Held)
            {
                Flight.SetPosition(Character, false);
            }
        }

        // Gives the creature the flight its own fly Speed lets it make in a fight, and takes it back once it has none anymore.
        public void UpdateOwnFlight()
        {
            if (CombatEncounter == null)
            {
                return;
            }

            EncounterFlight OwnFlight = GetOwnFlight();
            int SpeedFeet = OwnFlySpeedFeet;
            if (FliesAtLandSpeed)
            {
                SpeedFeet = 0;
            }

            if (OwnFlySpeedFeet == 0)
            {
                if (OwnFlight != null)
                {
                    OwnFlight.End();
                    AdvanceFlights();
                }
            }
            else if (OwnFlight == null || OwnFlight.Rule.SpeedFeet != SpeedFeet || OwnFlight.Rule.MinimumSpeedFeet != OwnFlySpeedFeet)
            {
                AddFlight(new EncounterFlight(new EncounterFlightRule(false, SpeedFeet, OwnFlySpeedFeet)));
            }
        }

        // Null for a creature without a fly Speed of its own, or out of a fight.
        private EncounterFlight GetOwnFlight()
        {
            if (Flight != null && Flight.IsOwn())
            {
                return Flight;
            }

            foreach (EncounterFlight OtherFlight in ListOtherFlight)
            {
                if (OtherFlight.IsOwn())
                {
                    return OtherFlight;
                }
            }

            return null;
        }

        internal void AdvanceFlights()
        {
            for (int F = ListOtherFlight.Count - 1; F >= 0; F--)
            {
                if (!ListOtherFlight[F].IsActive())
                {
                    ListOtherFlight.RemoveAt(F);
                }
            }
            if (Flight == null || Flight.IsActive())
            {
                return;
            }
            if (ListOtherFlight.Count == 0)
            {
                EndFlights();
                return;
            }
            bool Held = Flight.Holding;
            int LastFlight = ListOtherFlight.Count - 1;
            Flight = ListOtherFlight[LastFlight];
            ListOtherFlight.RemoveAt(LastFlight);
            if (Held)
            {
                Flight.SetPosition(Character, false);
            }
        }

        // The spells of the flights ended: the creature falls from where it flies, or floats down with a flight that lands gently.
        internal void EndFlights()
        {
            if (Flight != null)
            {
                Flight.EndWithSpell(Character);
                Flight = null;
            }
            ListOtherFlight.Clear();
        }

        internal int GetFlightLandSpeed(int SpeedFeet)
        {
            int EffectiveSpeed = SpeedFeet;
            if (Flight != null)
            {
                EffectiveSpeed = Flight.Rule.GetLandSpeedFeet(SpeedFeet);
            }
            foreach (EncounterFlight OtherFlight in ListOtherFlight)
            {
                EffectiveSpeed = Math.Min(EffectiveSpeed, OtherFlight.Rule.GetLandSpeedFeet(SpeedFeet));
            }
            return EffectiveSpeed;
        }

        // Hiding counts only the concealment the character can Hide or Sneak with.
        internal int GetSpellVisibilityCheck(PlayerCharacter Observer, bool IgnoreConcealment, bool Hiding)
        {
            if (CombatEncounter == null)
            {
                return 0;
            }
            bool Moving = StartingMoveAction || CombatEncounter.IsMoving(Character);
            bool InBrightLight = EncounterLight.GetLightLevel(CombatEncounter.Fight, Character) == EncounterLight.LightLevels.Bright;
            return Character.ActiveSpells.GetVisibilityCheck(Observer, Moving, IgnoreConcealment, InBrightLight, Hiding);
        }

        /// <summary>
        /// The highest spell rank from MinimumRank that still has a slot the spell can use, or 0 when every such slot from that rank is spent.
        /// </summary>
        public int GetHighestSpellSlotRank(string SpellPath, int MinimumRank)
        {
            for (int R = Slots.Length - 1; R >= MinimumRank && R > 0; R--)
            {
                if (HasSpellSlot(SpellPath, R))
                {
                    return R;
                }
            }

            return 0;
        }

        // True when a slot of the rank that the spell can use is left today.
        public bool HasSpellSlot(string SpellPath, int SpellRank)
        {
            return Slots[SpellRank] > 0 || GetReservedSpellSlotListName(SpellPath, SpellRank).Length > 0;
        }

        // The list of a reserved slot left at the rank that the spell can use, or an empty name when there is none.
        private string GetReservedSpellSlotListName(string SpellPath, int SpellRank)
        {
            foreach (KeyValuePair<string, int[]> ReservedSlots in DicReservedSlotsBySpellListName)
            {
                if (ReservedSlots.Value[SpellRank] > 0 && IsInSpellList(ReservedSlots.Key, SpellPath))
                {
                    return ReservedSlots.Key;
                }
            }

            return "";
        }

        // True when a slot of the rank is left today, whatever spell it holds: a prepared slot not spent yet, or a slot of the rank for a spontaneous caster.
        public bool HasSlotOfRank(int SpellRank)
        {
            if (PreparedSlots.PreparesSlotSpells())
            {
                return PreparedSlots.HasUnspentSlot(SpellRank);
            }

            return SpellRank < Slots.Length && Slots[SpellRank] > 0;
        }

        // The rank of its highest slot not spent today, whatever spell it holds. 0 when it has none left.
        public int GetHighestUnspentSlotRank()
        {
            int SlotRank = GetHighestDailySpellSlotRank();
            while (SlotRank > 0 && !HasSlotOfRank(SlotRank))
            {
                SlotRank--;
            }

            return SlotRank;
        }

        // Spends a slot of the rank whatever spell it holds, as for a spell pieced together from another caster's (HasSlotOfRank).
        public void SpendSlotOfRank(int SpellRank)
        {
            if (PreparedSlots.PreparesSlotSpells())
            {
                PreparedSlots.SpendSlotOfRank(SpellRank);
                return;
            }

            --Slots[SpellRank];
        }

        // A slot only the spell's lists can use is spent before one any spell can use.
        public void SpendSpellSlot(string SpellPath, int SpellRank)
        {
            string ReservedSpellListName = GetReservedSpellSlotListName(SpellPath, SpellRank);
            if (ReservedSpellListName.Length > 0)
            {
                --DicReservedSlotsBySpellListName[ReservedSpellListName][SpellRank];
            }
            else
            {
                --Slots[SpellRank];
            }
        }

        private int HighestCheck(bool IgnoreConcealment, bool Hiding)
        {
            int Highest = 0;
            foreach (ActiveCondition Condition in Conditions)
            {
                if (IgnoreConcealment && (Condition.Name == "Concealed" || BattleCondition.Listed(Condition.Flag, "Concealed")))
                {
                    continue;
                }

                if (Hiding && BattleCondition.Listed(Condition.Flag, ConditionRules.ObviousLocationFlag))
                {
                    continue;
                }

                Highest = Math.Max(Highest, Condition.FlatCheck);
            }

            return Highest;
        }

        public int Resistance(string Type)
        {
            TypedDefense Found = FindDefense(Type);
            int Amount = 0;
            if (Found != null)
            {
                Amount = Found.Resistance;
            }
            return Math.Max(Amount, Character.ActiveSpells.GetResistance(Type));
        }

        public int Weakness(string Type)
        {
            TypedDefense Found = FindDefense(Type);
            int Amount = 0;
            if (Found != null)
            {
                Amount = Found.Weakness;
            }

            return Math.Max(Amount, ConditionRules.GetWeakness(Character, Type));
        }

        // The name of the highest weakness of the creature, as the bestiary prints it. Empty for one without any.
        public string GetHighestWeaknessName()
        {
            string WeaknessName = string.Empty;
            int HighestAmount = 0;
            foreach (TypedDefense OwnDefense in Defenses)
            {
                if (OwnDefense.Weakness > HighestAmount)
                {
                    HighestAmount = OwnDefense.Weakness;
                    WeaknessName = OwnDefense.Type;
                }
            }

            return WeaknessName;
        }

        public int GetHighestWeakness()
        {
            string WeaknessName = GetHighestWeaknessName();
            if (WeaknessName.Length == 0)
            {
                return 0;
            }

            return Weakness(WeaknessName);
        }

        // The name is a type of damage, a condition, a trait, or what else the damage of a hit can be (HitDefenses).
        private bool HasPassiveImmunity(string ImmunityName)
        {
            foreach (string OwnImmunity in ListPassiveImmunity)
            {
                if (string.Equals(OwnImmunity, ImmunityName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsImmune(string Type)
        {
            TypedDefense Found = FindDefense(Type);
            return (Found != null && Found.Immune) || Character.ActiveSpells.IsImmune(Type) || HasPassiveImmunity(Type);
        }

        // Every resistance the character has: its own, those of its spells and the one of its stance.
        public List<DamageResistance> GetResistances()
        {
            List<DamageResistance> ListResistance = new List<DamageResistance>();
            foreach (TypedDefense OwnDefense in Defenses)
            {
                if (OwnDefense.Resistance > 0)
                {
                    ListResistance.Add(new DamageResistance(OwnDefense.Type, OwnDefense.Resistance, OwnDefense.ResistanceExceptions, OwnDefense.DoubledAgainstNonmagical));
                }
            }

            Character.ActiveSpells.AddResistances(ListResistance);
            ListResistance.Add(new DamageResistance(DamageTypeGroups.All, GetStanceResistance(), string.Empty, false));
            DamageResistance.LowerAll(ListResistance, Character.ActiveSpells.GetResistanceLoss());
            return ListResistance;
        }

        // The defenses the bestiary prints for the creature.
        public void AddBestiaryDefenses(BestiaryEntry Entry)
        {
            foreach (string ImmunityName in Entry.GetImmunities())
            {
                SetImmune(ImmunityName, true);
            }

            foreach (BestiaryWeakness PrintedWeakness in Entry.ListWeakness)
            {
                SetWeakness(PrintedWeakness.Type, PrintedWeakness.Amount);
            }

            foreach (BestiaryResistance PrintedResistance in Entry.ListResistance)
            {
                TypedDefense ResistedDefense = Defense(PrintedResistance.Type);
                ResistedDefense.Resistance = PrintedResistance.Amount;
                ResistedDefense.ResistanceExceptions = PrintedResistance.Exceptions;
                ResistedDefense.DoubledAgainstNonmagical = PrintedResistance.DoubledAgainstNonmagical;
            }
        }

        public void SetResistance(string Type, int Amount)
        {
            Defense(Type).Resistance = Amount;
        }

        public void SetWeakness(string Type, int Amount)
        {
            Defense(Type).Weakness = Amount;
        }

        public void SetImmune(string Type, bool Immune)
        {
            Defense(Type).Immune = Immune;
        }

        public void RaiseResistance(string Type, int Amount)
        {
            TypedDefense Found = Defense(Type);
            if (Amount > Found.Resistance)
            {
                Found.Resistance = Amount;
            }
        }

        public void RaiseWeakness(string Type, int Amount)
        {
            TypedDefense Found = Defense(Type);
            if (Amount > Found.Weakness)
            {
                Found.Weakness = Amount;
            }
        }

        public void TickEndConditions()
        {
            bool SpeedChanged = false;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                if (!BattleCondition.TicksAtTurnEnd(Condition.Clock) || !ConditionRules.IsTimePassing(this, Condition))
                {
                    continue;
                }
                if (Condition.Rounds > 0)
                {
                    Condition.Rounds--;
                    if (Condition.Rounds == 0)
                    {
                        if (Condition.Speed > 0)
                        {
                            SpeedChanged = true;
                        }

                        Conditions.RemoveAt(C);
                        continue;
                    }
                }

                if (Condition.Clock != "End")
                {
                    continue;
                }

                int Next = Condition.Value - GetConditionDecrease(Condition.Name, 1);
                int Floor = ConditionRules.GetFloor(Character, Condition);
                if (Next < Floor)
                {
                    Next = Floor;
                }

                if (Condition.Speed > 0)
                {
                    Condition.Speed = Next;
                    SpeedChanged = true;
                }

                if (Condition.Actions > 0)
                {
                    Condition.Actions = Next;
                }

                Condition.Value = Next;
                if (Next <= 0 && Condition.Floor <= 0)
                {
                    if (Condition.Speed > 0)
                    {
                        SpeedChanged = true;
                    }

                    Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                RefreshSpeed();
            }
        }

        public void ReleaseFrom(PlayerCharacter Source)
        {
            if (Source == null)
            {
                return;
            }

            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                if (Condition.Source == Source && Condition.Clock == "Source")
                {
                    Conditions.RemoveAt(C);
                }
            }
        }

        internal void TickSourceConditions(PlayerCharacter Source, string Clock)
        {
            bool SpeedChanged = false;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                if (Condition.Clock == Clock && Condition.Source == Source && Condition.Rounds > 0 && ConditionRules.IsTimePassing(this, Condition))
                {
                    Condition.Rounds--;
                    if (Condition.Rounds == 0)
                    {
                        SpeedChanged |= Condition.Speed > 0;
                        Conditions.RemoveAt(C);
                    }
                }
            }

            if (SpeedChanged)
            {
                RefreshSpeed();
            }
        }

        // Once the fight is over, a condition timed by the turns of a combatant counts the rounds left at the start of the bearer's own turns, which the world's rounds
        // go on with outside an encounter, as a spell's "for 1 minute".
        internal void CountTimedSourceConditionsOnOwnTurns(List<PlayerCharacter> ListSource)
        {
            bool SpeedChanged = false;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                if (!BattleCondition.IsTimedBySource(Condition.Clock) || !ListSource.Contains(Condition.Source))
                {
                    continue;
                }

                if (Condition.Rounds <= 0)
                {
                    SpeedChanged |= Condition.Speed > 0;
                    Conditions.RemoveAt(C);
                    continue;
                }

                Condition.Clock = "Start";
                Condition.Source = null;
            }

            if (SpeedChanged)
            {
                RefreshSpeed();
            }
        }

        int ConditionValue(string Name)
        {
            ActiveCondition Found = FindCondition(Name);
            if (Found == null)
            {
                return 0;
            }
            else
            {
                return Found.Value;
            }
        }

        int ConditionFloor(string Name)
        {
            ActiveCondition Found = FindCondition(Name);
            if (Found == null)
            {
                return 0;
            }
            else
            {
                return Found.Floor;
            }
        }

        void SetConditionValue(string Name, int Value)
        {
            ActiveCondition Have = FindCondition(Name, false, false);
            if (Value <= 0 && (Have == null || Have.Floor <= 0))
            {
                RemoveCondition(Name);
                return;
            }

            if (Have == null && IsImmune(Name))
            {
                return;
            }

            if (Have == null)
            {
                RollCondition Made = new RollCondition();
                Made.Name = Name;
                if (Value < 1)
                {
                    Made.Value = 1;
                }
                else
                {
                    Made.Value = Value;
                }
                BattleCondition.Ensure(Made);
                Have = ActiveCondition.From(Made, null);
                Conditions.Add(Have);
            }

            Have.Value = Value;
        }

        void SetConditionFloor(string Name, int Floor)
        {
            ActiveCondition Have = FindCondition(Name, false, false);
            if (Have == null && IsImmune(Name))
            {
                return;
            }

            if (Have == null)
            {
                RollCondition Made = new RollCondition();
                Made.Name = Name;
                Made.Floor = Floor;
                BattleCondition.Ensure(Made);
                Have = ActiveCondition.From(Made, null);
                Have.Value = 0;
                Conditions.Add(Have);
            }

            Have.Floor = Floor;
        }

        public bool HasFlag(string Name)
        {
            foreach (ActiveCondition Condition in Conditions)
            {
                if (BattleCondition.Listed(Condition.Flag, Name))
                {
                    return true;
                }
            }
            return false;
        }

        // True when a condition the creature imposed has the flag, as one that keeps the character from being off-guard to that creature.
        public bool HasFlagFrom(string Name, PlayerCharacter OriginCreature)
        {
            foreach (ActiveCondition Condition in Conditions)
            {
                if (Condition.OriginCreature == OriginCreature && BattleCondition.Listed(Condition.Flag, Name))
                {
                    return true;
                }
            }

            return false;
        }

        void SetFlag(string Name, bool On)
        {
            if (!On)
            {
                RemoveCondition(Name);
                return;
            }

            ActiveCondition Found = FindCondition(Name, false);
            if ((Found != null && BattleCondition.Listed(Found.Flag, Name)) || IsImmune(Name))
            {
                return;
            }

            RollCondition Made = new RollCondition();
            Made.Name = Name;
            BattleCondition.Ensure(Made);
            Conditions.Add(ActiveCondition.From(Made, null));
        }

        public void EndCondition(ActiveCondition Condition)
        {
            if (Conditions.Remove(Condition) && Condition.Speed > 0)
            {
                RefreshSpeed();
            }
        }

        public void RemoveCondition(string Name)
        {
            bool SpeedChanged = false;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                if (Conditions[C].Name == Name && Conditions[C].PersistentDamage == null)
                {
                    if (Conditions[C].Speed > 0)
                    {
                        SpeedChanged = true;
                    }

                    Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                RefreshSpeed();
            }
        }

        void RaiseSpeed(int Amount)
        {
            if (Amount > SpeedPenaltyFeet)
            {
                SpeedPenaltyFeet = Amount;
            }
        }

        public void RefreshSpeed()
        {
            int Worst = 0;
            for (int C = 0; C < Conditions.Count; C++)
            {
                if (Conditions[C].Speed > Worst)
                {
                    Worst = Conditions[C].Speed;
                }
            }

            SpeedPenaltyFeet = Worst;
        }

        TypedDefense FindDefense(string Type)
        {
            for (int D = 0; D < Defenses.Count; D++)
            {
                if (string.Equals(Defenses[D].Type, Type, StringComparison.OrdinalIgnoreCase))
                {
                    return Defenses[D];
                }
            }

            return null;
        }

        TypedDefense Defense(string Type)
        {
            TypedDefense Found = FindDefense(Type);
            if (Found != null)
            {
                return Found;
            }

            Found = new TypedDefense();
            if (Type != null)
            {
                Found.Type = Type;
            }
            else
            {
                Found.Type = "";
            }
            Defenses.Add(Found);
            return Found;
        }

        public int GetInitiative(string ProficiencyType)
        {
            int FinalInitiative = 0;

            ProficiencyLink FoundProficiency;
            if (Character.DicProficiencyLevelByName.TryGetValue(ProficiencyType, out FoundProficiency))
            {
                FinalInitiative = FoundProficiency.GetValue();
            }

            return FinalInitiative;
        }

        public bool TakesLeastDamageFrom(PlayerCharacter DamageSource)
        {
            if (!TakesLeastDamage || DamageSource == Character)
            {
                return false;
            }

            return DamageSource == null || CombatEncounter == null || CombatEncounter.Fight.Relations.IsEnemy(Character, DamageSource);
        }

        // The circumstance bonus the ally that helps with the jump gives its check, 0 without one.
        public int GetJumpHelpBonus()
        {
            if (JumpHelper == null)
            {
                return 0;
            }

            return JumpHelper.Combat.AllyJumpBoost.GetCheckBonus(JumpHelper);
        }

        // How much farther a High Jump or a Long Jump whose check succeeded goes.
        public int GetJumpSuccessBonusFeet(bool High)
        {
            if (JumpHelper == null)
            {
                return JumpDistanceBonusFeet;
            }

            if (High)
            {
                return JumpDistanceBonusFeet + JumpHelper.Combat.AllyJumpBoost.HighFeet;
            }

            return JumpDistanceBonusFeet + JumpHelper.Combat.AllyJumpBoost.LongFeet;
        }
    }
}
