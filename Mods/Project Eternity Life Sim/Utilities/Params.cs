using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.GameScreens.BattleMapScreen;
using Roslyn;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class LifeSimBattleContext
    {
        public PlayerCharacter Self;
        public PlayerCharacter Opponent;
        public StrikeRoll Roll;
        public Skirmish Fight;
        // The weapon whose trait is activated, when the trait belongs to a weapon the strike was not made with.
        public Weapon TraitWeapon;
        // The capability the character has just used.
        public CharacterCapability UsedCapability;
        // At the moments of a reaction to an attack or to damage: the creature the attack targets or the effect would damage, the character or another one.
        public PlayerCharacter ThreatenedCreature;
        // At the Uses An Action moment: the action the character starts. At the Targeted By Hostile Action moment: the one the opponent starts against it.
        public CreatureAction TriggeringAction;
        // At the Finished A Move moment: the move the character made.
        public CreatureMove FinishedMove;
    }

    // The two Strikes of a pair activity, once both are made. The first target is the opponent of the battle context.
    public class LifeSimStrikePairContext
    {
        public PlayerCharacter SecondTarget;
        public int HitDamage;
        // How many of the two Strikes hit, and whether one of them was a critical hit.
        public int HitCount;
        public bool HasCriticalHit;
        // The weapon both Strikes were made with.
        public Weapon Attack;
        public string StrikePairPath;
    }

    // A roll made against the character, which one of its reactions can replace.
    public class LifeSimDefensiveRollContext
    {
        public DefensiveRollKinds RollKind;
        public StrikeDegree Degree;
        public bool UsesFortune;
        // The natural roll the defender keeps. An effect of the reaction replaces it.
        public int SelectedNatural;
        // The circumstance bonus of the natural it keeps, when an effect of the reaction gives it one.
        public int CircumstanceBonus;
        // The number that stands for the roll, with the proficiency bonus alone, when an effect of the reaction gives one. 0 for a roll.
        public int SureNatural;
        // The status bonus of a save rolled again, when an effect of the reaction gives one.
        public int StatusBonus;
        // An effect of the reaction makes the critical failure only a failure, without another roll.
        public bool SoftensCriticalFailure;
    }

    // The attack the character reacts to, made against it or against another creature of the fight, and the reaction it uses.
    public class LifeSimTargetedAttackContext
    {
        // The attack is a Strike rather than a spell attack, and a ranged attack rather than a melee one.
        public bool IsStrike;
        public bool IsRanged;
        // The degree of the attack, at the moments once it is rolled.
        public StrikeDegree Degree;
        // At the Would Hit moment, the lowest circumstance bonus to the target's Armor Class that would make that degree worse. 0 when none would.
        public int ArmorThatHelps;
        public TargetedAttackReaction UsedReaction;
        // Every reaction used against the attack so far.
        public AttackReactions Reactions;
        // What the reaction does after the attack, for the game to play, as a Step away. Written by an effect of the reaction.
        public EncounterSequence ReactionSequence;
    }

    // The damage of one effect to a creature, at the moments of the reactions to it: rolled with its save known and before resistances when the creature would take it,
    // then what each type left after its resistances and the Hit Points it lost once it took it. The reactions used against that effect.
    public class LifeSimDamageContext
    {
        public enum DamageKinds { Strike, SpellAttack, Spell, Persistent }

        public PlayerCharacter Source;
        public DamageKinds Kind;
        // The name of the Strike, the spell or the other effect that deals it.
        public string EffectName;
        public Dictionary<string, int> DicDamageByType;
        // Empty while the creature would take the damage.
        public Dictionary<string, int> DicDamageTakenByType;
        public int DamageTaken;
        // The types of persistent damage the effect inflicts on the creature, as bleeding from a wound.
        public List<string> ListInflictedPersistentType;
        public DamageReactions Reactions;
    }

    // The saving throw the character reacts to, its own or another creature's, before it is rolled or once its result is known, and the reaction it uses.
    public class LifeSimSaveContext
    {
        public DefensiveSave Save;
        // The degree of the save's result, at the Save Result moment.
        public StrikeDegree Degree;
        // The reaction used, which its effects fill. Null while the reaction's requirements are checked.
        public SaveReaction UsedReaction;
    }

    // The move of another creature the character reacts to, an enemy or an ally.
    public class LifeSimWatcherReactionContext
    {
        // The move action is starting, before the mover has moved, and it is a Stride or a Leap.
        public EncounterWatcherReactions.Openings Opening;
        public bool StartsMoveAction;
        public bool IsStride;
        public bool IsLeap;
        public string ReactionName;
        // The reaction Strike an effect started, for the game to wait for. Null when the character does not react.
        public EncounterReactionStrike StartedStrike;
        // Set by an effect once the reaction Strike is made, when it stops the move or the action.
        public bool InterruptsCreature;
    }

    // The moment the character rolls initiative, and the actions its skills let it use for free then.
    public class LifeSimInitiativeContext
    {
        // Filled by the effects of the moment.
        public readonly List<Spell> ListFreeAction;

        public LifeSimInitiativeContext()
        {
            ListFreeAction = new List<Spell>();
        }
    }

    // The Seek of an ally of the character for the opponent, which that ally failed.
    public class LifeSimSeekContext
    {
        // Set by an effect of the moment: the ally finds the creature all the same.
        public bool IsGuided;
    }

    // The end of the turn of the character, and the conditions its skills let it end then.
    public class LifeSimTurnEndContext
    {
        // Filled by the effects of the moment. The character ends at most one of them.
        public readonly List<ActiveCondition> ListEndableCondition;

        public LifeSimTurnEndContext()
        {
            ListEndableCondition = new List<ActiveCondition>();
        }
    }

    // The Outpost match whose aura pulse the character's skills are answering.
    public class LifeSimArenaContext
    {
        public ArenaMatch Match;
    }

    // The damage of an area the character is about to take, and the Step its reaction offers against it.
    public class LifeSimAreaDamageContext
    {
        public AreaDamageStepChoice OfferedStep;
    }

    // The push of the Shove the character makes.
    public class LifeSimShovePushContext
    {
        public bool CriticalSuccess;
        // Steps the effects add to the push before it is made.
        public int ExtraSteps;
        // The creature is knocked back by the critical specialization of a weapon instead of a Shove.
        public bool IsStrikePush;
        // How the push went, once it is made.
        public CombatPushResult PushResult;
    }

    // The contest the character opposes to an opponent that moves away from it.
    public class LifeSimMovementContestContext
    {
        // Written by an effect. The character contests nothing while the reach or the difficulty is 0.
        public float Reach;
        public int Difficulty;
        // The checks the opponent chooses from.
        public readonly List<MovementContestCheck> ListCheck;

        public LifeSimMovementContestContext()
        {
            ListCheck = new List<MovementContestCheck>();
        }
    }

    // The weapon whose traits give it its properties, as its traits are read.
    public class LifeSimWeaponPropertiesContext
    {
        public Weapon Weapon;
    }

    // The gesture a character is about to make, as the chains of effects choose it. The battle context has the character and the first creature it acts on.
    public class LifeSimGestureContext
    {
        // The creatures a cast is aimed at, or the one a maneuver is made on.
        public readonly List<PlayerCharacter> ListTarget;
        // The maneuver, as Trip. Empty for a cast.
        public string ManeuverName;
        // The file of the gesture chosen so far. Empty for none.
        public string GestureName;

        public LifeSimGestureContext()
        {
            ListTarget = new List<PlayerCharacter>();
            ManeuverName = string.Empty;
            GestureName = string.Empty;
        }
    }

    // The spell a character casts, as its skill chain builds the cast at the Spell Cast moment and checks it at the Spell Cast Check moment.
    public class LifeSimSpellCastContext
    {
        // KeptSpellCasts still holds it: another cast isn't prepared in it.
        public bool IsKept;
        public Spell CastSpell;
        public int CastRank;
        // The heightened entries the cast rank reaches: one for each heighten interval above the rank of the spell.
        public int HeightenSteps;
        public int ActionsSpent;
        public string SourceName;
        public int DifficultyClass;
        public int AttackBonus;
        // Starts at the defense of the spell. An effect sets it for a moment whose roll differs, such as a zone whose creatures save with Fortitude.
        public Spell.Defenses Defense;
        // Null for a spell without a target, such as an emanation, and while the cast is checked before its target is chosen.
        public PlayerCharacter Target;
        // What triggered a reaction spell: the creature whose action did, and the creatures its attack or effect threatens. Null for a spell cast with actions.
        public ReactionTrigger Trigger;
        // The spell of the spell user that grants this one while it lasts, as a bottled storm grants its discharge. Null for a spell cast otherwise.
        public ActiveSpell GrantingSpell;
        // At the Spell User Casts Spell moment of a lasting spell, the context of the spell its user is casting, which the moment can add damage to. Null otherwise.
        public LifeSimSpellCastContext CastingSpellContext;
        // Starts at the range of the spell. An effect sets it for a spell whose range depends on the actions spent.
        public int RangeFeet;
        // Start at the area of the spell and 1 target. An effect sets them for a spell whose area or targets depend on the actions spent or the rank.
        public Spell.Areas Area;
        public int AreaFeet;
        public int MaxTargets;
        // Set with a number of targets by the spell's effects: the cast is at creatures even when the spell itself has no target, as one of its options.
        public bool TargetsCreatures;
        // How many cubes side by side a cube area is made of, the others behind the first as the spell user sees it, as two contiguous cubes of rubble.
        public int AreaCubes;
        // How many areas the cast places, as two bursts, and how many more when they are all under water.
        public int AreaCount;
        public int UnderwaterAreaCount;
        // How far around the middle of an area of the cast no other middle can come: the areas can overlap farther. 0 for areas that don't overlap.
        public int AreaCenterFeet;
        // The width of a line. 0 for 5 feet.
        public int LineWidthFeet;
        // How many lines the cast draws from creature to creature, and how long each can be. 0 for a spell that draws none.
        public int AnchorLineCount;
        public int AnchorLineFeet;
        // The emanation of the cast surrounds the target of the spell instead of its user, as a swarm of insects.
        public bool AreaAroundTarget;
        // The cone or the line of the cast starts at the target of the spell and goes on away from its user, as a blow that carries on behind the creature it strikes.
        public bool AreaFromTarget;
        // The line of the cast ends at the point or the creature it is aimed at when that is closer than its length.
        public bool AreaEndsAtPoint;
        // The cone or the line of the cast starts at the barrier of this spell of its user, by its path, as the breath of a dragon on its tower. Empty for the usual start.
        public string AreaBarrierSpellPath;
        // How high the spell user stood as it started the cast, before the moves that are part of the spell.
        public float StartHeight;
        // Set by an effect at the Spell Cast Check moment. A spell with skills for that moment is cast only once one of them allows it.
        public bool CastAllowed;
        // Set by an effect of the traits and feats of its user at the same moment: the spell can't be cast now.
        public bool CastForbidden;
        // Set by an effect at the Spell Target Check moment, run for each creature the spell could affect. A spell with skills for that moment affects a creature only once one of them allows it.
        public bool TargetAllowed;
        // Set with TargetAllowed by an effect that also lets a spell for willing creatures or allies affect a hostile one, such as a heal on an undead foe.
        public bool HostileTargetAllowed;
        // The cast doesn't give away where its user hides.
        public bool KeepsUserHidden;
        // The target check is for a creature the spell user chooses as the target, not for one a zone of the spell acts on.
        public bool ChoosesTarget;
        // Set by an effect for a spell whose damage is nonlethal, such as one with the nonlethal trait: every damage packet of the moment is nonlethal.
        public bool DealsNonlethalDamage;
        // A reaction a lasting spell gives acts on the creature that reacts instead of the one that triggered it, as a rush of confidence after a critical success.
        public bool ActsOnReactor;
        // The moment acts on the creature that deals the hurt that triggered it, as a guardian that strikes back at whoever would fell its ward.
        public bool ActsOnHurtSource;
        // What the spell deals, gives and restores, added by the effects of the Spell Cast moment.
        public readonly List<DamagePacket> ListDamage;
        public readonly List<RollCondition> ListCondition;
        public readonly List<DamageExpression> ListHealing;
        // The moves that are part of the spell or of its Sustain, in the order they are made.
        public readonly List<GrantedMoveRules> ListGrantedMove;
        // The Strikes the spell user makes as part of the spell or of its Sustain, in the order they are made, before what the spell does besides (EncounterSpellStrikes).
        public readonly List<SpellStrikeRules> ListStrike;
        // How those Strikes go together, as one swing at two creatures.
        public readonly SpellStrikeGroupRules StrikeGroup;
        // Their damage is combined against the defenses of a creature several of them hit.
        public bool CombinesStrikeDamage;
        // The precision damage counts for one of those combined hits alone.
        public bool AddsPrecisionOnce;
        // The creatures those Strikes hit save against what the spell does, instead of taking it by the degree of the Strike.
        public bool SavesAfterStrike;
        // How the Strikes of the action that shapes the spell deliver it.
        public readonly SpellStrikeDelivery StrikeDelivery;
        // How many of the last attacks of its user the multiple attack penalty of the spell attack leaves out.
        public int IgnoredAttacks;
        // The action its user shapes the spell with does something to it.
        public bool IsShaped;
        // The enemies it also catches around its target.
        public readonly SpellSpreadRules Spread;
        // What it leaves its user with once it is over.
        public readonly SpellUserAftermath Aftermath;
        // The maneuvers the spell user makes against the targets of the spell, or against the creatures its Strikes hit, as a Shove. None raises the multiple attack
        // penalty of the others.
        public readonly List<EncounterManeuver> ListManeuver;
        // A success of one of its maneuvers is a critical one.
        public bool ImprovesManeuverSuccess;
        // The maneuvers of the spell don't raise the multiple attack penalty, as a Shove that is a part of the blow before it.
        public bool SparesManeuverPenalty;
        // The maneuvers of the spell come once its Strikes are all made, only when one of them dealt precision damage.
        public bool ManeuversFollowSneakAttack;
        // Those it makes against each creature its Strikes fail to hit, without a critical failure.
        public readonly List<EncounterManeuver> ListMissManeuver;
        // What the spell has creatures do once it took effect or was Sustained, as to Escape.
        public readonly List<SpellFollowUp> ListFollowUp;
        // The shield the spell user raises as part of the spell, before its Strikes.
        public readonly SpellShieldRaise ShieldRaise;
        // What the spell user does with its weapons as part of the spell, as to draw one.
        public readonly SpellWeaponHandling WeaponHandling;
        // How close the point or the creature the spell is aimed at can be, as for a volley that needs room to fall. 0 for any distance.
        public int MinimumRangeFeet;
        // The temporary Hit Points the moment gives each creature it acts on. The lasting spell gives those of the cast (ActiveSpell.TemporaryHitPoints).
        public int TemporaryHitPoints;
        // What a spell delivered by a Strike adds to each Strike: a status bonus to the attack and extra dice of one of the damage types, chosen for each Strike.
        public int StrikeStatusBonus;
        public int StrikeDiceCount;
        public int StrikeDiceFaces;
        public readonly List<string> ListStrikeDamageType;
        // The creatures the spell's healing harms instead, such as undead creatures for a heal. Nothing when no effect asks for it.
        public readonly SpellHealingHarm HealingHarm;
        // The traits the version cast with the actions spent adds to the spell's, such as concentrate for the two-action Heal.
        public readonly List<string> ListActionTraitPath;
        // The traits of the spell that casting it doesn't have, as one cast without a gesture.
        public readonly List<string> ListLostTraitPath;
        // The traits the option or the moment gives what the spell does, besides those of the spell.
        public readonly List<string> ListEffectTraitPath;
        // The spell is cast at most once each round.
        public bool CastsOncePerRound;
        // The cast is lost without one of the options it offers.
        public bool NeedsCastChoice;
        // Outside a fight, it reaches the allies in its area.
        public bool GathersAllies;
        // The option chosen for the cast, and the options an effect of the Spell Cast moment offers. An effect without its own damage type uses the chosen one.
        public string Choice;
        public readonly List<string> ListCastChoice;
        // The options one of which is drawn at random as the cast takes effect, as the fish a spell catches. Empty for a spell that draws none.
        public readonly List<string> ListDrawnChoice;
        // The option its user took for the action that shapes the spell, such as an energy. Empty for a spell cast as it is.
        public string SpellshapeChoice;
        // The option the spell user Sustains the spell with, at its Spell Sustain moment, and the last one it used at the others.
        public string SustainChoice;
        // The cast spends a Focus Point for the spell's amp. PsiCantrip is true when the spell user knows the spell as a psi cantrip.
        public bool Amped;
        public bool PsiCantrip;
        // Set by an effect of the Spell Cast moment for a spell that has an amp: a psi cantrip offers it.
        public bool HasAmp;
        // The spell needs one target on the spell user's side and one on the other, as a ward of an ally against an enemy.
        public bool TargetsBothSides;
        // What lasts on the spell user after the cast, added by the effects of the Spell Cast moment. The spell keeps it only when one of them adds something.
        public ActiveSpell LastingSpell;
        // The spell is cast at a corpse up to this size, as a ghost raised from a fallen foe.
        public bool TargetsCorpse;
        public CharacterAncestry.CharacterSizes LargestCorpseSize;
        // How the dead creatures the spell reaches come back to life, before the rest of what it does. Null for a spell that raises nobody.
        public SpellDeadRaise DeadRaise;
        // What the spell attempts to counteract on its target. Nothing when no effect asks for it.
        public readonly SpellCounteract Counteract;
        // What the spell teleports in an encounter, and how far it travels outside one.
        public readonly SpellTeleport Teleport;
        // The barrier the spell raises where its user places it. Nothing when no effect asks for it.
        public readonly SpellBarrierForm Barrier;
        // The spell can be cast at a section of a spell's barrier instead of a creature, as one that disintegrates a wall of force (BarrierSpellCast).
        public bool CanTargetBarrierSection;
        // A section it hits is destroyed, whatever its Hardness and its Hit Points.
        public bool DestroysBarrierSection;
        // What a later moment of the spell does to a creature, with a save, it does to all those within this distance of it too, as a mine it steps on. 0 for it alone.
        public int AroundCreatureFeet;
        // The zone the skills of the spell made last, placed or waiting for a result. Null when they made none.
        public SpellZone LatestZone;
        // The only look of the barriers it can be cast at, as Stone, empty for any, and the Hardness it takes from the section.
        public string SectionLook;
        public int SectionHardnessReduction;
        // The shield the spell gives the creatures it affects, as a shield of force. Nothing when no effect asks for it.
        public readonly SpellShield Shield;
        public readonly SpellTravel Travel;
        public readonly SpellSummon Summon;
        // The being the spell calls for a moment. Null for a spell that calls none.
        public IncarnateRules Incarnate;
        // The images the spell makes. Null for a spell that makes none.
        public SpellImageRules Images;
        // What the spell detects around its user. Nothing when no effect asks for it.
        public readonly SpellDetection Detection;
        // The light the spell gives one item its user carries. Nothing when no effect asks for it.
        public readonly SpellItemLight ItemLight;
        // The weapon the spell is cast on. Nothing when no effect asks for one.
        public readonly SpellWeaponRules WeaponRules;
        // What its user names once its target is chosen. Nothing when no effect asks for it.
        public readonly SpellNamingRules NamingRules;
        // How the creatures the spell affects come out of it: its incapacitation and the temporary immunity it gives.
        public readonly SpellOutcomeRules Outcome;

        public LifeSimSpellCastContext()
        {
            Counteract = new SpellCounteract();
            Teleport = new SpellTeleport();
            Barrier = new SpellBarrierForm();
            Shield = new SpellShield();
            Travel = new SpellTravel();
            Summon = new SpellSummon();
            Detection = new SpellDetection();
            HealingHarm = new SpellHealingHarm();
            ItemLight = new SpellItemLight();
            WeaponRules = new SpellWeaponRules();
            NamingRules = new SpellNamingRules();
            Outcome = new SpellOutcomeRules();
            SourceName = string.Empty;
            SectionLook = string.Empty;
            AreaBarrierSpellPath = string.Empty;
            ListDamage = new List<DamagePacket>();
            ListCondition = new List<RollCondition>();
            ListHealing = new List<DamageExpression>();
            ListGrantedMove = new List<GrantedMoveRules>();
            ListStrike = new List<SpellStrikeRules>();
            StrikeGroup = new SpellStrikeGroupRules();
            Spread = new SpellSpreadRules();
            StrikeDelivery = new SpellStrikeDelivery();
            Aftermath = new SpellUserAftermath();
            ListManeuver = new List<EncounterManeuver>();
            ListMissManeuver = new List<EncounterManeuver>();
            ListFollowUp = new List<SpellFollowUp>();
            ShieldRaise = new SpellShieldRaise();
            WeaponHandling = new SpellWeaponHandling();
            ListStrikeDamageType = new List<string>();
            ListActionTraitPath = new List<string>();
            ListLostTraitPath = new List<string>();
            ListEffectTraitPath = new List<string>();
            Choice = string.Empty;
            SustainChoice = string.Empty;
            ListCastChoice = new List<string>();
            ListDrawnChoice = new List<string>();
            SpellshapeChoice = string.Empty;
        }

        // True for a spell that is itself an attack against its target, not one whose user makes Strikes.
        public bool IsSpellAttack()
        {
            return Defense == Spell.Defenses.AC && ListStrike.Count == 0;
        }

        // True when a move that is part of the spell carries along the creatures that failed their save against it.
        public bool CarriesCaughtCreatures()
        {
            foreach (GrantedMoveRules SpellMoveRules in ListGrantedMove)
            {
                if (SpellMoveRules.CarriesCaughtCreatures)
                {
                    return true;
                }
            }

            return false;
        }

        // The zone the next effects of the skills change: the last one they made, or else the last one of the spell. Null for none.
        public SpellZone GetChangedZone()
        {
            if (LatestZone != null || LastingSpell.ListZone.Count == 0)
            {
                return LatestZone;
            }

            return LastingSpell.ListZone[LastingSpell.ListZone.Count - 1];
        }

        // The spell the action being cast goes on with, or else the one that grants it. Null for neither.
        public ActiveSpell GetGivingSpell()
        {
            ActiveSpell FollowedSpell = LastingSpell.SourceCastableSpell.FollowedSpell;
            if (FollowedSpell != null)
            {
                return FollowedSpell;
            }

            return GrantingSpell;
        }

        // True when the spell user strikes or raises its shield as part of the spell, before what the spell does besides (EncounterSpellStrikes).
        public bool HasUserActions()
        {
            return ListStrike.Count > 0 || ShieldRaise.IsRequested();
        }
    }

    // The spell casts under way. A reaction spell cast while another spell resolves, as against that spell's save, is cast with a context of its own:
    // the spell it interrupts finds its context again once the reaction is cast.
    public class LifeSimSpellCasts
    {
        private readonly List<LifeSimSpellCastContext> ListCastContext;
        public readonly KeptSpellCasts KeptCasts;

        public LifeSimSpellCasts()
        {
            KeptCasts = new KeptSpellCasts();
            ListCastContext = new List<LifeSimSpellCastContext>();
            ListCastContext.Add(new LifeSimSpellCastContext());
        }

        public LifeSimSpellCastContext GetCurrentContext()
        {
            return ListCastContext[ListCastContext.Count - 1];
        }

        // The context to prepare the current cast in, whatever it held before.
        public LifeSimSpellCastContext GetReusedContext()
        {
            if (GetCurrentContext().IsKept)
            {
                ShowContext(new LifeSimSpellCastContext());
            }

            return GetCurrentContext();
        }

        // The current cast is this one, already prepared.
        public void ShowContext(LifeSimSpellCastContext CastContext)
        {
            ListCastContext[ListCastContext.Count - 1] = CastContext;
        }

        // A cast that starts while another one resolves, as a reaction spell or the moment of a lasting spell that acts on its user's cast, uses a context of its own.
        public void BeginNestedCast()
        {
            ListCastContext.Add(new LifeSimSpellCastContext());
        }

        public void EndNestedCast()
        {
            ListCastContext.RemoveAt(ListCastContext.Count - 1);
        }

        // A cast that waited, as for an answer to the reactions to it, goes on with its own context (EncounterSpellCast). EndNestedCast ends it again.
        public void ResumeCast(LifeSimSpellCastContext CastContext)
        {
            ListCastContext.Add(CastContext);
        }
    }

    public class EffectActivationContext
    {
        public CharacterCapability ActivatedAction;
        public PlayerCharacter User;
        public PlayerCharacter Target;
        public Weapon Weapon;

        // The world object the capability is used on, as its user knows it, and where the user stands to use it.
        public BelievedObject TargetObject;
        public Vector3 TargetUsePosition;

        // The resource node the capability is used on.
        public GatherNode TargetGatherNode;

        // The section of a spell's barrier the capability is used on instead of a creature, as a wall the AI casts a spell at to break it. Null for none.
        public BarrierSectionTarget TargetSection;

        // Where the user goes, in the frame of its chunk, for a spell that teleports it and that is used without a menu. Nothing without HasDestination.
        public bool HasDestination;
        public Vector3 Destination;

        // The play session of the player who activates the capability from a menu. Null when the AI activates it.
        public PlaySession Session;

        // The plan the activated effects add their steps to.
        public List<AutomatedAction> ListPlannedStep;

        // How hard the favor the user wants from the target is, and how long the target goes along with it.
        public readonly FavorTerms FavorTerms;
        // False when what the user hears is wrong.
        public bool IsInformationTrue;

        public EffectActivationContext()
        {
            FavorTerms = new FavorTerms();
            IsInformationTrue = true;
        }

        public EffectActivationContext(EffectActivationContext Clone)
        {
            ActivatedAction = Clone.ActivatedAction;
            FavorTerms = new FavorTerms();
            FavorTerms.Raise(Clone.FavorTerms.Difficulty, Clone.FavorTerms.Hours);
            IsInformationTrue = Clone.IsInformationTrue;
            HasDestination = Clone.HasDestination;
            Destination = Clone.Destination;
            User = Clone.User;
            Target = Clone.Target;
            Weapon = Clone.Weapon;
            TargetObject = Clone.TargetObject;
            TargetUsePosition = Clone.TargetUsePosition;
            TargetGatherNode = Clone.TargetGatherNode;
            TargetSection = Clone.TargetSection;
            Session = Clone.Session;
            ListPlannedStep = Clone.ListPlannedStep;
        }
    }

    /// <summary>
    /// What the AI expects from activating a capability with the current activation context. Effects fill it in PreviewForAI.
    /// </summary>
    public class AIActionPreview
    {
        public int ExpectedHostileTargetCount;
        public int ExpectedStrikeCount;
        public Weapon ExpectedThrownWeapon;
        // The weapon the capability puts in the hands of its user, which it could Strike the target with next, as one it draws.
        public Weapon ExpectedStrikeWeapon;
        // The weapon the capability loads for its user, as a crossbow, and how many such actions make it ready to fire.
        public Weapon ExpectedLoadedWeapon;
        public int ExpectedLoadingActions;
        // Average damage a spell or other capability deals to the target, or to the section of a barrier it is used on, and average Hit Points it restores to it.
        public int ExpectedDamage;
        public int ExpectedHealing;
        // Average damage the hostiles are expected not to deal to the target this round, as when a spell makes it invisible.
        public int ExpectedDamageAvoided;
        // Average damage a spell adds to the Strikes of the creature it helps over the two turns that follow, or the one it lasts for, as one that sets a weapon aflame.
        public int ExpectedAddedStrikeDamage;
        // What the capability gives the target ends once the target uses a hostile action, as invisibility.
        public bool EndsOnTargetHostileAction;
        // The capability gives the target a shield to raise, as a shield of force, raised already when it is cast.
        public bool GivesShield;
        public bool RaisesShield;
        // The circumstance bonus to AC the capability gives its user until its next turn, as a parry.
        public int ExpectedArmorBonus;
        // What the capability takes from the hostiles it weakens without damage, as by frightening them, in average damage: what they would no longer deal and what their
        // foes would deal them more, over the two turns that follow or the one it lasts for.
        public int ExpectedWeakening;
        // The capability makes the next one of its user that has all these traits cost that many fewer actions.
        public readonly List<string> ListDiscountedTraitPath;
        public int DiscountedActions;
        // The chance, in percent, that the capability frees its user from the creature that holds it, or from the condition when aimed at its user.
        public int ExpectedEscapePercent;
        // The capability has its user stand up from prone.
        public bool StandsUp;
        // The capability goes on with the last Strike of its user on the target and rolls no attack, as a push behind the blow.
        public bool FollowsStrikeOnTarget;
        // The stance the capability enters helps the Strikes its user would make next against the target.
        public bool HelpsStrikes;
        // How far the moves that are part of a spell bring its user, in world units, when the spell does nothing more.
        public float ExpectedMoveUnits;

        public AIActionPreview()
        {
            ListDiscountedTraitPath = new List<string>();
        }

        public bool Discounts(CharacterCapability NextCapability)
        {
            if (DiscountedActions <= 0 || NextCapability.ActionCost <= 1)
            {
                return false;
            }

            foreach (string DiscountedTraitPath in ListDiscountedTraitPath)
            {
                if (!NextCapability.HasTraitAsset(DiscountedTraitPath))
                {
                    return false;
                }
            }

            return true;
        }
    }

    public class LifeSimCharacterParams
    {
        public readonly PlayerCharacter Owner;

        public readonly LifeSimBattleContext BattleContext;
        public readonly LifeSimStrikePairContext StrikePairContext;
        public readonly LifeSimDefensiveRollContext DefensiveRollContext;
        public readonly LifeSimTargetedAttackContext TargetedAttackContext;
        public readonly LifeSimWatcherReactionContext WatcherReactionContext;
        public readonly LifeSimInitiativeContext InitiativeContext;
        public readonly LifeSimSeekContext SeekContext;
        public readonly LifeSimTurnEndContext TurnEndContext;
        public readonly LifeSimArenaContext ArenaContext;
        public readonly LifeSimAreaDamageContext AreaDamageContext;
        public readonly LifeSimDamageContext DamageContext;
        public readonly LifeSimSaveContext SaveContext;
        public readonly LifeSimShovePushContext ShovePushContext;
        public readonly LifeSimMovementContestContext MovementContestContext;
        public readonly LifeSimWeaponPropertiesContext WeaponPropertiesContext;
        public readonly LifeSimGestureContext GestureContext;
        public readonly LifeSimSpellCasts SpellCasts;
        public readonly EffectActivationContext ActivationContext;
        public AIActionPreview AIActionPreview;
        // The context of the spell cast under way, which a reaction spell cast meanwhile replaces until it is cast.
        public LifeSimSpellCastContext SpellCastContext
        {
            get
            {
                return SpellCasts.GetCurrentContext();
            }
        }

        // The player given to the character itself (CharacterAI.TakeControl). Null for one the game plays.
        private PlayerOverseer AssignedUser;
        // Who plays the character. A minion is played by whoever plays its master.
        public PlayerOverseer User
        {
            get
            {
                if (Owner != null && Owner.Combat.Owner != null)
                {
                    return Owner.Combat.Owner.SharedMapContex.User;
                }

                if (Owner != null)
                {
                    // A creature a player's character controls is played by that player.
                    PlayerCharacter Controller = ControlledCreature.GetController(Owner);
                    if (Controller != null && Controller.SharedMapContex.AssignedUser != null)
                    {
                        return Controller.SharedMapContex.AssignedUser;
                    }
                }

                return AssignedUser;
            }

            set
            {
                AssignedUser = value;
            }
        }

        public LifeSimMap ActiveMap => CurrentMapInfo.MapMapContainer.ActiveMap;
        public NavMapGameManager RootMapContainer;
        public MapInfo CurrentMapInfo;
        public PhysicsManager Physics
        {
            get
            {
                if (RootMapContainer != null)
                {
                    return RootMapContainer.Physics;
                }

                if (CurrentMapInfo == null)
                {
                    return null;
                }

                if (CurrentMapInfo.Physics != null)
                {
                    return CurrentMapInfo.Physics;
                }

                LifeSimMap Grid;
                if (CurrentMapInfo.MapMapContainer == null)
                {
                    Grid = null;
                }
                else
                {
                    Grid = CurrentMapInfo.MapMapContainer.ActiveMap;
                }
                if (Grid == null)
                {
                    return null;
                }
                else
                {
                    return Grid.Physics;
                }
            }
        }

        public static readonly ConcurrentDictionary<string, LifeSimCharacterParams> DicParams;
        // Shared by every automatic skill. The game writes its battle context right before it activates a skill.
        public static readonly LifeSimCharacterParams GlobalParams;

        public static readonly Dictionary<string, AIBehavior> DicBehaviorPrototypeByName;
        public static readonly Dictionary<string, BaseEffect> DicEffect;
        public static readonly Dictionary<string, BaseSkillRequirement> DicRequirement;
        public static readonly Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget;
        public static readonly Dictionary<string, ManualSkillTarget> DicManualSkillTarget;
        public static readonly Dictionary<string, Mutator> DicMutator;
        public static readonly Dictionary<string, ActionEffect> DicActionEffect;

        // The life capabilities every character has, such as washing at a fixture, in the order a menu lists them.
        public static readonly List<CharacterCapability> ListLifeCapability;
        // What everybody can do in an encounter.
        public static readonly List<CharacterCapability> ListEncounterCapability;
        // The exploration activities every character has, such as Refocus or Learn a Spell. A menu shows the ones the character can activate.
        public static readonly List<CharacterCapability> ListExplorationCapability;
        // What someone can do for whoever asks, threatens or fools them, such as to come along.
        public static readonly List<CharacterCapability> ListFavorCapability;
        // What the people of a town can tell about, such as who lives there.
        public static readonly List<CharacterCapability> ListTopicCapability;
        public static readonly Dictionary<string, UnlcokableItemType> DicUnlockableItemTypeByName;

        private const string LifeCapabilityPathPrefix = "Life Actions/";
        private const string ExplorationCapabilityPathPrefix = "Exploration Actions/";
        private const string FavorCapabilityPathPrefix = "Favors/";
        private const string TopicCapabilityPathPrefix = "Topics/";
        // Reads every bestiary entry under Life Sim/Bestiary behind the game. Null until the first need for them.
        private static Task<List<BestiaryEntry>> BestiaryReading;
        // Every condition under Life Sim/Conditions, by its name: the rules a condition given by name follows.
        public static readonly Dictionary<string, Condition> DicConditionByName = new Dictionary<string, Condition>(StringComparer.OrdinalIgnoreCase);
        // Every affliction under Life Sim/Afflictions, by its path without the extension, such as Pathfinder 2e/Goblin Pox.
        public static readonly Dictionary<string, Affliction> DicAfflictionByPath = new Dictionary<string, Affliction>(StringComparer.OrdinalIgnoreCase);
        // Every proficiency under Life Sim/Proficiencies: its category, such as Lore for the subjects of Additional Lore, and its attributes.
        public static readonly Dictionary<string, Proficiency> DicProficiencyByPath = new Dictionary<string, Proficiency>(StringComparer.Ordinal);
        // The subject of the feat whose unlockables are being read, empty outside a feat. Unlockables that use the feat's subject read it.
        public string UnlockingFeatSubject = string.Empty;
        public static readonly Dictionary<string, UnlockRequirementEvaluator> DicRequirementByName;
        // The rules of the world in play. Outside a world, as in an editor, the printed ones.
        public static WorldRules Rules = new WorldRules();
        // The feats of these rules. A feat slot offers the ones that fit it.
        public static FeatCatalog FeatCatalog = new FeatCatalog(Rules);
        // The spells of these rules. A spell repertoire offers the ones of its tradition and rank.
        public static SpellCatalog SpellCatalog = new SpellCatalog(Rules);

        static LifeSimCharacterParams()
        {
            DicParams = new ConcurrentDictionary<string, LifeSimCharacterParams>();
            DicBehaviorPrototypeByName = new Dictionary<string, AIBehavior>();
            DicEffect = new Dictionary<string, BaseEffect>();
            DicRequirement = new Dictionary<string, BaseSkillRequirement>();
            DicAutomaticSkillTarget = new Dictionary<string, AutomaticSkillTargetType>();
            DicManualSkillTarget = new Dictionary<string, ManualSkillTarget>();
            DicMutator = new Dictionary<string, Mutator>();
            DicActionEffect = new Dictionary<string, ActionEffect>();
            ListLifeCapability = new List<CharacterCapability>();
            ListEncounterCapability = new List<CharacterCapability>();
            ListExplorationCapability = new List<CharacterCapability>();
            ListFavorCapability = new List<CharacterCapability>();
            ListTopicCapability = new List<CharacterCapability>();
            DicUnlockableItemTypeByName = new Dictionary<string, UnlcokableItemType>();
            DicRequirementByName = new Dictionary<string, UnlockRequirementEvaluator>();
            GlobalParams = new LifeSimCharacterParams(null, null, null);
            DicParams.TryAdd(string.Empty, GlobalParams);
        }


        public LifeSimCharacterParams(PlayerCharacter Owner, NavMapGameManager RootMapContainer, MapInfo CurrentMapInfo)
        {
            this.Owner = Owner;
            this.RootMapContainer = RootMapContainer;
            this.CurrentMapInfo = CurrentMapInfo;

            BattleContext = new LifeSimBattleContext();
            StrikePairContext = new LifeSimStrikePairContext();
            DefensiveRollContext = new LifeSimDefensiveRollContext();
            TargetedAttackContext = new LifeSimTargetedAttackContext();
            WatcherReactionContext = new LifeSimWatcherReactionContext();
            InitiativeContext = new LifeSimInitiativeContext();
            SeekContext = new LifeSimSeekContext();
            TurnEndContext = new LifeSimTurnEndContext();
            ArenaContext = new LifeSimArenaContext();
            AreaDamageContext = new LifeSimAreaDamageContext();
            DamageContext = new LifeSimDamageContext();
            SaveContext = new LifeSimSaveContext();
            ShovePushContext = new LifeSimShovePushContext();
            MovementContestContext = new LifeSimMovementContestContext();
            WeaponPropertiesContext = new LifeSimWeaponPropertiesContext();
            GestureContext = new LifeSimGestureContext();
            SpellCasts = new LifeSimSpellCasts();
            ActivationContext = new EffectActivationContext();
        }

        public LifeSimCharacterParams(LifeSimCharacterParams Clone)
        {
            this.Owner = Clone.Owner;
            this.RootMapContainer = Clone.RootMapContainer;
            this.CurrentMapInfo = Clone.CurrentMapInfo;

            BattleContext = Clone.BattleContext;
            StrikePairContext = Clone.StrikePairContext;
            DefensiveRollContext = Clone.DefensiveRollContext;
            TargetedAttackContext = Clone.TargetedAttackContext;
            WatcherReactionContext = Clone.WatcherReactionContext;
            InitiativeContext = Clone.InitiativeContext;
            SeekContext = Clone.SeekContext;
            TurnEndContext = Clone.TurnEndContext;
            ArenaContext = Clone.ArenaContext;
            AreaDamageContext = Clone.AreaDamageContext;
            DamageContext = Clone.DamageContext;
            SaveContext = Clone.SaveContext;
            ShovePushContext = Clone.ShovePushContext;
            MovementContestContext = Clone.MovementContestContext;
            WeaponPropertiesContext = Clone.WeaponPropertiesContext;
            GestureContext = Clone.GestureContext;
            SpellCasts = Clone.SpellCasts;
            ActivationContext = new EffectActivationContext(Clone.ActivationContext);
        }

        // Characters read the rules when their stats are updated: the world sets them before it loads any. An empty path is for the printed rules.
        public static void UseRules(string RulesPath)
        {
            WorldRules PreviousRules = Rules;
            if (RulesPath.Length == 0)
            {
                Rules = new WorldRules();
            }
            else
            {
                Rules = new WorldRules(RulesPath);
            }

            if (RuleContent.ChangesContent(PreviousRules) || RuleContent.ChangesContent(Rules))
            {
                FeatCatalog.Replace();
                SpellCatalog.Replace();
                FeatCatalog = new FeatCatalog(Rules);
                SpellCatalog = new SpellCatalog(Rules);
            }
        }

        public static void Init()
        {
            if (DicEffect.Count == 0)
            {
                LifeSimLoadScreen.Report("Loading behaviors");
                LoadBehavior();
                LifeSimLoadScreen.Report("Loading effects");
                LoadEffects();
                LifeSimLoadScreen.Report("Loading requirements");
                LoadSkillRequirements();
                LifeSimLoadScreen.Report("Loading skill targets");
                LoadAutomaticSkillActivation();
                LifeSimLoadScreen.Report("Loading manual targets");
                LoadManualSkillActivation();
                LifeSimLoadScreen.Report("Loading mutators");
                LoadMutators();
                LifeSimLoadScreen.Report("Loading actions");
                LoadActionEffect();
                LifeSimLoadScreen.Report("Loading items");
                LoadUnlcokableItemTypes();
                LifeSimLoadScreen.Report("Loading unlocks");
                LoadUnlockRequirementEvaluators();
                LifeSimLoadScreen.Report("Loading life actions");
                LoadLifeCapabilities();
                LoadEncounterCapabilities();
                LoadExplorationCapabilities();
                LoadCapabilityFolder(FavorCapabilityPathPrefix, ListFavorCapability);
                LoadCapabilityFolder(TopicCapabilityPathPrefix, ListTopicCapability);
                LifeSimLoadScreen.Report("Loading proficiencies");
                LoadProficiencies();
                LifeSimLoadScreen.Report("Loading conditions");
                LoadConditions();
                LoadAfflictions();
                LifeSimLoadScreen.Report("Loading gestures");
                Gesture.LoadAll();
                WeaponTechnique.LoadAll();
                GestureChoice.Load();
            }
        }

        protected static void LoadBehavior()
        {
            foreach (KeyValuePair<string, AIBehavior> LoadedBehaviorEntry in AIBehavior.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(LifeSimBehavior)))
            {
                DicBehaviorPrototypeByName.Add(LoadedBehaviorEntry.Key, LoadedBehaviorEntry.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, AIBehavior> LoadedBehaviorEntry in AIBehavior.LoadFromAssembly(ActiveAssembly, typeof(LifeSimBehavior)))
                {
                    DicBehaviorPrototypeByName.Add(LoadedBehaviorEntry.Key, LoadedBehaviorEntry.Value);
                }
            }
        }

        protected static void LoadEffects()
        {
            foreach (KeyValuePair<string, BaseEffect> ActiveEffect in BaseEffect.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(LifeSimEffect), GlobalParams))
            {
                DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, BaseEffect> ActiveEffect in BaseEffect.LoadFromAssembly(ActiveAssembly, typeof(LifeSimEffect), GlobalParams))
                {
                    DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
        }

        protected static void LoadSkillRequirements()
        {
            Dictionary<string, BaseSkillRequirement> DicRequirementCore = BaseSkillRequirement.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(LifeSimRequirement), GlobalParams);
            foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in DicRequirementCore)
            {
                DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                Dictionary<string, BaseSkillRequirement> DicRequirementCoreAssembly = BaseSkillRequirement.LoadFromAssembly(ActiveAssembly, typeof(LifeSimRequirement), GlobalParams);
                foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in DicRequirementCoreAssembly)
                {
                    DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            }
        }

        protected static void LoadAutomaticSkillActivation()
        {
            foreach (KeyValuePair<string, AutomaticSkillTargetType> LoadedAutomaticTarget in AutomaticSkillTargetType.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"),
                typeof(LifeSimAutomaticTargetType), GlobalParams))
            {
                DicAutomaticSkillTarget.Add(LoadedAutomaticTarget.Key, LoadedAutomaticTarget.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", " *.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, AutomaticSkillTargetType> LoadedAutomaticTarget in AutomaticSkillTargetType.LoadFromAssembly(ActiveAssembly, typeof(LifeSimAutomaticTargetType), GlobalParams))
                {
                    DicAutomaticSkillTarget.Add(LoadedAutomaticTarget.Key, LoadedAutomaticTarget.Value);
                }
            }
        }

        protected static void LoadManualSkillActivation()
        {
            foreach (KeyValuePair<string, ManualSkillTarget> LoadedManualTarget in ManualSkillTarget.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll")))
            {
                DicManualSkillTarget.Add(LoadedManualTarget.Key, LoadedManualTarget.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", " *.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, ManualSkillTarget> LoadedManualTarget in ManualSkillTarget.LoadFromAssembly(ActiveAssembly))
                {
                    DicManualSkillTarget.Add(LoadedManualTarget.Key, LoadedManualTarget.Value);
                }
            }
        }

        protected static void LoadMutators()
        {
            /*foreach (KeyValuePair<string, Mutator> ActiveAutomaticSkill in Mutator.LoadFromAssemblyFiles(Directory.GetFiles("Mutators/Life Sim", "*.dll"), this))
            {
                DicMutator.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Mutators/Life Sim", " *.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, Mutator> ActiveAutomaticSkill in Mutator.LoadFromAssembly(ActiveAssembly, this))
                {
                    DicMutator.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
                }
            }*/
        }

        protected static void LoadActionEffect()
        {
            foreach (KeyValuePair<string, ActionEffect> ActiveEffect in ActionEffect.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(ActionEffect)))
            {
                DicActionEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, ActionEffect> ActiveEffect in ActionEffect.LoadFromAssembly(ActiveAssembly, typeof(ActionEffect)))
                {
                    DicActionEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
        }

        protected static void LoadLifeCapabilities()
        {
            const string LifeCapabilityFolder = "Content/Life Sim/Capabilities/Life Actions";
            if (!Directory.Exists(LifeCapabilityFolder))
            {
                return;
            }

            List<string> ListCapabilityPath = new List<string>(Directory.EnumerateFiles(LifeCapabilityFolder, "*.pecap"));
            ListCapabilityPath.Sort(StringComparer.Ordinal);
            foreach (string ActivePath in ListCapabilityPath)
            {
                ListLifeCapability.Add(new CharacterCapability(LifeCapabilityPathPrefix + Path.GetFileNameWithoutExtension(ActivePath), null));
            }
        }

        protected static void LoadEncounterCapabilities()
        {
            const string EncounterCapabilityFolder = "Content/Life Sim/Capabilities/Encounter Actions";
            if (!Directory.Exists(EncounterCapabilityFolder))
            {
                return;
            }

            foreach (string ActivePath in Directory.EnumerateFiles(EncounterCapabilityFolder, "*.pecap"))
            {
                ListEncounterCapability.Add(new CharacterCapability("Encounter Actions/" + Path.GetFileNameWithoutExtension(ActivePath), null));
            }
        }

        protected static void LoadExplorationCapabilities()
        {
            const string ExplorationCapabilityFolder = "Content/Life Sim/Capabilities/Exploration Actions";
            if (!Directory.Exists(ExplorationCapabilityFolder))
            {
                return;
            }

            List<string> ListCapabilityPath = new List<string>(Directory.EnumerateFiles(ExplorationCapabilityFolder, "*.pecap"));
            ListCapabilityPath.Sort(StringComparer.Ordinal);
            foreach (string ActivePath in ListCapabilityPath)
            {
                ListExplorationCapability.Add(new CharacterCapability(ExplorationCapabilityPathPrefix + Path.GetFileNameWithoutExtension(ActivePath), null));
            }
        }

        // Folder: under Capabilities, with its slash.
        protected static void LoadCapabilityFolder(string Folder, List<CharacterCapability> ListCapability)
        {
            string CapabilityFolder = "Content/Life Sim/Capabilities/" + Folder;
            if (!Directory.Exists(CapabilityFolder))
            {
                return;
            }

            List<string> ListCapabilityPath = new List<string>(Directory.EnumerateFiles(CapabilityFolder, "*.pecap"));
            ListCapabilityPath.Sort(StringComparer.Ordinal);
            foreach (string ActivePath in ListCapabilityPath)
            {
                ListCapability.Add(new CharacterCapability(Folder + Path.GetFileNameWithoutExtension(ActivePath), null));
            }
        }

        protected static void LoadConditions()
        {
            const string ConditionFolder = "Content/Life Sim/Conditions";
            if (!Directory.Exists(ConditionFolder))
            {
                return;
            }

            List<string> ListConditionPath = new List<string>(Directory.EnumerateFiles(ConditionFolder, "*.pec", SearchOption.AllDirectories));
            ListConditionPath.Sort(StringComparer.Ordinal);
            foreach (string ActivePath in ListConditionPath)
            {
                Condition LoadedCondition = new Condition(Path.ChangeExtension(Path.GetRelativePath(ConditionFolder, ActivePath), null).Replace('\\', '/'));
                DicConditionByName[LoadedCondition.Name] = LoadedCondition;
            }
        }

        protected static void LoadAfflictions()
        {
            const string AfflictionFolder = "Content/Life Sim/Afflictions";
            if (!Directory.Exists(AfflictionFolder))
            {
                return;
            }

            List<string> ListAfflictionPath = new List<string>(Directory.EnumerateFiles(AfflictionFolder, "*.peaf", SearchOption.AllDirectories));
            ListAfflictionPath.Sort(StringComparer.Ordinal);
            foreach (string ActivePath in ListAfflictionPath)
            {
                string RelativePath = Path.ChangeExtension(Path.GetRelativePath(AfflictionFolder, ActivePath), null).Replace('\\', '/');
                DicAfflictionByPath[RelativePath] = new Affliction(RelativePath);
            }
        }

        protected static void LoadProficiencies()
        {
            const string ProficiencyFolder = "Content/Life Sim/Proficiencies";
            if (!Directory.Exists(ProficiencyFolder))
            {
                return;
            }

            List<string> ListProficiencyPath = new List<string>(Directory.EnumerateFiles(ProficiencyFolder, "*.pep", SearchOption.AllDirectories));
            ListProficiencyPath.Sort(StringComparer.Ordinal);
            foreach (string ActivePath in ListProficiencyPath)
            {
                string RelativePath = Path.ChangeExtension(Path.GetRelativePath(ProficiencyFolder, ActivePath), null).Replace('\\', '/');
                DicProficiencyByPath.Add(RelativePath, new Proficiency(RelativePath));
            }
        }

        // The proficiencies whose category is in the list, such as every Lore for a Lore subject.
        public static List<string> GetProficiencyPathsInCategories(List<Proficiency.ProficiencyCategories> ListCategory)
        {
            List<string> ListCategoryPath = new List<string>();
            foreach (KeyValuePair<string, Proficiency> LoadedProficiency in DicProficiencyByPath)
            {
                if (ListCategory.Contains(LoadedProficiency.Value.Category))
                {
                    ListCategoryPath.Add(LoadedProficiency.Key);
                }
            }

            return ListCategoryPath;
        }

        // Everything read behind the game, once the world is open.
        public static void PrepareCatalogs()
        {
            PrepareBestiary();
            PrepareChoices();
        }

        // The feats and spells a level-up choice goes through.
        public static void PrepareChoices()
        {
            SpellCatalog.Prepare();
            FeatCatalog.Prepare();
        }

        public static bool AreChoicesRead()
        {
            return FeatCatalog.IsRead() && SpellCatalog.IsRead();
        }

        // There are thousands of files: started early, their reading is over when a summoning or a dungeon needs them.
        public static void PrepareBestiary()
        {
            if (BestiaryReading == null)
            {
                BestiaryReading = Task.Run(ReadBestiary);
            }
        }

        // Waits for the end of the reading.
        public static List<BestiaryEntry> GetBestiaryEntries()
        {
            PrepareBestiary();
            return BestiaryReading.GetAwaiter().GetResult();
        }

        private static List<BestiaryEntry> ReadBestiary()
        {
            List<BestiaryEntry> ListBestiaryEntry = new List<BestiaryEntry>();
            if (Directory.Exists(BestiaryEntry.FolderPath))
            {
                List<string> ListEntryPath = new List<string>(Directory.EnumerateFiles(BestiaryEntry.FolderPath, "*" + BestiaryEntry.Extension, SearchOption.AllDirectories));
                ListEntryPath.Sort(StringComparer.Ordinal);
                foreach (string ActivePath in ListEntryPath)
                {
                    ListBestiaryEntry.Add(new BestiaryEntry(Path.ChangeExtension(Path.GetRelativePath(BestiaryEntry.FolderPath, ActivePath), null).Replace('\\', '/')));
                }
            }

            return ListBestiaryEntry;
        }

        // The life capability saved under this file name, such as "Wash".
        public static CharacterCapability GetLifeCapability(string FileName)
        {
            foreach (CharacterCapability LifeCapability in ListLifeCapability)
            {
                if (LifeCapability.RelativePath == LifeCapabilityPathPrefix + FileName)
                {
                    return LifeCapability;
                }
            }

            return null;
        }

        protected static void LoadUnlcokableItemTypes()
        {
            foreach (KeyValuePair<string, UnlcokableItemType> LoadedUnlockableType in UnlcokableItemType.LoadFromAssemblyFiles(
                Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(UnlcokableItemType)))
            {
                DicUnlockableItemTypeByName.Add(LoadedUnlockableType.Key, LoadedUnlockableType.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, UnlcokableItemType> LoadedUnlockableType in UnlcokableItemType.LoadFromAssembly(ActiveAssembly, typeof(UnlcokableItemType)))
                {
                    DicUnlockableItemTypeByName.Add(LoadedUnlockableType.Key, LoadedUnlockableType.Value);
                }
            }
        }

        protected static void LoadUnlockRequirementEvaluators()
        {
            foreach (KeyValuePair<string, UnlockRequirementEvaluator> LoadedUnlockEvaluator in UnlockRequirementEvaluator.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"),
                typeof(UnlockRequirementEvaluator)))
            {
                DicRequirementByName.Add(LoadedUnlockEvaluator.Key, LoadedUnlockEvaluator.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, UnlockRequirementEvaluator> LoadedUnlockEvaluator in UnlockRequirementEvaluator.LoadFromAssembly(ActiveAssembly, typeof(LifeSimEffect)))
                {
                    DicRequirementByName.Add(LoadedUnlockEvaluator.Key, LoadedUnlockEvaluator.Value);
                }
            }
        }
    }
}
