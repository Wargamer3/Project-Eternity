using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell that lasts on the creatures it affects, such as a flight on its user or a bonus on an ally. The effects of the Spell Cast moment say what it gives each of them while it lasts.
    // Its user keeps it: its rounds pass on the turns of its user, or with the time of the world outside a fight, and it ends for every creature at once.
    // A sustained spell also ends at the end of a turn of its user in which it was neither cast nor Sustained.
    public class ActiveSpell
    {
        private const int RoundsPerMinute = 10;

        // The spell as its user cast it, from its spellcasting source. Sustaining the spell runs its Spell Sustain moment through it.
        public readonly CastableSpell SourceCastableSpell;
        public readonly PlayerCharacter SpellUser;
        public readonly Spell CastSpell;
        public readonly int CastRank;
        // The weapon the spell was cast on, whose Strikes alone it acts on. Null for a spell that isn't cast on a weapon.
        public readonly EnchantedWeapon EnchantedWeapon;
        // The spell ends once the creature it affects no longer holds the weapon. A weapon thrown to come back is still its own.
        public bool EndsWhenWeaponReleased;
        // The weapon can't leave the hand of the creature, as metal welded to it.
        public bool KeepsWeaponInHand;
        // The greatest resistance of each creature it affects doesn't count.
        public bool TakesGreatestResistance;
        // How it is seen while it lasts. Null for one that shows nothing.
        public SpellLook Look;
        // The creature the spell was cast at, the first of its targets. Null for a spell cast at none.
        public PlayerCharacter CastTarget;
        // Every creature it was cast at, in the order they were chosen.
        public readonly List<PlayerCharacter> ListCastTarget;
        // The DC of the spell user's spells when it cast the spell, which a counteract check is against. 0 for a spell user without a spellcasting source.
        public int DifficultyClass;
        // The DC an effect of the spell gave it, which holds at every moment of the spell. Null for a spell with the DC of its user.
        public FixedDifficulty FixedDifficulty;
        // The spellcasting of its user an action takes its DC from. Empty for its class DC.
        public string DifficultySourceName;
        // The option chosen when the spell was cast, such as a damage type. Empty for a spell without options.
        // Sustaining the spell with another one can replace it (SpellSustainRules.ListKeptChoice).
        public string Choice;
        // The option its user last cast or Sustained the spell with.
        public string LastChoice;
        // What its user named as it cast the spell, as the action it forbids.
        public readonly SpellNaming Naming;
        // The range of the spell as it was cast.
        public int RangeFeet;
        // The spell was cast with its amp: its later moments, such as a Sustain, act as amped.
        public readonly bool Amped;
        // The actions the spell was cast with.
        public int ActionsSpent;
        public int RoundsLeft;
        private readonly WorldRoundCounter RoundCounter;
        // The spell ends at the end of its user's turn in its last round instead of at the start of the next, as one that lasts until the end of the next turn.
        public bool EndsAtTurnEnd;
        // The creatures that get what the spell gives: its target, the creatures in its area, or its user.
        public readonly List<PlayerCharacter> ListAffected;
        // The spaces its user picked to go to later, as at the end of its next turns.
        public readonly KeptSpaces KeptSpaces;
        // The spell gives what lasts only to the creatures whose result says so (SpellOutcomeRules.LastingEffectWhen), and those creatures: with a zone, they are
        // affected while they stand in it.
        public bool GivesEffectOnResult;
        public readonly List<PlayerCharacter> ListEffectBearer;
        // How many times the spell user Sustained the spell. An emanation with a sustained size alternates between its two sizes.
        public int SustainCount;
        // True from the cast or the Sustain until the end of the turn of the spell user. The spell can be Sustained once per turn.
        public bool SustainedThisTurn;
        // True when the skills of the spell act at the Spell Sustain moment, such as damage dealt again to its target.
        public bool RepeatsOnSustain;
        // Its skills act at the start or the end of the turns of the creatures it affects, such as a save each turn against a spell's tentacle.
        public bool ActsOnTurns;
        // Its skills act when a creature it affects deals damage, as a curse that blinds it to the creature it damages, and when its user deals damage or casts
        // a spell, as a wheel that gains thermal energy and adds it to the user's spells.
        public bool ActsOnDamageDealtByTarget;
        public bool ActsOnDamageDealtByUser;
        public bool ActsOnUserCast;
        // Its skills act on the Strikes of the creatures it affects, as the skills of their own feats do: before the roll, before the damage and after a hit.
        public bool ActsOnTargetStrikes;
        // The skills of the spell act on the creatures damaged by the Strikes of the creatures it affects, as a wisp that flies at one its user struck.
        public bool ActsOnTargetStrikeDamage;
        // The skills of the spell add to the spells the creatures it affects cast while it lasts (Shapes Spell).
        public bool ShapesUserSpells;
        // The conditions the creatures it affects suffer nothing from while it lasts, and that come back once it ends.
        public readonly List<string> ListConditionAside;
        // The spell user can Dismiss the spell as a free action when it hits a creature, which the spell then acts on.
        public bool CanBeDismissedOnHit;
        // Its skills change the bonuses the creatures it affects have on their own while it lasts, as a proficiency with a weapon (PlayerCharacter.RefreshPassiveBonuses).
        public bool ChangesPassiveBonuses;
        // Its skills give its user passive bonuses while it lasts, as an extra reaction, whoever it affects.
        public bool ChangesUserPassiveBonuses;
        // The spell acts on a creature whose Strike hits one it affects.
        public bool ActsOnStrikeReceived;
        // The creatures it was cast on that it can't change: they have no room to grow, or it failed to counteract the polymorph effect they are under.
        public readonly List<PlayerCharacter> ListUnchangedCreature;
        // Its Sustain acts on a creature chosen then, as an attack made again each turn, and the spell ends after that many Sustains. 0 for no such limit.
        public bool SustainChoosesTarget;
        public int MaxSustains;
        public readonly SpellSustainRules SustainRules;
        // Its skills act on the creatures in its zone at the end of its user's turn, as a sanctified rain.
        public bool ActsOnUserTurnEnd;
        // The same at the start of its user's turn, as blossoms that ease the pains of those among them.
        public bool ActsOnUserTurnStart;
        // The creatures that got a condition that ends with the spell, those it doesn't affect otherwise included, as one caught at the end of its turn in a zone.
        public readonly List<PlayerCharacter> ListConditionBearer;
        // True when the spell gave a condition that ends with it, or that keeps a floor while it lasts.
        public bool HoldsConditions;
        // The skills the creatures it affects use as if trained while they aren't, adding their level, as a Feint with phantom arms.
        public readonly List<string> ListUntrainedSkill;
        // The skill the creatures it affects have one more rank in, up to the maximum rank. Empty for none.
        public string RaisedSkillPath;
        public Proficiency.ProficiencyRanks RaisedSkillMaximumRank;
        // The skills and the Lores the creatures it affects have at least a rank in, even untrained.
        public readonly Dictionary<string, Proficiency.ProficiencyRanks> DicGivenRankBySkillPath;
        // Its user and the creatures it affects see as well as the one of them that sees best in the dark.
        public bool SharesVision;
        // The companion it affects is out of the world while it lasts, and comes back beside its master.
        public bool KeepsCompanionAway;
        // The creatures it affects are inside its user: nobody sees them, and they come out beside it.
        public bool HoldsCreatureInside;
        // The creatures it affects are minions of its user while it lasts on them.
        public bool TakesMinion;
        // How creatures see through the illusion it is, and who did. Null for a spell nobody disbelieves.
        public SpellDisbelief Disbelief;
        // The flat check for the other images of the spell to stay once one is hit. 0 when they all end with it.
        public int ImageShatterDifficulty;
        // Whom those it lasts on take for someone else. Null for a spell that deceives nobody.
        public SpellDeceit Deceit;
        // The actions it makes those it lasts on use again. Null for a spell that forces none.
        public SpellActionLock ActionLock;
        // The options taken since it was cast, for a spell that offers each of them once.
        public readonly List<string> ListTakenOption;
        // The checks (RollNames, separated by commas) of the creatures it affects whose result a natural 1 doesn't lower. Empty for none.
        public string SteadiedRolls;
        // Conceals the creatures it affects, as a blur.
        public bool Conceals;
        // Attacks against the creatures it affects ignore their concealment, and count their cover this many degrees lower, as while a trail of light follows them.
        public bool NegatesConcealment;
        public int CoverDegreesRemoved;
        // The spell user sees the creatures it affects clearly, whatever the light and what conceals them, and so do those it shares this other cast of its own with, as
        // its Hunt Prey. Empty path for the spell user alone.
        public bool ShowsCreature;
        public string ShownSharingPath;
        // Those this other spell brings together with the spell user, by its path, see the creatures too, as people who share their sight. Empty for none.
        public string ShownGroupSpellPath;
        // Null for a spell that does not make its user fly.
        public EncounterFlightRule FlightRule;
        // The battle form the spell gives the creatures it affects. Null for a spell that gives none.
        public BattleForm Form;
        // The unarmed attacks the spell gives them outside a battle form, as claws.
        public readonly List<GivenUnarmedAttack> ListUnarmedAttack;
        // The trait it gives to the unarmed attacks another spell gives them, and the path of that spell, as to the attack of a rage. Empty for none.
        public string AttackTraitPath = "";
        public string AttackTraitSpellPath = "";
        // How much farther they reach.
        public readonly List<SpellReach> ListReach;
        // How far their melee weapons and unarmed attacks reach at least, as for one that stretches its body. 0 for no change.
        public int MinimumReachFeet;
        // They grow to this size when they are smaller.
        public bool GivesSize;
        public CharacterAncestry.CharacterSizes Size;
        // What they are immune to: types of damage, conditions, and effects with a trait of that name, as Poison or Fascinated.
        public readonly List<string> ListImmunity;
        // The condition the spell is anchored to, such as rooted for a curse that turns a creature into a tree: it affects a creature, and gives it its battle form,
        // only while the creature holds that condition from it. Empty for a spell that affects its creatures for its whole duration.
        public string AnchorCondition = "";
        // The immunity the creatures it affects get once it ends for them, as a curse a creature can't suffer again for 1 minute after it. Empty key for none.
        public string EndImmunityKey = "";
        public int EndImmunityRounds;
        public double EndImmunityHours;
        // A zone of the spell waits for the result against its target, such as acid that splashes only on a hit: the spell lasts to leave it.
        public bool PlacesZonesOnResult;
        // The spell raises a barrier on the result of the save against a target, as a cage around it (SpellBarrierRaise).
        public bool PlacesBarriersOnResult;
        // The skills of the spell act at the start of its user's turn on the hostile nearest to its barrier, as the limbs of a wall of bones.
        public bool ActsOnBarrierUserTurnStart;
        // Its skills act on each creature it affects as it ends for it, as ground that crushes the creature it still holds.
        public bool ActsOnEnd;
        // The skills of the spell act on the creatures it affects when its user Dismisses it, as a mark that bursts.
        public bool ActsOnDismiss;
        // The creatures that got the anchor condition, whose spell ends once they lose it.
        public readonly List<PlayerCharacter> ListAnchored;
        // Casting the spell again ends it, as loose rubble that settles once more is strewn elsewhere.
        public bool EndsEarlierCast;
        // A creature saves against the spell only once: the result holds at each later moment of the spell, without another roll.
        public bool KeepsSaveResults;
        // A creature that succeeded at its save against the spell succeeds again at each later one unless it rolls better, and one that critically succeeded isn't affected
        // anymore, as hazards it sees through.
        public bool KeepsSaveSuccess;
        private readonly Dictionary<PlayerCharacter, StrikeDegree> DicSaveDegreeByCreature;
        // The marks the spell keeps on creatures for its own skills to read, as one that its flash can't blind again this turn.
        private readonly List<CreatureMark> ListMark;
        // The marks a success of the cast would keep on its target, written by the AI that weighs it.
        public readonly List<string> ListAIExpectedMark;
        // The spell user can Dismiss the spell, ending it.
        public bool CanBeDismissed;
        // The spell summons a creature, and the creatures it summoned. They are banished when it ends.
        public bool SummonsCreature;
        public readonly List<PlayerCharacter> ListSummoned;
        // The being the spell called for a moment, which departs as the spell ends. Null for a spell that called none.
        public IncarnateBeing Being;
        // Damage added to each Strike of the spell user.
        public readonly List<DamagePacket> ListStrikeDamage;
        public bool ForcesLethalStrikes;
        // The areas the spell leaves on the field while it lasts.
        public readonly List<SpellZone> ListZone;
        // The barriers the spell raised, as a wall of stone.
        public readonly List<SpellBarrier> ListBarrier;
        // The shield the spell gives the creatures it affects, as a shield of force. Null for none.
        public SpellShield Shield;
        // The creatures it brought back to life.
        public readonly List<PlayerCharacter> ListRaisedCreature;
        // How many of the rolls it lasts for are left (EndsAfterRolls). 0 for one alone.
        public int RollsLeft;
        // The armor the spell puts on the creatures it affects. Null for none.
        public SpellArmor Armor;
        public readonly List<ActiveSpellResistance> ListResistance;
        // The conditions the creatures it affects have only where the light is this strong, as a body of shadow in the sun.
        public readonly List<LightCondition> ListLightCondition;
        // The paths of the spells of its user that end as it starts, whose place it takes.
        public readonly List<string> ListReplacedSpellPath;
        // Its user is merged with the creature it affects while it lasts. Null for a spell that doesn't do that.
        public UserMeld Meld;
        // The result of the check of its user to pass for a thing (ThingDisguise). 0 for a spell that gives no such look.
        public int DisguiseResult;
        // It goes on after a fight and can be cast outside one, even without a set time, as the shape of a person.
        public bool LastsAnywhere;
        public readonly List<ActiveSpellSaveModifier> ListSaveModifier;
        // The circumstance bonuses to AC and saves the creatures it affects get against the effects with a trait, as auditory ones.
        public readonly List<ActiveSpellSaveModifier> ListCircumstanceDefense;
        public readonly List<ActiveSpellModifier> ListModifier;
        // The bonuses the creatures it affects get only against the creatures with some traits.
        public readonly List<ActiveSpellTraitModifier> ListTraitModifier;
        // The feats whose skills it gives each creature it affects while it lasts, as Reactive Strike. What a feat unlocks isn't given.
        public readonly List<Feat> ListGrantedFeat;
        // Its skills act at the moments reactions are offered at (CharacterReaction): it gives a reaction, or an answer without one, while it lasts.
        public bool GivesReactions;
        // The trait its user has instead of others while it lasts, as another way to hunt. Null for none.
        public SpellTraitSwap TraitSwap;
        // The bonuses other creatures get against those the spell affects, and the damage it adds to the Strikes that hit them.
        public readonly List<ActiveSpellMarkModifier> ListMarkModifier;
        public readonly List<ActiveSpellStruckDamage> ListStruckDamage;
        // The bonuses the spell user and its allies get against the other creatures the spell affects, as a ward against one enemy.
        public readonly List<ActiveSpellModifier> ListWardModifier;
        // The status penalties the creatures it affects have against some creatures only.
        public readonly List<ActiveSpellPenaltyAgainst> ListPenaltyAgainst;
        // The creatures it affects know what it answers (KnownSpellTriggers), as an omen announced to its target.
        public bool IsTriggerKnown;
        // The attacks it makes by itself, whose multiple attack penalty is its own. Null for a spell whose attacks count with those of its user.
        public SpellOwnAttacks OwnAttacks;
        public readonly List<ActiveSpellSense> ListSense;
        public readonly List<ActiveSpellConditionRelief> ListConditionRelief;
        // The traits the spells listed with them treat the creatures as having, as undead for one that heals the undead.
        public readonly List<ActiveSpellAddedTrait> ListAddedTrait;
        // The traits it gives the spells of the creatures it affects.
        public readonly List<ActiveSpellCastTrait> ListCastTrait;
        // The dice of a duration in rounds rolled as the spell starts to last, as 1d4 rounds. 0 for one that is known.
        public int DurationDiceCount;
        public int DurationDiceFaces;
        // The die rolled once for the whole cast, as the one that picks the color of a splash. 0 before a condition of the spell needs it.
        public int CastDieResult;
        // What it changes of the healing the creatures it affects receive.
        public readonly List<ActiveSpellHealingBonus> ListHealingBonus;
        public readonly List<ActiveSpellHealingReduction> ListHealingReduction;
        public readonly List<ActiveSpellHealingCheck> ListHealingCheck;
        // The flat checks that end persistent damage it makes easier for the creatures it affects.
        public readonly List<ActiveSpellPersistentCheck> ListPersistentCheck;
        // For an illusion: whether each creature with true sight that checked it sees through it.
        public readonly Dictionary<PlayerCharacter, bool> DicSeenThroughByObserver;
        // The fortune it gives the creatures it affects on their next roll of a kind.
        public readonly List<ActiveSpellRollFortune> ListRollFortune;
        // What it makes of the d20 of the creatures it affects.
        public readonly List<SpellRollLimit> ListRollLimit;
        // The damage dice of the creatures it affects are rolled twice.
        public SpellDamageLuck DamageLuck;
        // It keeps the rounds of the spells near it from passing. Null for a spell that doesn't.
        public SpellDurationKeeping DurationKeeping;
        // The effects a success against becomes a critical success for the creatures it affects: those with one of these traits.
        public readonly List<string> ListImprovedSaveTraitPath;
        // The care it gives the creatures it affects against their afflictions, as a treated poison.
        public readonly List<AfflictionCare> ListAfflictionCare;
        // The spell ends for a creature it affects once the creature made one of these rolls (RollNames), as a bonus to its next attack. Empty for a spell that stays.
        public string EndsAfterRolls;
        // The attack rolls of the creatures it affects ignore circumstance penalties and the flat checks against concealed or hidden creatures.
        public bool IgnoresAttackHindrances;
        // An affliction the spell gave ends with it, or one it draws to its user comes back to its owner.
        public bool HoldsAffliction;
        // Temporary Hit Points each affected creature gains, and loses when the spell ends.
        public int TemporaryHitPoints;
        // They add up with those the creature already has, which it keeps once the spell ends.
        public bool AddsTemporaryHitPoints;
        public int KeptTemporaryHitPoints;
        public Vector3 GlowColor;
        // Invisible until the spell user takes a move action on its turn, and concealed while it moves.
        public bool InvisibleUntilMoveAction;
        // The spell ends once a creature it affects completes a hostile action, as invisibility. HostileActionUsed is set when one uses it.
        public bool EndsOnHostileAction;
        public bool HostileActionUsed;
        public bool ConcealedWhileMoving;
        // Concealed while not in bright light.
        public bool ConcealedOutsideBrightLight;
        // The concealment the spell gives still shows where the creatures are: they can't use it to Hide or Sneak.
        public bool LeavesLocationObvious;
        // The flat check DC the attacks of each range against the creatures ask, as 11 for ranged attacks against a creature a cloak of mist has treated as hidden.
        // 0 for none.
        public int MeleeAttackFlatCheck;
        public int RangedAttackFlatCheck;
        // How much each resistance of the creatures it affects is lowered, as by a blow that breaks what protects them. 0 for none.
        public int ResistanceLoss;
        // What the one attack the spell's bonuses to attacks are for is made with (ReactionTrigger.GetAttackSource), as an ally's next Strike with the weapon a spell
        // reloaded: the spell ends once such an attack is rolled. Empty for a spell whose bonuses count for every attack.
        public string AttackSource;
        // The spell user's companion that rides on the creature the spell affects while it lasts, sheltering it, and where that creature stood when last seen,
        // which the companion follows. Null for a spell without one.
        public PlayerCharacter CarriedCompanion;
        // The creatures it affects are no bigger than its size (Size).
        public bool ShrinksSize;
        // The companion it affects can go as far as it wants from its master.
        public bool FreesFromTether;
        public PlayerCharacter Carrier;
        public Vector3 CarrierPosition;
        // Where its user stood as it cast it. Null for a spell that wasn't cast in a fight, as one the AI weighs.
        public FramedPoint UserPlaceAtCast;
        // The chunk whose frame that position is in.
        public MapInfo CarrierFrame;
        // The damage a reaction's resistance prevented, kept as a charge for an attack later, as a bottled storm's. 0 for none.
        public int StoredDamage;
        // When two creatures it affects save against the same effect, one that critically fails and one that succeeds both fail instead.
        public bool SharesFailedSaves;
        // The Hit Points it gives back as the time of the world goes by. Null for none.
        public SpellTimeHealing TimeHealing;
        // The most damage one creature took from it, for what its user does with it afterwards, as a seed that gives back the life it drew.
        public int MostDamageDealt;
        // The area it was cast at. Null for one without an area.
        public SpellDamageArea CastArea;
        // How much lower the DC of the flat check to cast a spell under this condition is for the creatures the spell affects, as a hum that helps a stupefied mind.
        public string EasedCastCondition;
        public int CastCheckReduction;
        // The spells its user can cast while this one lasts, without a slot, as a breath of smoke after eating fire (CastSpellEffect).
        public readonly List<GrantedSpellAction> ListGrantedAction;
        // The images it made are each their own: a blow that ends one leaves the others.
        public bool ImagesFallAlone;
        // Where its user sees or hears from. Null for its own body.
        public SpellViewpoint Viewpoint;
        // The hands of its user reach what is beside its zone as if it stood there (FarHand).
        public bool ReachesFromZone;
        // Where its user can come back at once. Null for a spell that keeps no place.
        public FramedPoint KeptPlace;
        // What it does for the breath of the creatures it affects. Null for nothing.
        public SpellBreathGift BreathGift;
        // The leashes it holds creatures on.
        public readonly List<CreatureLeash> ListLeash;
        // The needs of the creatures it affects that don't grow while it lasts.
        public readonly List<LifeNeeds> ListSteadyNeed;
        // How much more a night in a bed gives them, in comfort.
        public int SleepComfort;
        // How it lets them go outside fights. Null for a spell that changes nothing there.
        public SpellOverlandPace OverlandPace;
        // They leave a trail behind them (GlitteringTrail).
        public bool LeavesTrail;
        // What it holds in the world.
        private readonly List<SpellTrace> ListTrace;
        // It lasts on a creature until that one casts a spell that deals damage or heals.
        public bool EndsAfterDamagingCast;
        // The rolls the creatures it affects make with mythic proficiency, separated by commas. Empty for none.
        public string MythicRolls;
        // A new turn of its user follows each of its turns while it lasts, as time stopped for the others (Skirmish.StartNextTurn).
        public bool KeepsTurn;
        // The roll each creature it affects keeps for a check. Null for none.
        public SpellKeptRoll KeptRoll;
        // What the creatures it affects do to the rolls of each other. Null for nothing.
        public SpellTurnFate TurnFate;
        // The spell ends for everyone once a creature it affects falls unconscious or dies.
        public bool EndsWithFallenCreature;
        // The moment of its cast its user can go back to. Null for none.
        public SpellMoment Moment;
        // Its zones attempt to counteract the spells cast from outside of them, at its rank with the offset (SpellGlobes).
        public bool CounteractsOutsideSpells;
        public int CounteractRankOffset;
        // The spells whose zone stopped the part of this one that came in as it was cast.
        public readonly List<ActiveSpell> ListStoppingGlobe;
        // It attempts to counteract the teleportations of the creatures it affects, or into and out of its zone, and the summonings there (PlanarBars).
        public bool BarsTeleports;
        public bool BarsSummonings;
        // The zones of the spells with one of these traits do nothing in its own.
        public readonly List<string> ListKeptOutTraitPath;
        // The creatures that saved again against it already, with an effect that repeats a save.
        private readonly List<PlayerCharacter> ListRepeatedSaver;
        // The rank the granted spells are cast at, as the rank of a spell copied from its caster. 0 for this spell's own rank.
        public int GrantedSpellRank;
        // Casting the granted spell spends a spell slot of its rank, as a spell pieced together from another caster's.
        public bool GrantedSpellSpendsSlot;
        // The uses of the granted spell, when the creatures this one affects have it too. Null when only its user has it.
        public SharedGrantedAction SharedGrant;
        // The guardian it makes. Null for none.
        public SpellGuard Guard;
        // What it does to the other spells that come to affect a creature. Null for nothing.
        public SpellPunishment Punishment;
        // How far each creature it shuts in is from the way out (SpellPuzzle).
        public readonly Dictionary<PlayerCharacter, int> DicPuzzleProgressByCreature;
        // The spell holds back the consequence of the attack that triggered it, which plays once the spell ends (DelayedConsequence, null until the attack is held).
        public bool DelaysTriggeringAttack;
        public EncounterSequence DelayedConsequence;
        // A weapon the spell took from its holder and keeps aside, which falls at the spell user's feet when the spell ends. Null for none.
        public Weapon StoredWeapon;
        // The spell lasts on its user even when it is cast at a creature, as a crown of snakes that spit at it.
        public bool LastsOnSpellUser;
        // The weapon the spell makes for the creatures it affects, which vanishes with it. Null for none.
        public SpellConjuredWeapon ConjuredWeapon;
        // The creatures the spell affects seem to have fallen dead: their enemies don't look for them while it lasts.
        public bool FeignsDeath;
        // The spell ends at the end of the turn in progress, whoever's it is, as a creature dispersed into air until then (EncounterTurnEnd).
        public bool EndsWithTurnInProgress;
        // The spell ends once the moves that are part of its cast are over, as a bonus to the Speed of those Strides only (EncounterSpellCast).
        public bool EndsAfterMoves;
        // The extra feet per foot moved that difficult terrain doesn't cost the creatures it affects (IgnoredTerrain). 0 for a spell that doesn't help on such ground.
        public int IgnoredMoveCost;
        // The creatures it affects can pass through the space of an enemy when they Stride or Fly, once per round, and the round of the last time (SpaceCrossing).
        public bool CrossesSpaces;
        public int CrossedRound = -1;
        // The degree of the check that moved aside the creature whose space its user just went through (SpaceCrossing).
        public StrikeDegree CrossedDegree;
        // How far the creatures it affects Leap, in feet, whatever their Speed. 0 for a spell that doesn't change their Leaps.
        public int LeapFeet;
        // Its user re-forms in a space it chooses within this distance of where it is when the spell ends at the end of the turn. 0 for a spell without it.
        public int ReformDistanceFeet;
        // The round in which the spell last hid a damaged creature from the creature it affects, for one that does so once per round.
        public int HidingRound = -1;
        // The round and the turn in which the spell last gained a charge (StoredDamage), for one that gains it at most once a turn.
        public int ChargedRound = -1;
        public int ChargedTurn = -1;
        // The part of the damage of the creatures it affects its user takes instead. Null for none.
        public SpellDamageShare DamageShare;
        // The status bonus it adds to a roll of these a creature it affects failed, when that improves its degree, which ends it: rolls (RollNames), as Attack,Skill,Save.
        // Empty and 0 for none.
        public string NudgedRolls;
        public int RollNudge;
        // The number a d20 of these failed rolls must show for the creature to roll it again with its reaction, which ends the spell, as a lucky number. When
        // RerollRepeatFails, the same number again is a critical failure. Empty and 0 for none.
        public string RerolledRolls;
        public int RerolledNumber;
        public bool RerollRepeatFails;
        // A creature is part of only one such spell at a time, as its user or its target: the new one ends the others (CharacterActiveSpells.EndLinksWith).
        public bool LinksOnePair;
        // The spell ends at the end of its user's turn unless a creature has this mark of it, as a ward that lasts while its user keeps striking. Empty for none.
        public string KeepingMark;
        // The weapons the spell made fall from the creatures it affects, which it can move.
        public readonly List<FallenWeapon> ListFallenWeapon;
        // The spell ends once its user falls unconscious, as fire it ate (CharacterActiveSpells.EndSpellsOnUnconscious).
        public bool EndsWhenUserUnconscious;
        // Damage that takes the last temporary Hit Points of its user ends it.
        public bool EndsWithoutTemporaryHitPoints;
        // The spell ends with the fight, even with time left, as a rage.
        public bool EndsWithFight;
        // The spell ends once the last cast of this other one by its user does, as what a creature does only in its rage. Empty for none.
        public string EndsWithSpellPath = "";
        // The paths of what its user cast since it started, for what the user does once only while it lasts, as once each rage.
        public readonly List<string> ListUserCastPath;
        // The spell ends for a creature it affects once that one has more than this percentage of its Hit Points, as the wrath of one badly hurt. 0 for none.
        public int MaximumHitPointsPercent;
        // It lasts only while its user holds this.
        public WeaponGrip.HeldWeapons NeededWeapons;
        // It lasts only while the shield of its user is raised.
        public bool LastsWithRaisedShield;
        // The spell ends once its user leaves the stance whose sheet it is.
        public bool LastsWithStance;
        // The spell acts on a creature its user tumbles past or leaps over.
        public bool ActsOnUserPassing;
        // The condition that no longer keeps the creatures it affects from any action while the spell lasts, as a moment of calm in a rage. Empty for none.
        public string LiftedConditionName = "";
        // The light the spell sheds or takes away. Null for a spell that changes no light.
        public SpellLight Light;
        // The vision the spell gives the creatures it affects, and whether they see invisible creatures, as concealed.
        public CreatureVision.Visions Vision;
        public bool SeesInvisible;

        public ActiveSpell(CastableSpell SourceCastableSpell, int CastRank, int RoundsLeft)
        {
            this.SourceCastableSpell = SourceCastableSpell;
            SpellUser = SourceCastableSpell.SpellUser;
            CastSpell = SourceCastableSpell.CastSpell;
            this.CastRank = CastRank;
            EnchantedWeapon = SourceCastableSpell.ChosenWeapon;
            Choice = SourceCastableSpell.Choice;
            LastChoice = Choice;
            EasedCastCondition = string.Empty;
            DifficultySourceName = string.Empty;
            SustainRules = new SpellSustainRules();
            Amped = SourceCastableSpell.Amped;
            Naming = SourceCastableSpell.Naming;
            this.RoundsLeft = RoundsLeft;
            RoundCounter = new WorldRoundCounter(SpellUser.SimHour);
            ListStrikeDamage = new List<DamagePacket>();
            ListZone = new List<SpellZone>();
            ListBarrier = new List<SpellBarrier>();
            ListResistance = new List<ActiveSpellResistance>();
            ListLightCondition = new List<LightCondition>();
            ListReplacedSpellPath = new List<string>();
            ListSaveModifier = new List<ActiveSpellSaveModifier>();
            ListCircumstanceDefense = new List<ActiveSpellSaveModifier>();
            ListAffected = new List<PlayerCharacter>();
            KeptSpaces = new KeptSpaces();
            ListUnarmedAttack = new List<GivenUnarmedAttack>();
            ShownSharingPath = string.Empty;
            ListUserCastPath = new List<string>();
            ListFallenWeapon = new List<FallenWeapon>();
            ListReach = new List<SpellReach>();
            ListUnchangedCreature = new List<PlayerCharacter>();
            NudgedRolls = string.Empty;
            RerolledRolls = string.Empty;
            KeepingMark = string.Empty;
            ListImmunity = new List<string>();
            ListEffectBearer = new List<PlayerCharacter>();
            ListConditionBearer = new List<PlayerCharacter>();
            ListUntrainedSkill = new List<string>();
            RaisedSkillPath = string.Empty;
            DicGivenRankBySkillPath = new Dictionary<string, Proficiency.ProficiencyRanks>();
            ShownGroupSpellPath = string.Empty;
            ListConditionAside = new List<string>();
            ListTakenOption = new List<string>();
            SteadiedRolls = string.Empty;
            ListModifier = new List<ActiveSpellModifier>();
            ListTraitModifier = new List<ActiveSpellTraitModifier>();
            ListMarkModifier = new List<ActiveSpellMarkModifier>();
            ListStruckDamage = new List<ActiveSpellStruckDamage>();
            ListWardModifier = new List<ActiveSpellModifier>();
            ListPenaltyAgainst = new List<ActiveSpellPenaltyAgainst>();
            ListSense = new List<ActiveSpellSense>();
            ListConditionRelief = new List<ActiveSpellConditionRelief>();
            ListAddedTrait = new List<ActiveSpellAddedTrait>();
            ListCastTrait = new List<ActiveSpellCastTrait>();
            ListHealingBonus = new List<ActiveSpellHealingBonus>();
            ListHealingReduction = new List<ActiveSpellHealingReduction>();
            ListHealingCheck = new List<ActiveSpellHealingCheck>();
            ListPersistentCheck = new List<ActiveSpellPersistentCheck>();
            DicSeenThroughByObserver = new Dictionary<PlayerCharacter, bool>();
            ListRollFortune = new List<ActiveSpellRollFortune>();
            ListRollLimit = new List<SpellRollLimit>();
            ListImprovedSaveTraitPath = new List<string>();
            ListAfflictionCare = new List<AfflictionCare>();
            EndsAfterRolls = string.Empty;
            ListSummoned = new List<PlayerCharacter>();
            ListRaisedCreature = new List<PlayerCharacter>();
            ListAnchored = new List<PlayerCharacter>();
            DicSaveDegreeByCreature = new Dictionary<PlayerCharacter, StrikeDegree>();
            ListCastTarget = new List<PlayerCharacter>();
            ListMark = new List<CreatureMark>();
            ListAIExpectedMark = new List<string>();
            ListGrantedFeat = new List<Feat>();
            AttackSource = string.Empty;
            ListGrantedAction = new List<GrantedSpellAction>();
            ListLeash = new List<CreatureLeash>();
            ListSteadyNeed = new List<LifeNeeds>();
            ListTrace = new List<SpellTrace>();
            MythicRolls = string.Empty;
            ListStoppingGlobe = new List<ActiveSpell>();
            ListKeptOutTraitPath = new List<string>();
            ListRepeatedSaver = new List<PlayerCharacter>();
            DicPuzzleProgressByCreature = new Dictionary<PlayerCharacter, int>();
        }

        // The creature whose turns the rounds of the spell pass on: its user, or a creature it affects while its user takes no turns, as an ally that fights on its own.
        // Null while none of them takes turns.
        public PlayerCharacter GetTurnKeeper()
        {
            if (TakesTurns(SpellUser))
            {
                return SpellUser;
            }

            foreach (PlayerCharacter AffectedCreature in ListAffected)
            {
                if (TakesTurns(AffectedCreature))
                {
                    return AffectedCreature;
                }
            }

            return null;
        }

        // In a fight, a creature that died or was knocked out without dying is skipped.
        private static bool TakesTurns(PlayerCharacter Creature)
        {
            return Creature.Combat.CombatEncounter != null && !Creature.Combat.Dead && (Creature.CurrentHP > 0 || Creature.Combat.DyingValue > 0);
        }

        private bool IsInFight()
        {
            if (SpellUser.Combat.CombatEncounter != null)
            {
                return true;
            }

            foreach (PlayerCharacter AffectedCreature in ListAffected)
            {
                if (AffectedCreature.Combat.CombatEncounter != null)
                {
                    return true;
                }
            }

            return false;
        }

        // The world is at that hour: outside a fight, the time gone by since the last count takes its rounds from the spell. In a fight turns count instead.
        // Its user and the creatures it affects all call it, so that the spell ends in time when one of them is away.
        public void CountWorldTime(double WorldHour)
        {
            if (IsInFight())
            {
                RoundCounter.SkipTo(WorldHour);
                return;
            }

            int PassedRounds = RoundCounter.CountRounds(WorldHour, RoundsLeft);
            if (PassedRounds > 0)
            {
                RoundsLeft -= PassedRounds;
                SustainedThisTurn = false;
                if (TimeHealing != null)
                {
                    TimeHealing.PassRounds(PassedRounds, ListAffected);
                }
            }
        }

        public void AddTrace(SpellTrace AddedTrace)
        {
            ListTrace.Add(AddedTrace);
        }

        // True when it holds something in the world that no save keeps, as a cabin.
        public bool HoldsPlace()
        {
            return ListTrace.Count > 0 && !LeavesTrail;
        }

        // Follows what it leaves in the world. False once nothing is left of it.
        public bool FollowTraces()
        {
            if (LeavesTrail && ListTrace.Count == 0)
            {
                foreach (PlayerCharacter AffectedCreature in ListAffected)
                {
                    ListTrace.Add(new GlitteringTrail(AffectedCreature));
                }
            }

            foreach (SpellTrace ActiveTrace in ListTrace)
            {
                ActiveTrace.Follow();
                if (ActiveTrace.IsLost())
                {
                    return false;
                }
            }

            return true;
        }

        public void EndTraces()
        {
            foreach (SpellTrace EndedTrace in ListTrace)
            {
                EndedTrace.End();
            }

            ListTrace.Clear();
        }

        // True for a spell that goes on after a fight for the time it has left. One that is Sustained, one without a set time, and one that leaves something on the field,
        // holds something aside or gives another body end with the fight.
        public bool OutlastsFight()
        {
            if (LastsAnywhere)
            {
                return true;
            }

            if (EndsWithFight || CastSpell.IsSustained || CastSpell.Duration == Spell.Durations.Unlimited || CastSpell.Duration == Spell.Durations.Varies || EndsWithTurnInProgress
                || KeepingMark.Length > 0)
            {
                return false;
            }

            bool LeavesSomething = SummonsCreature || ListZone.Count > 0 || ListBarrier.Count > 0 || PlacesZonesOnResult || PlacesBarriersOnResult;
            bool HoldsSomething = StoredWeapon != null || ConjuredWeapon != null || CarriedCompanion != null || DelayedConsequence != null;
            bool GivesBody = Form != null || GivesSize || FlightRule != null;
            return !LeavesSomething && !HoldsSomething && !GivesBody;
        }

        // How long the spell still lasts, for the character page.
        public string GetTimeLeftText()
        {
            if (CastSpell.Duration == Spell.Durations.UntilDailyPreparations)
            {
                return "until daily preparations";
            }

            if (RoundsLeft == 1)
            {
                return "1 round left";
            }

            if (RoundsLeft < RoundsPerMinute)
            {
                return RoundsLeft + " rounds left";
            }

            return WorldTimeText.GetText(RoundsLeft * WorldRoundCounter.HoursPerRound) + " left";
        }

        // The temporary Hit Points of the creature are what is left of those the spell gave it.
        public bool HoldsTemporaryHitPointsOf(PlayerCharacter AffectedCreature)
        {
            return TemporaryHitPoints > 0 && AffectedCreature.Combat.TempHP <= TemporaryHitPoints;
        }

        public List<CreatureMark> GetMarks()
        {
            return new List<CreatureMark>(ListMark);
        }

        public bool HasMarks()
        {
            return ListMark.Count > 0;
        }

        // Once a fight is over, the marks that last until a turn of a combatant count the rounds of the spell user.
        public void CountMarksOnUserTurns()
        {
            foreach (CreatureMark ActiveMark in ListMark)
            {
                ActiveMark.Clock.CountOnTurnsOf(SpellUser);
            }
        }

        // The die of the cast, rolled the first time a condition of the spell needs it.
        public int GetCastDie(int Faces)
        {
            if (CastDieResult == 0)
            {
                CastDieResult = RandomHelper.Next(Faces) + 1;
            }

            return CastDieResult;
        }

        public void AddMark(CreatureMark AddedMark)
        {
            ListMark.Add(AddedMark);
        }

        public bool HasMark(PlayerCharacter Creature, string MarkName)
        {
            foreach (CreatureMark ActiveMark in ListMark)
            {
                if (ActiveMark.Creature == Creature && ActiveMark.MarkName == MarkName)
                {
                    return true;
                }
            }

            return false;
        }

        // True when a creature has the mark.
        private bool HasMarkedCreature(string MarkName)
        {
            foreach (CreatureMark ActiveMark in ListMark)
            {
                if (ActiveMark.MarkName == MarkName)
                {
                    return true;
                }
            }

            return false;
        }

        // True when the spell ends with the turn of its user: its last round is over, no creature has the mark that keeps it, or the creature whose damage it shares is
        // too far.
        public bool EndsWithUserTurn()
        {
            return (EndsAtTurnEnd && RoundsLeft <= 1 && Being == null) || (KeepingMark.Length > 0 && !HasMarkedCreature(KeepingMark)) || (DamageShare != null && DamageShare.IsBroken(this));
        }

        // True when the being of the spell departs with the turn of its user, which ends the spell (EncounterIncarnateDeparture).
        public bool IsBeingDeparting()
        {
            return Being != null && RoundsLeft <= 1;
        }

        // True when a mark of the spell keeps the attacker from attacking those it affects.
        public bool BarsAttacksOf(PlayerCharacter Attacker)
        {
            foreach (CreatureMark ActiveMark in ListMark)
            {
                if (ActiveMark.Creature == Attacker && ActiveMark.BarsAttacks)
                {
                    return true;
                }
            }

            return false;
        }

        public void RemoveMark(PlayerCharacter Creature, string MarkName)
        {
            for (int M = ListMark.Count - 1; M >= 0; M--)
            {
                if (ListMark[M].Creature == Creature && ListMark[M].MarkName == MarkName)
                {
                    ListMark.RemoveAt(M);
                }
            }
        }

        // The creature's turn starts or ends: the marks that last until then go away.
        public void EndTimedMarks(PlayerCharacter TurnCreature, bool AtTurnStart)
        {
            for (int M = ListMark.Count - 1; M >= 0; M--)
            {
                if (ListMark[M].Clock.AdvanceTurn(TurnCreature, AtTurnStart))
                {
                    ListMark.RemoveAt(M);
                }
            }
        }

        // True when the creature already saved against a spell that keeps its result (GetSaveDegree).
        public bool HasSaveDegree(PlayerCharacter Creature)
        {
            return KeepsSaveResults && DicSaveDegreeByCreature.ContainsKey(Creature);
        }

        // True when the creature saved against the spell, whether or not the spell keeps that result for its later saves.
        public bool RemembersSaveDegree(PlayerCharacter Creature)
        {
            return DicSaveDegreeByCreature.ContainsKey(Creature);
        }

        public StrikeDegree GetSaveDegree(PlayerCharacter Creature)
        {
            return DicSaveDegreeByCreature[Creature];
        }

        // True when the creature saved against the spell with one of the results, separated by | (FightRoll.ConditionMatches).
        public bool HasSaveResult(PlayerCharacter Creature, string Results)
        {
            return RemembersSaveDegree(Creature) && FightRoll.ConditionMatches(Results, GetSaveDegree(Creature));
        }

        // How many creatures saved against the spell with one of the results.
        public int CountSaveResults(string Results)
        {
            int ResultCount = 0;
            foreach (StrikeDegree SavedDegree in DicSaveDegreeByCreature.Values)
            {
                if (FightRoll.ConditionMatches(Results, SavedDegree))
                {
                    ResultCount++;
                }
            }

            return ResultCount;
        }

        // Another creature the spell was cast at that still stands, as the partner of one it drives to a meeting. Null for none.
        public PlayerCharacter GetOtherCastTarget(PlayerCharacter Creature)
        {
            foreach (PlayerCharacter OtherTarget in ListCastTarget)
            {
                if (OtherTarget != Creature && OtherTarget.CurrentHP > 0)
                {
                    return OtherTarget;
                }
            }

            return null;
        }

        public void RememberSaveDegree(PlayerCharacter Creature, StrikeDegree Degree)
        {
            DicSaveDegreeByCreature[Creature] = Degree;
        }

        // Adds the creatures with a result against the spell that the list doesn't have, as one its user struck after a Stride.
        public void AddStruckCreatures(List<PlayerCharacter> ListReachedCreature)
        {
            foreach (PlayerCharacter StruckCreature in DicSaveDegreeByCreature.Keys)
            {
                if (!ListReachedCreature.Contains(StruckCreature))
                {
                    ListReachedCreature.Add(StruckCreature);
                }
            }
        }

        // True when the creature already succeeded at its save against a spell that keeps its success.
        public bool KeptSaveSuccess(PlayerCharacter Creature)
        {
            return KeepsSaveSuccess && DicSaveDegreeByCreature.ContainsKey(Creature) && DicSaveDegreeByCreature[Creature] >= StrikeDegree.Success;
        }

        // True when the creature critically succeeded at its save against a spell that keeps its success: the spell does nothing more to it.
        public bool IsShakenOffBy(PlayerCharacter Creature)
        {
            return KeptSaveSuccess(Creature) && DicSaveDegreeByCreature[Creature] == StrikeDegree.CriticalSuccess;
        }

        // The options its user can Sustain it with now.
        public List<string> GetSustainChoices()
        {
            List<string> ListSustainChoice = new List<string>(SustainRules.ListChoice);
            if (SustainRules.VariesChoice)
            {
                ListSustainChoice.Remove(LastChoice);
            }

            foreach (string TakenOption in ListTakenOption)
            {
                ListSustainChoice.Remove(TakenOption);
            }

            // A spell that needs it to go on can be Sustained as it is, without another option.
            if (SustainRules.ChangesOption && CastSpell.IsSustained)
            {
                ListSustainChoice.Insert(0, string.Empty);
            }

            return ListSustainChoice;
        }

        // The creatures its zones stand around and move with, as the sick one a miasma comes from.
        public List<PlayerCharacter> GetZoneCenters()
        {
            List<PlayerCharacter> ListCenter = new List<PlayerCharacter>();
            foreach (SpellZone OwnZone in ListZone)
            {
                if (OwnZone.FollowsCreature())
                {
                    ListCenter.Add(OwnZone.CenterCreature);
                }
            }

            return ListCenter;
        }

        // The spell goes on with the option its user Sustained it with. One that is kept also replaces the type of the damage it adds to Strikes.
        public void TakeSustainChoice(string SustainChoice)
        {
            LastChoice = SustainChoice;
            if (!SustainRules.ListKeptChoice.Contains(SustainChoice))
            {
                return;
            }

            foreach (DamagePacket StrikeDamage in ListStrikeDamage)
            {
                if (StrikeDamage.Type == Choice)
                {
                    StrikeDamage.Type = SustainChoice;
                }
            }

            Choice = SustainChoice;
        }

        // The barriers raised for a few rounds fall as the turn of the spell user starts once those are over.
        public void AdvanceBarrierRounds()
        {
            for (int B = ListBarrier.Count - 1; B >= 0; B--)
            {
                if (ListBarrier[B].RoundsLeft == 0)
                {
                    continue;
                }

                ListBarrier[B].RoundsLeft--;
                if (ListBarrier[B].RoundsLeft == 0)
                {
                    ListBarrier.RemoveAt(B);
                }
            }
        }

        // Sustaining a spell whose shield is raised on Sustain, as a shield of bone, makes a destroyed shield anew and raises it for each creature the spell affects.
        public void RaiseShieldOnSustain()
        {
            if (Shield == null || !Shield.RaisedOnSustain)
            {
                return;
            }

            if (Shield.IsDestroyed && Shield.RecreatedOnSustain)
            {
                Shield.Recreate();
            }

            if (Shield.IsDestroyed)
            {
                return;
            }

            foreach (PlayerCharacter AffectedCreature in ListAffected)
            {
                ShieldBlock.RaiseSpellShield(AffectedCreature, this);
            }
        }

        // True when the spell lessened the condition a save gave and ends at the degree of that save.
        public bool EndsAfterRelief(string ConditionName, StrikeDegree Degree)
        {
            foreach (ActiveSpellConditionRelief ConditionRelief in ListConditionRelief)
            {
                if (ConditionRelief.EndsSpellWhen.Length > 0 && ConditionRelief.Relieves(ConditionName) && FightRoll.ConditionMatches(ConditionRelief.EndsSpellWhen, Degree))
                {
                    return true;
                }
            }

            return false;
        }

        public void RollDuration()
        {
            if (DurationDiceCount <= 0)
            {
                return;
            }

            RoundsLeft = 0;
            for (int D = 0; D < DurationDiceCount; D++)
            {
                RoundsLeft += RandomHelper.Next(DurationDiceFaces) + 1;
            }
        }

        // The best vision in the dark among its user and the creatures it affects, without what this spell gives.
        public CreatureVision.Visions GetSharedVision()
        {
            CreatureVision.Visions BestVision = SpellUser.ActiveSpells.GetOwnVision();
            foreach (PlayerCharacter AffectedCreature in ListAffected)
            {
                CreatureVision.Visions CreatureOwnVision = AffectedCreature.ActiveSpells.GetOwnVision();
                if (CreatureOwnVision > BestVision)
                {
                    BestVision = CreatureOwnVision;
                }
            }

            return BestVision;
        }

        // True once the spell is cast when it only lasts for the creatures it has a result on, and has none: every one of them resisted.
        public bool IsFeltByNobody()
        {
            bool ActsOnNewTargets = SustainChoosesTarget || SustainRules.ListTargetedChoice.Count > 0;
            bool LeavesSomething = ListZone.Count > 0 || ListBarrier.Count > 0 || ListSummoned.Count > 0 || ListConditionBearer.Count > 0 || ListEffectBearer.Count > 0;
            return GivesEffectOnResult && !ActsOnNewTargets && !LeavesSomething && ListAffected.Count == 0;
        }

        // True for a care that lasts until the next save against the affliction.
        public bool IsSaveCareFor(Affliction Asset)
        {
            foreach (AfflictionCare GivenCare in ListAfflictionCare)
            {
                if (GivenCare.EndsAfterSave && GivenCare.IsFor(Asset))
                {
                    return true;
                }
            }

            return false;
        }

        public void NoteRepeatedSave(PlayerCharacter Creature)
        {
            ListRepeatedSaver.Add(Creature);
        }

        public bool WasSaveRepeated(PlayerCharacter Creature)
        {
            return ListRepeatedSaver.Contains(Creature);
        }

        // A spell without a set time keeps lasting as it did.
        public void HalveDuration()
        {
            RoundsLeft = Math.Max(1, RoundsLeft / 2);
        }

        // An action given twice, as by a heightened version of the same effect, is given once.
        public void GrantAction(string SpellPath, string CapabilityPath, bool EndsWhenCast)
        {
            GrantedSpellAction EarlierAction = GetGrantedAction(SpellPath);
            if (EarlierAction != null)
            {
                ListGrantedAction.Remove(EarlierAction);
            }

            ListGrantedAction.Add(new GrantedSpellAction(SpellPath, CapabilityPath, EndsWhenCast));
        }

        // Null when it doesn't grant that spell.
        public GrantedSpellAction GetGrantedAction(string SpellPath)
        {
            foreach (GrantedSpellAction GivenAction in ListGrantedAction)
            {
                if (GivenAction.SpellPath == SpellPath)
                {
                    return GivenAction;
                }
            }

            return null;
        }

        // Those already offered to its user.
        public List<CharacterCapability> GetGrantedCapabilities()
        {
            List<CharacterCapability> ListGrantedCapability = new List<CharacterCapability>();
            foreach (GrantedSpellAction GivenAction in ListGrantedAction)
            {
                if (GivenAction.Capability != null)
                {
                    ListGrantedCapability.Add(GivenAction.Capability);
                }
            }

            return ListGrantedCapability;
        }

        // True when casting the spell it grants ends it, as a breath of smoke ends eating fire.
        public bool EndsWhenCast(string SpellPath)
        {
            GrantedSpellAction GivenAction = GetGrantedAction(SpellPath);
            return GivenAction != null && GivenAction.EndsSpellWhenCast;
        }

        // True when the effects of the spell gave it something that lasts. A spell without them ends once it is cast.
        public bool HasLastingEffects()
        {
            bool ChangesSight = InvisibleUntilMoveAction || ConcealedWhileMoving || ConcealedOutsideBrightLight || Conceals || Light != null || Vision != CreatureVision.Visions.Normal
                || SeesInvisible || ListSense.Count > 0 || GlowColor != Vector3.Zero || NegatesConcealment || CoverDegreesRemoved > 0
                || ShowsCreature || SharesVision || KeepsCompanionAway || HoldsCreatureInside || Viewpoint != null || ReachesFromZone || BreathGift != null
                || TakesMinion || Disbelief != null || Deceit != null || ActionLock != null;
            bool ChangesDefenses = Shield != null || Armor != null || ListResistance.Count > 0 || ListSaveModifier.Count > 0 || TemporaryHitPoints > 0 || MeleeAttackFlatCheck > 0
                || RangedAttackFlatCheck > 0 || ListCircumstanceDefense.Count > 0 || ListTraitModifier.Count > 0 || ListImprovedSaveTraitPath.Count > 0 || ListImmunity.Count > 0;
            bool ChangesBody = Form != null || ListUnarmedAttack.Count > 0 || ListReach.Count > 0 || MinimumReachFeet > 0 || GivesSize || ShrinksSize || ConjuredWeapon != null || Punishment != null
                || AttackTraitPath.Length > 0;
            bool ChangesFoes = ListMarkModifier.Count > 0 || ListStruckDamage.Count > 0 || ListWardModifier.Count > 0 || ListConditionRelief.Count > 0 || ListAddedTrait.Count > 0;
            bool ChangesRecovery = ListHealingBonus.Count > 0 || ListHealingReduction.Count > 0 || ListHealingCheck.Count > 0 || ListPersistentCheck.Count > 0 || HoldsAffliction
                || ListAfflictionCare.Count > 0 || TimeHealing != null || SharesFailedSaves;
            bool ChangesActions = FlightRule != null || ListStrikeDamage.Count > 0 || ForcesLethalStrikes || ListModifier.Count > 0 || ListUntrainedSkill.Count > 0
                || ListGrantedAction.Count > 0 || MythicRolls.Length > 0 || BarsTeleports || KeepsTurn || KeptRoll != null || TurnFate != null
                || ListRollFortune.Count > 0 || ListRollLimit.Count > 0 || DamageLuck != SpellDamageLuck.None || DurationKeeping != null
                || IgnoresAttackHindrances || GivesReactions || ListGrantedFeat.Count > 0
                || DamageShare != null || RollNudge > 0 || RerolledNumber > 0 || IgnoredMoveCost > 0 || CrossesSpaces || LeapFeet > 0 || LiftedConditionName.Length > 0
                || ListCastTrait.Count > 0 || ChangesUserPassiveBonuses || ListPenaltyAgainst.Count > 0 || RaisedSkillPath.Length > 0 || SteadiedRolls.Length > 0
                || DicGivenRankBySkillPath.Count > 0;
            bool LeavesSomething = SummonsCreature || ListZone.Count > 0 || ListBarrier.Count > 0 || PlacesZonesOnResult || PlacesBarriersOnResult || HoldsConditions;
            bool ActsLater = RepeatsOnSustain || ActsOnUserTurnEnd || ActsOnUserTurnStart || ActsOnTurns || ActsOnEnd || ActsOnDamageDealtByTarget || ActsOnDamageDealtByUser
                || ActsOnUserCast || ActsOnUserPassing || ActsOnDismiss || ActsOnTargetStrikes || ActsOnTargetStrikeDamage || ActsOnStrikeReceived || CanBeDismissedOnHit
                || ChangesPassiveBonuses || KeepsWeaponInHand || TakesGreatestResistance || ShapesUserSpells || ListConditionAside.Count > 0;
            bool GivesShape = Meld != null || DisguiseResult != 0 || ListLightCondition.Count > 0;
            bool ChangesCreature = ChangesSight || ChangesDefenses || ChangesBody || ChangesRecovery || ChangesActions || GivesShape;
            bool WaitsForItsEnd = DelaysTriggeringAttack || EndsWithTurnInProgress || EndsWithSpellPath.Length > 0;
            bool ChangesDailyLife = ListSteadyNeed.Count > 0 || SleepComfort > 0 || OverlandPace != null || LeavesTrail || ListTrace.Count > 0;
            return ChangesCreature || ChangesDailyLife || ChangesFoes || LeavesSomething || ActsLater || FeignsDeath || WaitsForItsEnd;
        }

        // True for a spell that gives its user a bonus against its target, as a mark.
        public bool HelpsUserAgainstTarget()
        {
            foreach (ActiveSpellMarkModifier MarkModifier in ListMarkModifier)
            {
                if (MarkModifier.Helps(this, SpellUser))
                {
                    return true;
                }
            }

            return false;
        }

        // True when the spell shows the creatures it affects to the observer (ShowsCreature).
        public bool ShowsCreatureTo(PlayerCharacter Observer)
        {
            if (!ShowsCreature || Observer == SpellUser)
            {
                return ShowsCreature;
            }

            if (ShownGroupSpellPath.Length > 0 && SpellUser.ActiveSpells.IsBoundWith(Observer, ShownGroupSpellPath))
            {
                return true;
            }

            foreach (ActiveSpell SharedCast in SpellUser.ActiveSpells.GetLastingCasts(ShownSharingPath))
            {
                if (Observer.ActiveSpells.SharesCast(SharedCast))
                {
                    return true;
                }
            }

            return false;
        }

        // True for the spell or action at the path, used on the creature. An ally its user shares it with isn't one of its targets.
        public bool IsCastAt(string SpellPath, PlayerCharacter Creature)
        {
            return (CastTarget == Creature || ListAffected.Contains(Creature)) && string.Equals(CastSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase)
                && !Creature.ActiveSpells.SharesCast(this);
        }

        // True for a spell that strengthens the Strikes of the creature it affects or gives it an attack, known before it is cast.
        public bool HasSkillsForStrikes()
        {
            if (ListUnarmedAttack.Count > 0 || ConjuredWeapon != null)
            {
                return true;
            }

            foreach (ActiveSpellModifier SpellModifier in ListModifier)
            {
                if (BattleCondition.Listed(SpellModifier.Rolls, "Damage"))
                {
                    return true;
                }
            }

            return SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.BeforeStrikeRollRequirementName)
                || SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.BeforeStrikeDamageRequirementName)
                || SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.SpellTargetStrikeDamageRequirementName);
        }

        // A creature is under one polymorph effect at a time (CastableSpell.CounteractPolymorphs).
        public bool IsPolymorph()
        {
            return Form != null || SaveEffect.HasTraitName(CastSpell.ListTraitsRelativePath, "Polymorph");
        }

        // True when one of the attacks it gives takes the place of the creature's fist.
        public bool ReplacesFist()
        {
            foreach (GivenUnarmedAttack GivenAttack in ListUnarmedAttack)
            {
                if (GivenAttack.Rules.ReplacesFist)
                {
                    return true;
                }
            }

            return false;
        }

        // True for the attacks the spell acts on: those with the weapon it is cast on or the one it made, or any for a spell without either.
        public bool ActsOnStrikesWith(Weapon Attack)
        {
            if (ConjuredWeapon != null)
            {
                return ConjuredWeapon.HasMade(Attack);
            }

            return EnchantedWeapon == null || EnchantedWeapon.IsUsedBy(Attack);
        }

        // True for a spell cast on this very weapon.
        public bool IsOnWeapon(Weapon SpellWeapon)
        {
            return EnchantedWeapon != null && EnchantedWeapon.HeldWeapon != null && EnchantedWeapon.HeldWeapon.IsSameObjectAs(SpellWeapon);
        }

        // Both spells are cast on weapons, each on its own.
        public bool IsOnAnotherWeapon(ActiveSpell OtherSpell)
        {
            return EnchantedWeapon != null && OtherSpell.EnchantedWeapon != null && !EnchantedWeapon.IsSameWeapon(OtherSpell.EnchantedWeapon);
        }

        // A spell can be Sustained once per turn, the turn it is cast included, when its duration is sustained, when its skills act or its zone moves when it is
        // Sustained, or when Sustaining it changes one of its options or the size of its emanation, and not past the number of Sustains it has.
        public bool CanSustain()
        {
            if (SustainedThisTurn || (MaxSustains > 0 && SustainCount >= MaxSustains))
            {
                return false;
            }

            if (CastSpell.IsSustained || RepeatsOnSustain || (SustainRules.ZoneMoveFeet > 0 && !SustainRules.MovesZoneEachTurn) || SustainRules.ChangesOption)
            {
                return true;
            }

            foreach (SpellZone ActiveZone in ListZone)
            {
                if (ActiveZone.ChangesOnSustain())
                {
                    return true;
                }
            }

            return false;
        }

        // Keeps a sustained spell until the end of the next turn of its user, and changes the size of each zone that changes when it is Sustained, with the option its
        // user chose (TakeSustainChoice).
        // Returns what the spell user does, for the combat log.
        public string Sustain()
        {
            List<SpellZone> ListResizedZone = new List<SpellZone>();
            foreach (SpellZone ActiveZone in ListZone)
            {
                if (ActiveZone.ChangesOnSustain())
                {
                    ListResizedZone.Add(ActiveZone);
                }
            }

            SustainedThisTurn = true;
            SustainCount++;
            foreach (SpellZone ResizedZone in ListResizedZone)
            {
                ResizedZone.Grow();
            }

            string Result = "sustains " + CastSpell.Name + ".";
            foreach (SpellZone ResizedZone in ListResizedZone)
            {
                Result = "changes " + CastSpell.Name + " to " + ResizedZone.GetRadiusFeet() + " feet.";
            }

            return Result;
        }
    }
}
