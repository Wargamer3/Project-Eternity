using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the creatures a spell affects come out of it, beyond its damage and conditions, gathered from the effects of its Spell Cast moment:
    // the incapacitation of a spell that can take a creature out of a fight at once, the temporary immunity a creature gains once the spell affected it,
    // how the spell pushes or pulls it, the afflictions it gives, and the temporary Hit Points the spell user gains from it.
    public sealed class SpellOutcomeRules
    {
        // What a loosened grip takes from the attacks with the weapon, as after a Disarm.
        private const int LooseGripPenalty = 2;

        // A temporary immunity this short is counted in the rounds of the encounter; a longer one, or one gained outside an encounter, in hours of the world.
        private const int EncounterImmunityRounds = 10;
        private const double HoursPerRound = 6d / 3600d;

        // The spell has incapacitation: a creature of a level above twice the rank it was cast at comes out one degree better.
        public bool HasIncapacitation;
        public int IncapacitationRank;
        // The rank the spell is cast at, as a counteract against it reads.
        public int CastRank;
        // The cast, as the reactions to it see and change it, shared by every roll of the spell. Null for a spell whose save or attack starts without a cast.
        public TriggeringSpell CastingSpell;
        // The spell the creature becomes temporarily immune to, empty when it gains no immunity, the degree of its save that gives it, empty for every degree,
        // and how long it lasts.
        public string ImmunityKey;
        public string ImmunityWhen;
        public int ImmunityRounds;
        public double ImmunityHours;
        // The creatures get the immunity once the spell ends for them instead of on their save, as a curse they can't suffer again for 1 minute after it.
        public bool ImmunityAtSpellEnd;
        // The spell user gets the immunity too when a creature does, as both creatures a transposition swaps.
        public bool ImmunityIncludesSpellUser;
        // The immunity is only against the spell when this same user casts it, as the medicine of one healer.
        public bool ImmunityIsToSpellUser;
        // A creature that isn't hostile to the spell user fails its save without rolling, as one that agrees to swap places.
        public bool WillingCreaturesFail;
        // The degree at which the attack that triggered the reaction spell is resolved against the target instead of the spell user, as a swap that puts the target
        // in its way. Empty for none.
        public string RedirectsAttackWhen;
        // What the user of the spell can only use so many times a day (InnateSpellUses). Empty for none.
        public string DailyUseName;
        // What the end of a state takes from the creature that was in it: its wounded condition goes up, or it falls to 0 Hit Points.
        public int AddedWounds;
        public bool DropsToZeroHitPoints;
        // The lasting spell of the cast these rules belong to.
        public ActiveSpell SourceSpell;
        // The spell acts at one of its moments, without an action or a reaction of its user, for whom it is no hostile action.
        public bool ActsByItself;
        // A creature the spell throws can Strike a foe with its reaction as it lands beside it.
        public bool OffersStrikeAfterToss;
        // The degree of the result at which the creature gets what the spell gives while it lasts, as a penalty only the enemies that failed their save take.
        // Empty for every creature the spell affects.
        public string LastingEffectWhen;
        // The degree of the result at which the spell ends for the creature, as a haunting it shakes off. Empty for none.
        public string EndsForCreatureWhen;
        // The degree of the result at which the whole spell ends, its zones and barriers included, as a veil whose creature steps out of it. Empty for none.
        public string EndsSpellWhen;
        // The degree of the result at which the creature can't move into the zones of the spell anymore. Empty for none.
        public string BarsZonesWhen;
        // On that result of its save, a creature leaving the zones of the spell goes back into them, and its move ends (SpellZone.Holds). Empty for a spell that lets it out.
        public string HoldsInZonesWhen;
        // The creature the zones are barred to can't come closer to the user of the spell in them.
        public bool RepelsBarredCreature;
        // The conditions of the spell the creature becomes temporarily immune to once it had them, as one a swarm of fireflies can't blind again.
        public List<SpellConditionImmunity> ListConditionImmunity;
        // The abilities of its user the spell uses up for a time once it is cast, as a healing that comes back 10 minutes later.
        public List<AbilityCooldown> ListCooldown;
        // The rank of the slot the action spends once used. 0 for none.
        public int SpentSlotRank;
        // The abilities of its user that the cast makes ready again, before it uses up others.
        public readonly List<string> ListReadiedAbility;
        // The creature the Strike that delivers the spell was made against, and the damage of that Strike by type: the damage of the spell is combined with it against the defenses
        // of that creature. Null and empty for damage that counts on its own.
        public PlayerCharacter CombinedCreature;
        public readonly Dictionary<string, int> DicCombinedDamageByType;
        // The skill the creature can check instead of its save when its modifier is higher, as Acrobatics to keep its balance on grease. Empty for none.
        public string AlternativeSaveSkill;
        // The creature rolls with that skill whether or not it is better than its save.
        public bool ReplacesSaveWithSkill;
        // The spell attack is a melee attack whatever the range of the spell, as that of a shadow beside its target.
        public bool AttacksInMelee;
        // A spell attack that fails, but not critically, deals half its damage.
        public bool HalvesDamageOnFailedAttack;
        // The Hardness the spell's damage ignores when the target has no more than it. 0 for none.
        public int IgnoredHardness;
        // A dying creature the spell reaches stops dying, and stays unconscious at 0 Hit Points.
        public bool Stabilizes;
        // The creatures escape the spells that immobilize or grab them, except those of a higher rank than this one.
        public bool EscapesBindings;
        // The save whose DC a spell attack rolls against instead of the target's AC, as a vine against its Fortitude. Empty for the AC.
        public string AttackAgainstSave;
        public List<SpellMovementHindrance> ListMovementHindrance;
        // The degree at which the attacker whose attack triggered the reaction spell rolls that attack twice and keeps the worse result. Empty for none.
        public string AttackMisfortuneWhen;
        // What the attacker takes when that attack roll ends badly, at a degree of its save.
        public List<SpellAttackBacklash> ListAttackBacklash;
        // How far the move the creature is making carries on once it ends, in the direction of its last 5 feet, as a wind at its back. 0 for none.
        public int PropelledMovementFeet;
        // The class of the spell user's companion that flies to the creature and rides on it, sheltering it with its wings, as a witch's familiar, and how far it flies.
        // Empty for none.
        public string ShelteringCompanionClassPath;
        public int ShelteringFlightFeet;
        // What the spell does against the damage of the effect that triggered it, for each creature it reaches.
        public List<SpellDamageProtection> ListDamageProtection;
        // The resistances the spell gives each creature it reaches for a turn.
        public List<SpellTimedResistance> ListTimedResistance;
        // The help it gives against persistent damage, and what it does to the afflictions of a creature, on the degree of its result.
        public List<SpellPersistentRecovery> ListPersistentRecovery;
        public List<SpellAfflictionChange> ListAfflictionChange;
        // The types of affliction it draws from the creature to the spell user while it lasts, separated by |. Empty for none.
        public string DrawnAfflictionTypes;
        // The penalties to the save against the spell, as positive amounts, and the degrees its result goes up, or down when negative.
        public int SaveCircumstancePenalty;
        public int SaveStatusPenalty;
        public int SaveDegreeChange;
        // A creature that critically fails its save takes the damage of a failure.
        public bool CriticalFailureTakesFullDamage;
        // The lasting spell is Sustained without an action once the damage of the moment is dealt.
        public bool SustainsSpell;
        // The degree of the save on which a creature makes the zones of the spell grow. Empty for none.
        public string ZoneGrowthWhen;
        public int ZoneGrowthFeet;
        public int ZoneGrowthMaximumFeet;
        // The dice of temporary Hit Points the spell user gets for each creature the spell reaches without one of the traits, separated by |. Null for none.
        public DamagePacket HitPointsPerCreature;
        public string HitPointsExcludedTraitPaths;
        // What takes the hit of the attack that triggered the spell in the target's place, as a wooden double. Null for none.
        public AttackAbsorber TriggeringAttackAbsorber;
        // The spell attempts to Disarm the creature it reaches with a melee spell attack, and keeps the weapon it knocks away (ActiveSpell.StoredWeapon).
        public bool DisarmsIntoSpell;
        // The spell its user is granted is cast at once, once the triggering damage is dealt, at a creature its user chooses, as a bottled storm released at once.
        public bool UsesGrantedSpellAtOnce;
        // The spell user draws the weapon the spell that granted this one keeps aside (ActiveSpell.StoredWeapon), as a vanished weapon taken back.
        public bool DrawsStoredWeapon;
        // How far the spell user flies directly away from the creature once it saved, as one that flutters away from its attacker in a shower of sparks, and the degree
        // of the save at which that creature can't react to the flight. 0 and empty for none.
        public int SpellUserFlightFeet;
        public string FlightIgnoresReactionsWhen;
        // The degrees of the save at which the creature can't observe the spell user until the end of its turn, as a curse of outrage. Empty for none.
        public string BlocksObservationWhen;
        // The creatures with one of these traits get a result one degree worse than they rolled on their save, as water and plant creatures against a drying spell.
        // Empty for none.
        public string WorseSaveTraitPaths;
        // The creatures its Strikes hit critically save one degree worse against what it does.
        public bool WorsensSaveAfterCriticalStrike;
        // The creature that saves now was hit critically.
        public bool FollowsCriticalStrike;
        // The degree of the save at which the creature makes a Strike against itself, such as a cry that drives the creatures it confuses to lash out. Empty for none.
        public string SelfStrikeWhen;
        // The type of the damage the spell stored that it discharges now at a creature beside the one it affects. Empty when it discharges none.
        public string DischargedDamageType;
        // The degree of the save at which the creature dies, as at a word of death. Empty for none.
        public string KillsWhen;
        // The degree of the save on which the creature is sent away. Empty for none.
        public string BanishesWhen;
        // The result that has the creature drop the weapons it holds, or only one, and the one that only loosens its grip. Empty for none.
        public string DropsWeaponsWhen;
        public bool DropsOneWeapon;
        public string LoosensGripWhen;
        // The circumstance bonus of the creatures to their saves against it in a fight.
        public int SaveCircumstanceBonus;
        // Its user goes on with another action on the creatures whose result says so.
        public bool GoesOnWithResult;
        // The spell that granted this one, and the degree at which it ends. Empty for a spell that leaves it as it is.
        public ActiveSpell GrantingSpell;
        public string EndsGrantingSpellWhen;
        // The unarmed attack the spell gives its user that Grapples the creature the spell acts on. Empty for none.
        public string GrapplingAttackName;
        public List<SpellForcedMovement> ListForcedMovement;
        // The share of its air a creature keeps on each degree.
        public readonly List<SpellBreathTheft> ListBreathTheft;
        // How far it lets the creatures go on each degree.
        public readonly List<SpellLeash> ListLeash;
        // The shares of the hurt the spell user would take that the creature takes instead on the degree of its save, as one that throws itself in front of the blow.
        public List<SpellHurtShare> ListHurtShare;
        // The falls the creature takes at the degree of its result, one per degree: the falls a spell adds at the same degree add up, as its heightened distances.
        public List<SpellFall> ListFall;
        // The degree at which a flying creature stops flying and falls, as a spell that pushes it to the ground. Empty for none.
        public string GroundsWhen;
        // The creature it grounds reaches the ground without damage from the fall.
        public bool GroundsGently;
        // The materials the spell's damage counts as against weaknesses, resistances and immunities, such as silver moonlight.
        public List<string> ListDamageMaterial;
        // How much lower the circumstance bonus to AC of the target counts against the spell attack, as a bolt that phases through a shield or cover.
        public int CircumstanceArmorReduction;
        // The target is off-guard against the spell attack, as against one that falls on it from above.
        public bool TargetIsOffGuard;
        // The damage the spell deals to its own user on the degree of the attack or of its Strike, as a blow of force that comes back.
        public readonly List<DamagePacket> ListSpellUserDamage;
        // A creature the spell brings to 0 Hit Points dies, as a death effect.
        public bool KillsAtZeroHitPoints;
        // The spell goes no further once a creature critically succeeds at its save, as a chain of lightning.
        public bool StopsAtCriticalSuccess;
        // The hunger the spell takes from the creature, as a full meal of conjured food. 0 for none.
        public int HungerRelief;
        // How much it lowers their needs.
        public readonly List<SpellNeedRelief> ListNeedRelief;
        // The meal and the bed it offers them. Null for none.
        public SpellHospitality Hospitality;
        // The talk its user has with each of them. Null for none.
        public SpellWords Words;
        // Each of them lights something it carries, as a torch.
        public bool LightsFires;
        // What burns on each of them goes out, as a torch.
        public bool SnuffsFires;
        // What it does once, to the world around its user.
        public readonly List<SpellDeed> ListDeed;
        // The nights of rest it gives, and how many times the Hit Points of one each of them gives back. 0 for none.
        public int RestNights;
        public int RestHitPointsMultiplier;
        // Its user and the creatures it reaches use the best d20 one of them rolled for initiative.
        public bool SharesInitiativeRoll;
        // The circumstance penalty to the save of creatures with one of these traits, separated by |, as animals before a patron's growl. Empty for none.
        public string SavePenaltyTraitPaths;
        public int SavePenalty;
        // The zones placed once the result against the target is known.
        public List<SpellZonePlacement> ListZonePlacement;
        // What the zones of the lasting spell become for the creature on its result.
        public List<SpellZoneCreatureChange> ListZoneChange;
        public List<SpellAfflictionGrant> ListAffliction;
        public List<SpellUserHitPointsGrant> ListSpellUserHitPoints;
        // The conditions the spell raises on the degree of the save or the attack, as fear that deepens.
        public List<SpellConditionIncrease> ListConditionIncrease;
        // What a spell attack does once its damage is dealt (SpellAttackAftermath).
        public List<SpellSplash> ListSplash;
        public List<SpellAttackSave> ListAttackSave;
        // The barriers the spell raises around a creature on the degree of its save, as a cage.
        public List<SpellBarrierRaise> ListBarrierRaise;
        // What it gives for a time on the degree of the result, as a bonus for 1 round.
        public readonly SpellTimedOutcome TimedOutcome;
        // The degree of the result at which the lasting spell goes on for one more round, up to that many rounds left. Empty for none.
        public string ExtendsSpellWhen;
        public int MaximumRoundsLeft;
        // How long the lasting spell goes on by the degree of the result, as 1 round after a success. Empty when it lasts as its own duration says.
        public readonly List<SpellResultDuration> ListResultDuration;
        // The degree of the save at which the creature wastes the action that made the spell ask for it, and that action. Empty and null for none.
        public string WastesActionWhen;
        public CreatureAction WastedAction;
        // How many more actions the creature can spend, in its turn, to succeed at the save without rolling it. 0 when it can't.
        public int ActionsToAvoidSave;
        // The fall of the weapon the creature was about to take in hand. Null for none.
        public SpellWeaponFall WeaponFall;
        // How far each weapon the lasting spell made fall moves now. 0 when it doesn't.
        public float FallenWeaponFeet;
        // The degree of the save at which the creature it lasts on is spared from what made the lasting spell react, and the save that creature was about to attempt. Empty
        // and null for none.
        public string SparesDefenderWhen;
        public DefensiveSave SparedSave;
        // The degree of the save at which the reaction gives its status bonus to the save that made the lasting spell react, and that reaction. Empty and null for none.
        public string RaisesSaveWhen;
        // The action shapes the next spell of its user (CharacterCombat.NextSpellshape).
        public bool ShapesNextSpell;
        // The action makes the next spell of its user cost fewer actions. Null for one that doesn't.
        public SpellQuickening NextSpellQuickening;
        // What follows the spell depends on its result, which is rolled even when nothing else does.
        public bool NeedsResult;
        // The user of the action looks from the place of the spell that grants it, or with its own eyes again.
        public bool SwitchesViewpoint;
        // It stands in for another spell its user chooses. Null for one that doesn't.
        public SpellDuplication Duplication;
        // The spell its user casts with it, which it keeps until its trigger comes. Null for none.
        public CompanionSpell Companion;
        // How many ranks higher its damage and its healing are than the rest of the spell. 0 for its own rank.
        public int AddedDamageRanks;
        // The damage types the creatures it affects resist by the rank of the spell its user casts, until its next turn. Empty for none.
        public string CastRankResistanceTypes;
        // The check its user makes as it shapes its next spell. Null for none.
        public ShapingCheck ShapingCheck;
        // The action that keeps the place of a spell that waits for a creature. Empty for a spell that takes effect at once.
        public string WaitingActionPath;
        // The spell its user has waiting takes effect on the creature of the moment.
        public bool ReleasesWaitingCast;
        // The action changes the rank of the next spell of its user. Null for one that doesn't.
        public SpellRankChange NextSpellRankChange;
        // The spell spends no spell slot.
        public bool KeepsSpellSlot;
        // Its user has the slot of the spell it chose back (PreparedSpells.RecoverSlot).
        public bool RecoversSpellSlot;
        // How many of its spells its user can then Sustain without an action this turn.
        public int GrantedFreeSustains;
        // The Focus Points its user and its target gain, or lose when negative.
        public int UserFocusChange;
        public int TargetFocusChange;
        // The area of the spell leaves its user alone.
        public bool SparesSpellUser;
        // How many creatures in its area the spell can leave alone: allies it would harm, and foes it would heal.
        public int SparedCreatureCount;
        // The Hit Points its user loses, which each creature it reaches regains.
        public readonly List<DamageExpression> ListGivenHitPoints;
        // How much of the resistance to each type its damage ignores.
        public readonly Dictionary<string, int> DicLoweredResistanceByType;
        public int RaisedSaveBonus;
        public SaveReaction RaisingReaction;
        // What the results of the check of a reaction give the save that triggered it.
        public readonly List<SaveAid> ListSaveAid;
        // The hurt what it gives for a time waits for, as temporary Hit Points for the creature it leaves standing. Null when that comes at once.
        public HurtEvent GivesAfterHurt;
        // The check the spell user makes against each foe the cast reaches, whose degree gives what depends on one. Null for a cast without a check.
        public SpellUserCheck UserCheck;
        // What the degree of that check does to a patient.
        public readonly SpellTreatment Treatment;
        // What the spell user remembers of the creatures the cast reaches.
        public readonly List<SpellCreatureMemory> ListCreatureMemory;
        // How the result of its check changes that.
        public readonly List<SpellMemoryChange> ListMemoryChange;
        // The creature the range of the spell starts from: its user, or the animal it is cast through. Null for a spell that starts without a cast.
        public PlayerCharacter Origin;
        // The degree of its check at which the spell user is hidden from the creature, whose attention it diverts. Empty for a spell that doesn't.
        public string HidesUserWhen;
        // The degree at which it stays so after the end of its turn, and for how many of its turns more. Empty for a usual diversion.
        public string HidesUserLongerWhen;
        public int AddedHiddenTurns;
        // The degree at which the check of the spell user, made against each foe, hides the target from it. Empty for an action that doesn't divert foes from an ally.
        public string DivertsFoesWhen;
        // The area the spell was cast in, whose origin and direction a forced movement can follow. Null for a spell without an area.
        public SpellDamageArea Area;
        // The damage is an area's though the creatures don't save against it together, as the damage of a zone to one that starts its turn there.
        public bool DealsAreaDamage;
        // The area a forced movement is measured from, as a pull toward its center: the area of the cast, or the zone that acts on the creature. Null for one measured
        // from the spell user.
        public SpellDamageArea MovementArea;

        public SpellOutcomeRules()
        {
            Treatment = new SpellTreatment();
            ListCreatureMemory = new List<SpellCreatureMemory>();
            ListMemoryChange = new List<SpellMemoryChange>();
            ListGivenHitPoints = new List<DamageExpression>();
            HidesUserWhen = string.Empty;
            HidesUserLongerWhen = string.Empty;
            AddedHiddenTurns = 0;
            DivertsFoesWhen = string.Empty;
            ImmunityKey = string.Empty;
            ImmunityWhen = string.Empty;
            RedirectsAttackWhen = string.Empty;
            DailyUseName = string.Empty;
            AttackAgainstSave = string.Empty;
            LastingEffectWhen = string.Empty;
            EndsForCreatureWhen = string.Empty;
            EndsSpellWhen = string.Empty;
            BarsZonesWhen = string.Empty;
            HoldsInZonesWhen = string.Empty;
            RepelsBarredCreature = false;
            ZoneGrowthWhen = string.Empty;
            HitPointsExcludedTraitPaths = string.Empty;
            FlightIgnoresReactionsWhen = string.Empty;
            BlocksObservationWhen = string.Empty;
            ListSpellUserDamage = new List<DamagePacket>();
            ListSaveAid = new List<SaveAid>();
            ListConditionImmunity = new List<SpellConditionImmunity>();
            ListCooldown = new List<AbilityCooldown>();
            ListReadiedAbility = new List<string>();
            DicCombinedDamageByType = new Dictionary<string, int>();
            AlternativeSaveSkill = string.Empty;
            ReplacesSaveWithSkill = false;
            AttackMisfortuneWhen = string.Empty;
            ShelteringCompanionClassPath = string.Empty;
            WorseSaveTraitPaths = string.Empty;
            WorsensSaveAfterCriticalStrike = false;
            FollowsCriticalStrike = false;
            SelfStrikeWhen = string.Empty;
            DischargedDamageType = string.Empty;
            KillsWhen = string.Empty;
            BanishesWhen = string.Empty;
            DropsWeaponsWhen = string.Empty;
            DropsOneWeapon = false;
            LoosensGripWhen = string.Empty;
            SaveCircumstanceBonus = 0;
            GoesOnWithResult = false;
            EndsGrantingSpellWhen = string.Empty;
            ListForcedMovement = new List<SpellForcedMovement>();
            ListBreathTheft = new List<SpellBreathTheft>();
            ListLeash = new List<SpellLeash>();
            ListNeedRelief = new List<SpellNeedRelief>();
            ListDeed = new List<SpellDeed>();
            ListHurtShare = new List<SpellHurtShare>();
            ListMovementHindrance = new List<SpellMovementHindrance>();
            ListAttackBacklash = new List<SpellAttackBacklash>();
            ListDamageProtection = new List<SpellDamageProtection>();
            ListTimedResistance = new List<SpellTimedResistance>();
            ListPersistentRecovery = new List<SpellPersistentRecovery>();
            ListAfflictionChange = new List<SpellAfflictionChange>();
            DrawnAfflictionTypes = string.Empty;
            ListZonePlacement = new List<SpellZonePlacement>();
            ListZoneChange = new List<SpellZoneCreatureChange>();
            ListFall = new List<SpellFall>();
            GroundsWhen = string.Empty;
            ListDamageMaterial = new List<string>();
            DicLoweredResistanceByType = new Dictionary<string, int>();
            SavePenaltyTraitPaths = string.Empty;
            ListAffliction = new List<SpellAfflictionGrant>();
            ListSpellUserHitPoints = new List<SpellUserHitPointsGrant>();
            ListConditionIncrease = new List<SpellConditionIncrease>();
            ListSplash = new List<SpellSplash>();
            ListAttackSave = new List<SpellAttackSave>();
            ListBarrierRaise = new List<SpellBarrierRaise>();
            TimedOutcome = new SpellTimedOutcome();
            ListResultDuration = new List<SpellResultDuration>();
            ExtendsSpellWhen = string.Empty;
            WastesActionWhen = string.Empty;
            SparesDefenderWhen = string.Empty;
            RaisesSaveWhen = string.Empty;
            ShapesNextSpell = false;
            NextSpellQuickening = null;
            NeedsResult = false;
            SwitchesViewpoint = false;
            Duplication = null;
            Companion = null;
            AddedDamageRanks = 0;
            CastRankResistanceTypes = string.Empty;
            ShapingCheck = null;
            WaitingActionPath = string.Empty;
            ReleasesWaitingCast = false;
            NextSpellRankChange = null;
            KeepsSpellSlot = false;
            RecoversSpellSlot = false;
            GrantedFreeSustains = 0;
            UserFocusChange = 0;
            TargetFocusChange = 0;
            SparesSpellUser = false;
            SparedCreatureCount = 0;
        }

        public PlayerCharacter GetOrigin(PlayerCharacter SpellUser)
        {
            if (Origin == null)
            {
                return SpellUser;
            }

            return Origin;
        }

        public void Clear()
        {
            ListGivenHitPoints.Clear();
            HasIncapacitation = false;
            IncapacitationRank = 0;
            CastRank = 0;
            CastingSpell = null;
            ImmunityKey = string.Empty;
            ImmunityWhen = string.Empty;
            ImmunityRounds = 0;
            ImmunityHours = 0d;
            ImmunityAtSpellEnd = false;
            ImmunityIncludesSpellUser = false;
            ImmunityIsToSpellUser = false;
            WillingCreaturesFail = false;
            RedirectsAttackWhen = string.Empty;
            DailyUseName = string.Empty;
            AddedWounds = 0;
            DropsToZeroHitPoints = false;
            AttackAgainstSave = string.Empty;
            SourceSpell = null;
            ActsByItself = false;
            LastingEffectWhen = string.Empty;
            EndsForCreatureWhen = string.Empty;
            EndsSpellWhen = string.Empty;
            BarsZonesWhen = string.Empty;
            HoldsInZonesWhen = string.Empty;
            RepelsBarredCreature = false;
            ListConditionImmunity.Clear();
            ListCooldown.Clear();
            ListReadiedAbility.Clear();
            CombinedCreature = null;
            DicCombinedDamageByType.Clear();
            AlternativeSaveSkill = string.Empty;
            ReplacesSaveWithSkill = false;
            AttacksInMelee = false;
            HalvesDamageOnFailedAttack = false;
            IgnoredHardness = 0;
            Stabilizes = false;
            EscapesBindings = false;
            AttackMisfortuneWhen = string.Empty;
            ListAttackBacklash.Clear();
            PropelledMovementFeet = 0;
            ShelteringCompanionClassPath = string.Empty;
            ShelteringFlightFeet = 0;
            ListDamageProtection.Clear();
            ListTimedResistance.Clear();
            ListPersistentRecovery.Clear();
            ListAfflictionChange.Clear();
            DrawnAfflictionTypes = string.Empty;
            SaveCircumstancePenalty = 0;
            SaveStatusPenalty = 0;
            SaveDegreeChange = 0;
            CriticalFailureTakesFullDamage = false;
            SustainsSpell = false;
            ZoneGrowthWhen = string.Empty;
            ZoneGrowthFeet = 0;
            ZoneGrowthMaximumFeet = 0;
            HitPointsPerCreature = null;
            SpentSlotRank = 0;
            HitPointsExcludedTraitPaths = string.Empty;
            TriggeringAttackAbsorber = null;
            DisarmsIntoSpell = false;
            UsesGrantedSpellAtOnce = false;
            DrawsStoredWeapon = false;
            SpellUserFlightFeet = 0;
            FlightIgnoresReactionsWhen = string.Empty;
            BlocksObservationWhen = string.Empty;
            WorseSaveTraitPaths = string.Empty;
            WorsensSaveAfterCriticalStrike = false;
            FollowsCriticalStrike = false;
            SelfStrikeWhen = string.Empty;
            DischargedDamageType = string.Empty;
            KillsWhen = string.Empty;
            BanishesWhen = string.Empty;
            DropsWeaponsWhen = string.Empty;
            DropsOneWeapon = false;
            LoosensGripWhen = string.Empty;
            SaveCircumstanceBonus = 0;
            GoesOnWithResult = false;
            GrantingSpell = null;
            EndsGrantingSpellWhen = string.Empty;
            GrapplingAttackName = "";
            ListForcedMovement.Clear();
            ListBreathTheft.Clear();
            ListLeash.Clear();
            ListHurtShare.Clear();
            ListMovementHindrance.Clear();
            ListZonePlacement.Clear();
            ListZoneChange.Clear();
            ListFall.Clear();
            GroundsWhen = string.Empty;
            GroundsGently = false;
            ListDamageMaterial.Clear();
            DicLoweredResistanceByType.Clear();
            CircumstanceArmorReduction = 0;
            TargetIsOffGuard = false;
            ListSpellUserDamage.Clear();
            KillsAtZeroHitPoints = false;
            StopsAtCriticalSuccess = false;
            HungerRelief = 0;
            ListNeedRelief.Clear();
            Hospitality = null;
            Words = null;
            LightsFires = false;
            SnuffsFires = false;
            ListDeed.Clear();
            RestNights = 0;
            RestHitPointsMultiplier = 0;
            SharesInitiativeRoll = false;
            SavePenaltyTraitPaths = string.Empty;
            SavePenalty = 0;
            ListAffliction.Clear();
            ListSpellUserHitPoints.Clear();
            ListConditionIncrease.Clear();
            ListSplash.Clear();
            ListAttackSave.Clear();
            ListBarrierRaise.Clear();
            TimedOutcome.Clear();
            ListResultDuration.Clear();
            ExtendsSpellWhen = string.Empty;
            MaximumRoundsLeft = 0;
            WastesActionWhen = string.Empty;
            WastedAction = null;
            ActionsToAvoidSave = 0;
            WeaponFall = null;
            FallenWeaponFeet = 0f;
            SparesDefenderWhen = string.Empty;
            SparedSave = null;
            RaisesSaveWhen = string.Empty;
            ShapesNextSpell = false;
            NextSpellQuickening = null;
            NeedsResult = false;
            SwitchesViewpoint = false;
            Duplication = null;
            Companion = null;
            AddedDamageRanks = 0;
            CastRankResistanceTypes = string.Empty;
            ShapingCheck = null;
            WaitingActionPath = string.Empty;
            ReleasesWaitingCast = false;
            NextSpellRankChange = null;
            KeepsSpellSlot = false;
            RecoversSpellSlot = false;
            GrantedFreeSustains = 0;
            UserFocusChange = 0;
            TargetFocusChange = 0;
            SparesSpellUser = false;
            SparedCreatureCount = 0;
            RaisedSaveBonus = 0;
            RaisingReaction = null;
            ListSaveAid.Clear();
            GivesAfterHurt = null;
            UserCheck = null;
            Treatment.Clear();
            Origin = null;
            ListCreatureMemory.Clear();
            ListMemoryChange.Clear();
            HidesUserWhen = string.Empty;
            HidesUserLongerWhen = string.Empty;
            AddedHiddenTurns = 0;
            DivertsFoesWhen = string.Empty;
            Area = null;
            DealsAreaDamage = false;
        }

        // The key of the temporary immunity to a spell, whoever casts it.
        public static string GetImmunityKey(Spell ImmuneSpell)
        {
            return GetImmunityKey(ImmuneSpell.RelativePath);
        }

        public static string GetImmunityKey(string SpellPath)
        {
            return "Spell:" + SpellPath;
        }

        // The key of the temporary immunity to a spell when this creature casts it.
        public static string GetOwnImmunityKey(Spell ImmuneSpell, PlayerCharacter SpellUser)
        {
            if (SpellUser.CharacterSaveId != Guid.Empty)
            {
                return GetImmunityKey(ImmuneSpell) + ":" + SpellUser.CharacterSaveId;
            }

            return GetImmunityKey(ImmuneSpell) + ":" + SpellUser.Name;
        }

        public bool IsIncapacitating(PlayerCharacter Creature)
        {
            return HasIncapacitation && Creature.Level > IncapacitationRank * 2;
        }

        // True when the result against a creature does something beside damage and conditions, such as a fall or a push: the spell rolls for it.
        public bool ActsOnResult()
        {
            if (NeedsResult || ListBreathTheft.Count > 0 || ListLeash.Count > 0 || CaresForCreatures())
            {
                return true;
            }

            return ListForcedMovement.Count > 0 || ListAffliction.Count > 0 || ListSpellUserHitPoints.Count > 0 || ListConditionIncrease.Count > 0 || ListFall.Count > 0 || GroundsWhen.Length > 0
                || ListZonePlacement.Count > 0 || SelfStrikeWhen.Length > 0 || DischargedDamageType.Length > 0 || KillsWhen.Length > 0 || ListMovementHindrance.Count > 0
                || EndsGrantingSpellWhen.Length > 0 || RedirectsAttackWhen.Length > 0 || AddedWounds > 0 || DropsToZeroHitPoints
                || AttackMisfortuneWhen.Length > 0 || GrapplingAttackName.Length > 0 || ListAttackBacklash.Count > 0 || ListHurtShare.Count > 0 || ListBarrierRaise.Count > 0
                || LastingEffectWhen.Length > 0 || EndsForCreatureWhen.Length > 0
                || ListZoneChange.Count > 0 || EndsSpellWhen.Length > 0 || BarsZonesWhen.Length > 0 || HoldsInZonesWhen.Length > 0 || ListPersistentRecovery.Count > 0 || ListAfflictionChange.Count > 0
                || TimedOutcome.GivesSomething() || ListResultDuration.Count > 0 || ExtendsSpellWhen.Length > 0 || WastesActionWhen.Length > 0 || SparesDefenderWhen.Length > 0
                || DropsWeaponsWhen.Length > 0 || LoosensGripWhen.Length > 0
                || BanishesWhen.Length > 0 || RaisesSaveWhen.Length > 0 || ListSaveAid.Count > 0 || RestNights > 0 || ListGivenHitPoints.Count > 0
                || ListSpellUserDamage.Count > 0 || WeaponFall != null || MovesFallenWeapon();
        }

        // The creature gets what the spell gives while it lasts, when the degree of its result says so.
        public void GiveLastingEffect(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            if (SourceSpell != null && SourceSpell.Disbelief != null)
            {
                SourceSpell.Disbelief.NoteFirstDegree(Creature, Degree);
            }

            if (SourceSpell != null && SourceSpell.ActionLock != null)
            {
                SourceSpell.ActionLock.NoteDegree(Creature, Degree);
            }

            if (LastingEffectWhen.Length > 0 && Creature.CurrentHP > 0 && FightRoll.ConditionMatches(LastingEffectWhen, Degree))
            {
                SourceSpell.SpellUser.ActiveSpells.GiveLastingEffect(SourceSpell, Creature, Fight);
            }
        }

        // The creature starts to hold its breath with only a share of its air, on the degree that says so.
        public void StealBreath(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            foreach (SpellBreathTheft ActiveTheft in ListBreathTheft)
            {
                if (FightRoll.ConditionMatches(ActiveTheft.When, Degree) && Creature.CurrentHP > 0)
                {
                    Creature.Combat.Breath.Steal(Fight, ActiveTheft.KeptPercent);
                }
            }
        }

        // The user of the spell that grants the action looks from the place of that spell, or with its own eyes again.
        public void SwitchViewpoint(ActiveSpell GrantingSpell)
        {
            if (SwitchesViewpoint && GrantingSpell != null && GrantingSpell.Viewpoint != null)
            {
                GrantingSpell.Viewpoint.IsLookedThrough = !GrantingSpell.Viewpoint.IsLookedThrough;
            }
        }

        // The spell holds the creature on a leash when its result says so.
        public void TieCreature(PlayerCharacter Creature, StrikeDegree Degree)
        {
            foreach (SpellLeash ActiveLeash in ListLeash)
            {
                if (FightRoll.ConditionMatches(ActiveLeash.When, Degree) && Creature.CurrentHP > 0 && Creature.Combat.CombatEncounter != null)
                {
                    CreatureLeashes.Tie(SourceSpell, Creature, ActiveLeash);
                }
            }
        }

        // What the spell gives for a time on the creature's result, and the rounds it adds to itself.
        public void GiveTimedOutcome(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            if (GivesAfterHurt != null)
            {
                SpellTimedOutcome LateOutcome = new SpellTimedOutcome();
                LateOutcome.AddRules(TimedOutcome);
                GivesAfterHurt.ListLateOutcome.Add(new HurtLateOutcome(SourceSpell, LateOutcome, Creature, Degree));
            }
            else
            {
                TimedOutcome.Apply(SourceSpell, Creature, Degree, Fight);
            }

            foreach (SpellResultDuration ActiveDuration in ListResultDuration)
            {
                if (FightRoll.ConditionMatches(ActiveDuration.When, Degree))
                {
                    SourceSpell.RoundsLeft = ActiveDuration.Rounds;
                }
            }

            if (ExtendsSpellWhen.Length > 0 && FightRoll.ConditionMatches(ExtendsSpellWhen, Degree) && SourceSpell.RoundsLeft < MaximumRoundsLeft)
            {
                SourceSpell.RoundsLeft++;
                Fight.ReportOutcome(new CombatLogLine().AddAction(SourceSpell.CastSpell.Name).AddText(" goes on for another round."));
            }
        }

        public void WasteAction(StrikeDegree Degree)
        {
            if (WastesActionWhen.Length > 0 && FightRoll.ConditionMatches(WastesActionWhen, Degree))
            {
                WastedAction.IsWasted = true;
            }
        }

        // The weapon the creature was about to take in hand falls in its space and moves away.
        public void DropHandledWeapon(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            if (WeaponFall == null || !FightRoll.ConditionMatches(WeaponFall.When, Degree))
            {
                return;
            }

            FallenWeapon FallingWeapon = FallenWeapon.DropFrom(Creature, WeaponFall.WeaponTarget);
            Fight.ReportOutcome(new CombatLogLine().AddAction(FallingWeapon.Weapon.Name).AddText(" falls to the ground at the feet of ").AddCombatant(Creature).AddText("."));
            SourceSpell.ListFallenWeapon.Add(FallingWeapon);
            if (WeaponFall.MoveFeet > 0f)
            {
                MoveFallenWeapon(FallingWeapon, WeaponFall.MoveFeet, Fight);
            }
        }

        private bool MovesFallenWeapon()
        {
            if (FallenWeaponFeet <= 0f)
            {
                return false;
            }

            foreach (FallenWeapon LyingWeapon in SourceSpell.ListFallenWeapon)
            {
                if (LyingWeapon.IsOnGround())
                {
                    return true;
                }
            }

            return false;
        }

        // The weapons the lasting spell made fall move, except those that were picked up since.
        public void MoveFallenWeapons(Skirmish Fight)
        {
            if (FallenWeaponFeet <= 0f)
            {
                return;
            }

            for (int W = SourceSpell.ListFallenWeapon.Count - 1; W >= 0; W--)
            {
                if (SourceSpell.ListFallenWeapon[W].IsOnGround())
                {
                    MoveFallenWeapon(SourceSpell.ListFallenWeapon[W], FallenWeaponFeet, Fight);
                }
                else
                {
                    SourceSpell.ListFallenWeapon.RemoveAt(W);
                }
            }
        }

        private static void MoveFallenWeapon(FallenWeapon MovedWeapon, float Feet, Skirmish Fight)
        {
            MovedWeapon.MoveAtRandom(Feet);
            Fight.ReportOutcome(new CombatLogLine().AddAction(MovedWeapon.Weapon.Name).AddText(" scampers " + Feet + " feet away."));
        }

        public void SpareDefender(StrikeDegree Degree)
        {
            if (SparesDefenderWhen.Length > 0 && FightRoll.ConditionMatches(SparesDefenderWhen, Degree))
            {
                SparedSave.IsSpared = true;
            }
        }

        public void RaiseSave(StrikeDegree Degree)
        {
            foreach (SaveAid GivenAid in ListSaveAid)
            {
                GivenAid.Apply(Degree);
            }

            if (RaisesSaveWhen.Length > 0 && FightRoll.ConditionMatches(RaisesSaveWhen, Degree))
            {
                RaisingReaction.StatusBonus = Math.Max(RaisingReaction.StatusBonus, RaisedSaveBonus);
            }
        }

        public void EndForCreature(PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (EndsForCreatureWhen.Length > 0 && FightRoll.ConditionMatches(EndsForCreatureWhen, Degree) && SourceSpell.ListAffected.Contains(Creature))
            {
                SourceSpell.SpellUser.ActiveSpells.EndForCreature(SourceSpell, Creature);
            }
        }

        // The whole spell ends on the result, once all the rest of it is applied.
        public void EndSpell(StrikeDegree Degree)
        {
            if (EndsSpellWhen.Length > 0 && FightRoll.ConditionMatches(EndsSpellWhen, Degree) && SourceSpell.SpellUser.ActiveSpells.IsLasting(SourceSpell))
            {
                SourceSpell.SpellUser.ActiveSpells.EndSpell(SourceSpell);
            }

            if (EndsGrantingSpellWhen.Length > 0 && FightRoll.ConditionMatches(EndsGrantingSpellWhen, Degree))
            {
                GrantingSpell.SpellUser.ActiveSpells.EndSpell(GrantingSpell);
            }
        }

        // A creature that succeeded at its save against a spell that keeps its success succeeds again whatever it rolls later, unless it rolls better.
        public StrikeDegree KeepSaveSuccess(PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (Degree < StrikeDegree.Success && SourceSpell != null && SourceSpell.KeptSaveSuccess(Creature))
            {
                return StrikeDegree.Success;
            }

            return Degree;
        }

        public bool IsImmuneToCondition(PlayerCharacter Creature, string ConditionName)
        {
            foreach (SpellConditionImmunity ActiveImmunity in ListConditionImmunity)
            {
                if (ActiveImmunity.ConditionName == ConditionName && Creature.Combat.HasTemporaryImmunity(ActiveImmunity.Key))
                {
                    return true;
                }
            }

            return false;
        }

        // The zones of the lasting spell change for the creature on its result. UsedSkill: it used the skill that can replace its save.
        public void ChangeZonesForCreature(PlayerCharacter Creature, StrikeDegree Degree, bool UsedSkill, Skirmish Fight)
        {
            foreach (SpellZoneCreatureChange ActiveChange in ListZoneChange)
            {
                if (ActiveChange.When.Length == 0 || FightRoll.ConditionMatches(ActiveChange.When, Degree))
                {
                    ActiveChange.ApplyTo(SourceSpell, Creature, UsedSkill, Fight);
                }
            }

            if (HoldsInZonesWhen.Length > 0 && FightRoll.ConditionMatches(HoldsInZonesWhen, Degree))
            {
                foreach (SpellZone HoldingZone in SourceSpell.ListZone)
                {
                    HoldingZone.Hold(Creature, Fight);
                }
            }

            if (BarsZonesWhen.Length > 0 && FightRoll.ConditionMatches(BarsZonesWhen, Degree))
            {
                foreach (SpellZone BarringZone in SourceSpell.ListZone)
                {
                    BarringZone.GetCreatureState(Creature).IsBarred = true;
                    BarringZone.GetCreatureState(Creature).IsRepelled = RepelsBarredCreature;
                }
            }
        }

        public void Stabilize(PlayerCharacter Creature, Skirmish Fight)
        {
            if (Stabilizes && Creature.Combat.DyingValue > 0)
            {
                FightRoll.RecoverFromDying(Creature);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" stabilizes."));
            }
        }

        public void EscapeBindings(PlayerCharacter Creature, Skirmish Fight)
        {
            if (!EscapesBindings)
            {
                return;
            }

            foreach (ActiveCondition HeldCondition in new List<ActiveCondition>(Creature.Combat.Conditions))
            {
                bool IsBinding = BattleCondition.Listed(HeldCondition.Flag, "Immobilized") || BattleCondition.Listed(HeldCondition.Flag, "Grabbed")
                    || BattleCondition.Listed(HeldCondition.Flag, "Restrained");
                if (IsBinding && HeldCondition.OriginSpell != null && HeldCondition.OriginSpell.CastRank <= CastRank)
                {
                    Creature.Combat.EndCondition(HeldCondition);
                    Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(" escapes ").AddAction(HeldCondition.OriginSpell.CastSpell.Name).AddText("."));
                }
            }
        }

        // What the creature rolls against the spell, for the log.
        public string GetRolledName(string Save)
        {
            if (ReplacesSaveWithSkill)
            {
                return AlternativeSaveSkill;
            }

            return Save;
        }

        // How much higher the creature's modifier with the alternative skill is than its modifier to the save, its bonuses to the save included. 0 when it isn't, unless the
        // check replaces the save: then how much lower, below 0.
        public int GetAlternativeSkillBonus(PlayerCharacter Creature, string Save)
        {
            if (AlternativeSaveSkill.Length == 0)
            {
                return 0;
            }

            int SkillModifier = Creature.Combat.GetSkillCheckModifier(AlternativeSaveSkill) - Creature.Combat.CircumstancePenalty(AlternativeSaveSkill);
            int AddedModifier = SkillModifier + 10 - SaveDifficulty.GetDC(Creature, Save);
            if (ReplacesSaveWithSkill)
            {
                return AddedModifier;
            }

            return Math.Max(0, AddedModifier);
        }

        // The creature takes its share of the hurt the spell user would take, on the degree of its save, and the spell user takes the rest.
        public void ShareHurt(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Field)
        {
            foreach (SpellHurtShare ActiveShare in ListHurtShare)
            {
                if (!FightRoll.ConditionMatches(ActiveShare.When, Degree))
                {
                    continue;
                }

                HurtEvent SharedHurt = ActiveShare.Hurt;
                int SharedDamage = SharedHurt.Damage;
                if (ActiveShare.Share == SpellHurtShare.Shares.Half)
                {
                    SharedDamage = SharedDamage / 2;
                }

                SharedHurt.Damage -= SharedDamage;
                SharedHurt.MinimumHitPoints = Math.Max(SharedHurt.MinimumHitPoints, ActiveShare.SpellUserMinimumHitPoints);
                Field.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" takes ").AddNumber(SharedDamage).AddText(" of ").AddCombatant(SharedHurt.Target)
                    .AddText("'s damage."));
                Field.Hurt(new HurtEvent(Creature, SharedHurt.Source, SharedDamage, SharedHurt.Nonlethal, 1, 1, true, ActiveShare.KillsAtZeroHitPoints));
            }
        }

        // The Hit Points the nights of rest give the creature back.
        public int GetRestHitPoints(PlayerCharacter Creature)
        {
            if (RestNights <= 0)
            {
                return 0;
            }

            CharacterHealthRecovery Recovery = Creature.HealthRecovery;
            int NightHitPoints = Creature.Level * (Math.Max(1, Creature.CON) * Recovery.SleepMultiplier + Recovery.SleepHitPointsPerLevel);
            return NightHitPoints * RestHitPointsMultiplier * RestNights;
        }

        // The creature recovers as after its nights of rest: the conditions a night eases, then the Hit Points its level and its Constitution give back, and its wounds once it is whole.
        public void GiveRest(PlayerCharacter Creature, Skirmish Fight)
        {
            if (RestNights <= 0 || Creature.Combat.Dead)
            {
                return;
            }

            for (int N = 0; N < RestNights; N++)
            {
                ConditionRules.RecoverFromNightRest(Creature);
            }

            int HitPointsBefore = Creature.CurrentHP;
            Fight.Spells.HealCreature(Creature, GetRestHitPoints(Creature), false);
            if (Creature.CurrentHP >= Creature.MaxHP)
            {
                Creature.Combat.Wounded = 0;
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" rests in an instant and regains ").AddNumber(Creature.CurrentHP - HitPointsBefore).AddText(" HP."));
        }

        // True when the spell feeds, eases, hosts, talks to or lights something for those it reaches.
        public bool CaresForCreatures()
        {
            return HungerRelief > 0 || ListNeedRelief.Count > 0 || Hospitality != null || Words != null || LightsFires || SnuffsFires;
        }

        public void CareFor(PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            Nourish(Creature);
            foreach (SpellNeedRelief ActiveRelief in ListNeedRelief)
            {
                LifeNeedCare.Ease(Creature, ActiveRelief.Need, ActiveRelief.Amount, ActiveRelief.LeastLeft);
            }

            if (Hospitality != null)
            {
                Hospitality.Welcome(Creature);
            }

            if (Words != null)
            {
                Words.Exchange(SpellUser, Creature);
            }

            if (LightsFires)
            {
                Creature.Inventory.LightOneFire();
            }

            if (SnuffsFires)
            {
                Creature.Inventory.SnuffFires();
            }
        }

        public bool HasDeedToDo(PlayerCharacter SpellUser, string Choice)
        {
            foreach (SpellDeed PlannedDeed in ListDeed)
            {
                if (PlannedDeed.CanAct(SpellUser, Choice))
                {
                    return true;
                }
            }

            return false;
        }

        public void DoDeeds(ActiveSpell DoingSpell)
        {
            foreach (SpellDeed PlannedDeed in ListDeed)
            {
                PlannedDeed.Act(DoingSpell);
            }
        }

        // The creature gets the nourishment of a meal: its hunger goes down, and it recovers as after eating.
        private void Nourish(PlayerCharacter Creature)
        {
            if (HungerRelief <= 0)
            {
                return;
            }

            Creature.Hunger = Math.Max(0, Creature.Hunger - HungerRelief);
            Creature.HealthRecovery.RecoverFromMeal();
        }

        // The circumstance penalty to the creature's save against the spell: the one the spell gives it, or the one it has for its traits when it is worse.
        public int GetSavePenalty(PlayerCharacter Creature)
        {
            foreach (string TraitPath in SavePenaltyTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Creature.HasCreatureTrait(TraitPath))
                {
                    return Math.Max(SavePenalty, SaveCircumstancePenalty);
                }
            }

            return SaveCircumstancePenalty;
        }

        // What the spell does besides to one of the creatures it reaches, prepared for it alone, joins what it does to every creature: a fall, a push, a condition that
        // deepens. The worst of each kind of penalty is kept, and a degree given for the creature replaces the one for all.
        public void AddCreatureRules(SpellOutcomeRules CreatureOutcome)
        {
            SaveCircumstancePenalty = Math.Max(SaveCircumstancePenalty, CreatureOutcome.SaveCircumstancePenalty);
            SaveStatusPenalty = Math.Max(SaveStatusPenalty, CreatureOutcome.SaveStatusPenalty);
            SaveDegreeChange += CreatureOutcome.SaveDegreeChange;
            KillsAtZeroHitPoints = KillsAtZeroHitPoints || CreatureOutcome.KillsAtZeroHitPoints;
            CriticalFailureTakesFullDamage = CriticalFailureTakesFullDamage || CreatureOutcome.CriticalFailureTakesFullDamage;
            ListDamageMaterial.AddRange(CreatureOutcome.ListDamageMaterial);
            foreach (KeyValuePair<string, int> LoweredResistance in CreatureOutcome.DicLoweredResistanceByType)
            {
                LowerResistance(LoweredResistance.Key, LoweredResistance.Value);
            }

            ListForcedMovement.AddRange(CreatureOutcome.ListForcedMovement);
            ListBreathTheft.AddRange(CreatureOutcome.ListBreathTheft);
            ListLeash.AddRange(CreatureOutcome.ListLeash);
            ListMovementHindrance.AddRange(CreatureOutcome.ListMovementHindrance);
            ListHurtShare.AddRange(CreatureOutcome.ListHurtShare);
            ListAffliction.AddRange(CreatureOutcome.ListAffliction);
            ListAfflictionChange.AddRange(CreatureOutcome.ListAfflictionChange);
            ListPersistentRecovery.AddRange(CreatureOutcome.ListPersistentRecovery);
            ListSpellUserHitPoints.AddRange(CreatureOutcome.ListSpellUserHitPoints);
            Treatment.AddRules(CreatureOutcome.Treatment);
            ListConditionIncrease.AddRange(CreatureOutcome.ListConditionIncrease);
            ListZoneChange.AddRange(CreatureOutcome.ListZoneChange);
            ListBarrierRaise.AddRange(CreatureOutcome.ListBarrierRaise);
            TimedOutcome.AddRules(CreatureOutcome.TimedOutcome);
            foreach (SpellFall CreatureFall in CreatureOutcome.ListFall)
            {
                AddFall(CreatureFall.When, CreatureFall.FallFeet, CreatureFall.Arrest);
            }

            if (CreatureOutcome.DropsWeaponsWhen.Length > 0)
            {
                DropsWeaponsWhen = CreatureOutcome.DropsWeaponsWhen;
                DropsOneWeapon = CreatureOutcome.DropsOneWeapon;
            }

            if (CreatureOutcome.GroundsWhen.Length > 0)
            {
                GroundsWhen = CreatureOutcome.GroundsWhen;
                GroundsGently = CreatureOutcome.GroundsGently;
            }

            if (CreatureOutcome.LastingEffectWhen.Length > 0)
            {
                LastingEffectWhen = CreatureOutcome.LastingEffectWhen;
            }

            if (CreatureOutcome.EndsForCreatureWhen.Length > 0)
            {
                EndsForCreatureWhen = CreatureOutcome.EndsForCreatureWhen;
            }

            if (CreatureOutcome.SelfStrikeWhen.Length > 0)
            {
                SelfStrikeWhen = CreatureOutcome.SelfStrikeWhen;
            }

            if (CreatureOutcome.BlocksObservationWhen.Length > 0)
            {
                BlocksObservationWhen = CreatureOutcome.BlocksObservationWhen;
            }
        }

        // The degree of the creature's save once the spell raised or lowered it: for every creature (SaveDegreeChange), then one worse for one with a trait the spell is
        // worse against.
        public StrikeDegree ChangeSaveDegree(PlayerCharacter Creature, StrikeDegree Degree)
        {
            for (int D = 0; D < Math.Abs(SaveDegreeChange); D++)
            {
                if (SaveDegreeChange > 0)
                {
                    Degree = PracticeMath.Improve(Degree);
                }
                else
                {
                    Degree = PracticeMath.Worsen(Degree);
                }
            }

            if (HasWorseSaveTrait(Creature) || (WorsensSaveAfterCriticalStrike && FollowsCriticalStrike))
            {
                Degree = PracticeMath.Worsen(Degree);
            }

            return Degree;
        }

        // What the spell does to what the creature suffers from, on the degree of its result: its help against persistent damage, and its afflictions.
        public void HelpRecover(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            foreach (SpellPersistentRecovery ActiveRecovery in ListPersistentRecovery)
            {
                if (FightRoll.ConditionMatches(ActiveRecovery.When, Degree))
                {
                    ActiveRecovery.ApplyTo(Creature, Fight);
                }
            }

            foreach (SpellAfflictionChange ActiveChange in ListAfflictionChange)
            {
                if (FightRoll.ConditionMatches(ActiveChange.When, Degree))
                {
                    ActiveChange.ApplyTo(Creature, Fight);
                }
            }

            if (DrawnAfflictionTypes.Length > 0)
            {
                SourceSpell.SpellUser.Afflictions.DrawFrom(Creature, DrawnAfflictionTypes, SourceSpell, Fight);
            }
        }

        // A fall at a degree that already has one adds its distance to it, as the extra distance of a heightened version.
        public void AddFall(string When, int FallFeet, FallArrest Arrest)
        {
            for (int F = 0; F < ListFall.Count; F++)
            {
                if (ListFall[F].When == When)
                {
                    ListFall[F] = new SpellFall(When, ListFall[F].FallFeet + FallFeet, ListFall[F].Arrest);
                    return;
                }
            }

            ListFall.Add(new SpellFall(When, FallFeet, Arrest));
        }

        // The creature falls the distance of its degree where it now stands, and may arrest the fall as the spell allows.
        public void MakeCreatureFall(PlayerCharacter Creature, StrikeDegree Degree)
        {
            foreach (SpellFall ActiveFall in ListFall)
            {
                if (Creature.CurrentHP > 0 && FightRoll.ConditionMatches(ActiveFall.When, Degree))
                {
                    CombatFallRule.Active.ApplyLanding(Creature, ActiveFall.FallFeet, 0f, 0f, 0f, null, ActiveFall.Arrest);
                }
            }
        }

        // A flying creature stops flying at the degree and falls from where it is; its landing follows its conditions, such as one that doubles its fall damage.
        public void GroundCreature(PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (GroundsWhen.Length > 0 && FightRoll.ConditionMatches(GroundsWhen, Degree) && Creature.Combat.Flight != null)
            {
                Creature.Combat.Flight.Ground(Creature, GroundsGently);
            }
        }

        // The spell leaves the zones whose result is the one against the target. The creatures already standing in a zone don't enter it.
        public void PlaceZones(StrikeDegree Degree, Skirmish Field)
        {
            foreach (SpellZonePlacement ZonePlacement in ListZonePlacement)
            {
                if (FightRoll.ConditionMatches(ZonePlacement.When, Degree))
                {
                    ZonePlacement.PlacedZone.SourceSpell.ListZone.Add(ZonePlacement.PlacedZone);
                    if (!ZonePlacement.PlacedZone.ActsWhenPlaced)
                    {
                        ZonePlacement.PlacedZone.AddCreaturesInside(Field);
                    }
                }
            }
        }

        // The spell lets out the damage it stored, and starts to store it again.
        public void Discharge(PlayerCharacter Holder, Skirmish Field)
        {
            if (DischargedDamageType.Length > 0 && SourceSpell.StoredDamage > 0)
            {
                EncounterSpellDischarge SpellDischarge = new EncounterSpellDischarge(Field, SourceSpell, Holder, DischargedDamageType, SourceSpell.StoredDamage);
                SourceSpell.StoredDamage = 0;
                Field.StartSequence(SpellDischarge, Holder);
            }
        }

        // What an attack with the spell does to the creature on its degree once its damage and its conditions are dealt.
        public void ApplyAttackDegree(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeRoll Roll, StrikeDegree Degree, Skirmish Field)
        {
            AfflictCreature(SpellUser, Creature, Degree, Field);
            HelpRecover(Creature, Degree, Field);
            MoveCreature(SpellUser, Creature, Roll, Degree);
            MakeCreatureFall(Creature, Degree);
            GroundCreature(Creature, Degree);
            PlaceZones(Degree, Field);
            RaiseBarriers(Creature, Degree, Field);
            GiveLastingEffect(Creature, Degree, Field);
            GiveTimedOutcome(Creature, Degree, Field);
            EndForCreature(Creature, Degree);
            ChangeZonesForCreature(Creature, Degree, false, Field);
            DamageSpellUser(SpellUser, Degree, Field);
            DisarmCreature(Creature, Degree, Field);
            EndSpell(Degree);
        }

        // The spell turns against its user when the degree says so.
        public void DamageSpellUser(PlayerCharacter SpellUser, StrikeDegree Degree, Skirmish Field)
        {
            List<DamagePacket> ListDamage = new List<DamagePacket>();
            foreach (DamagePacket ReturnedDamage in ListSpellUserDamage)
            {
                if (FightRoll.ConditionMatches(ReturnedDamage.When, Degree))
                {
                    ListDamage.Add(ReturnedDamage);
                }
            }

            if (ListDamage.Count > 0)
            {
                Spell ReturnedSpell = SourceSpell.CastSpell;
                CombatLogLine OpeningLine = new CombatLogLine().AddCombatant(SpellUser).AddText("'s ").AddAction(ReturnedSpell.Name).AddText(" turns against its user.");
                Field.Spells.CastAutomaticDamage(SpellUser, SpellUser, ReturnedSpell.Name, ReturnedSpell.ListTraitsRelativePath, OpeningLine, ListDamage, false);
            }
        }

        // The creature lets go of its weapons, or holds them less well, when the degree of its result says so.
        public void DisarmCreature(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Field)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return;
            }

            bool DropsWeapons = DropsWeaponsWhen.Length > 0 && FightRoll.ConditionMatches(DropsWeaponsWhen, Degree);
            bool LoosensGrip = LoosensGripWhen.Length > 0 && FightRoll.ConditionMatches(LoosensGripWhen, Degree);
            if (!DropsWeapons && !LoosensGrip)
            {
                return;
            }

            foreach (Weapon HeldWeapon in new List<Weapon>(Creature.Combat.GetHeldWeapons()))
            {
                if (!Creature.Combat.IsHoldingWeapon(HeldWeapon) || WeaponGrip.IsWorn(HeldWeapon))
                {
                    continue;
                }

                if (DropsWeapons && Encounter.DropHeldWeapon(Creature, HeldWeapon))
                {
                    Field.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" drops ").AddAction(HeldWeapon.Name).AddText("."));
                }
                else if (LoosensGrip)
                {
                    Creature.Combat.RaiseWeaponGripPenalty(HeldWeapon, LooseGripPenalty);
                }

                if (DropsOneWeapon)
                {
                    return;
                }
            }
        }

        // The creature leaves the fight and the place, as one sent back to its home plane.
        public void BanishCreature(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Field)
        {
            if (BanishesWhen.Length > 0 && FightRoll.ConditionMatches(BanishesWhen, Degree) && Creature.Combat.CombatEncounter != null)
            {
                Creature.Combat.CombatEncounter.Banish(Creature);
            }
        }

        // The creature dies as from a death effect, unless it is immune to being killed by the spell for a time (SpellConditionImmunity) or a reaction keeps it alive.
        public void KillCreature(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Field)
        {
            if (KillsWhen.Length == 0 || !FightRoll.ConditionMatches(KillsWhen, Degree) || Creature.Combat.Dead)
            {
                return;
            }

            if (!Creature.Combat.HasTemporaryImmunity(SpellConditionImmunity.GetKey(SourceSpell.CastSpell, SpellConditionImmunity.DeathName)))
            {
                Field.KillAtOnce(Creature);
            }
        }

        // The spell user attempts a Grapple with the attack the spell gives it, as one that Sustains its tentacles. It takes the multiple attack penalty and adds to it.
        public void GrappleTarget(PlayerCharacter SpellUser, PlayerCharacter Target, Skirmish Field)
        {
            foreach (GivenUnarmedAttack GivenAttack in SourceSpell.ListUnarmedAttack)
            {
                if (GivenAttack.Rules.Name == GrapplingAttackName)
                {
                    int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(SpellUser, GivenAttack.AttackWeapon);
                    StrikeDegree Degree = AthleticsManeuverRules.Grapple(SpellUser, Target, GivenAttack.AttackWeapon, RandomHelper.Next(20) + 1, Penalty);
                    SpellUser.Combat.CountAttack(Target);
                    Field.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" used ").AddAction("Grapple").AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree)
                        .AddText("."));
                }
            }
        }

        // The creature makes a Strike against itself at the degree given, with the weapon it holds or else its unarmed attack.
        public void StrikeItself(PlayerCharacter Target, StrikeDegree Degree, Skirmish Field)
        {
            if (SelfStrikeWhen.Length == 0 || !FightRoll.ConditionMatches(SelfStrikeWhen, Degree))
            {
                return;
            }

            Weapon Attack = Target.Combat.CurrentWeapon();
            if (Attack == null)
            {
                Attack = Target.Combat.UnarmedAttack;
            }

            Field.Strikes.StartSelfStrike(Target, Attack, RandomHelper.Next(20) + 1);
        }

        // True when the creature has a trait the spell is worse against, as the undead: its save is one degree worse.
        private bool HasWorseSaveTrait(PlayerCharacter Creature)
        {
            foreach (string TraitPath in WorseSaveTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Creature.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // The degree of a spell attack against the creature, one degree worse when the spell's incapacitation does not hold it.
        public StrikeDegree GetAttackDegree(PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (!IsIncapacitating(Creature))
            {
                return Degree;
            }

            return PracticeMath.Worsen(Degree);
        }

        // The creature becomes temporarily immune to the spell when the degree gives the immunity, and so does the spell user when the immunity includes it.
        // It also becomes immune to the conditions of the spell it can't get twice.
        public void GrantImmunity(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            foreach (SpellConditionImmunity ActiveImmunity in ListConditionImmunity)
            {
                if (FightRoll.ConditionMatches(ActiveImmunity.When, Degree) && !Creature.Combat.HasTemporaryImmunity(ActiveImmunity.Key))
                {
                    GrantTemporaryImmunity(Creature, ActiveImmunity.Key, ActiveImmunity.Rounds, ActiveImmunity.Hours);
                }
            }

            if (ImmunityKey.Length == 0 || ImmunityAtSpellEnd || (ImmunityWhen.Length > 0 && !FightRoll.ConditionMatches(ImmunityWhen, Degree)))
            {
                return;
            }

            if (ImmunityIsToSpellUser)
            {
                Spell ImmuneSpell = SourceSpell.CastSpell;
                double OwnImmunityHours = Creature.Combat.GetTreatmentImmunityHours(ImmuneSpell.RelativePath, ImmunityHours);
                GrantTemporaryImmunity(Creature, GetOwnImmunityKey(ImmuneSpell, SpellUser), ImmunityRounds, OwnImmunityHours);
                return;
            }

            GrantTemporaryImmunity(Creature, ImmunityKey, ImmunityRounds, ImmunityHours);
            if (ImmunityIncludesSpellUser && SpellUser != Creature)
            {
                GrantTemporaryImmunity(SpellUser, ImmunityKey, ImmunityRounds, ImmunityHours);
            }
        }

        // The spell user remembers the creature its spell affected, whatever the degree of the check, the save or the attack.
        public void RememberCreature(PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            foreach (SpellCreatureMemory CreatureMemory in ListCreatureMemory)
            {
                CreatureMemory.Remember(SpellUser, Creature);
            }
        }

        // The spell user remembers the creature, and is hidden from it when its check diverted its attention.
        public void NoteCheckedCreature(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            RememberCreature(SpellUser, Creature);
            foreach (SpellMemoryChange MemoryChange in ListMemoryChange)
            {
                MemoryChange.Apply(SpellUser, Creature, Degree);
            }

            if (HidesUserWhen.Length > 0 && FightRoll.ConditionMatches(HidesUserWhen, Degree))
            {
                int AddedTurns = 0;
                if (HidesUserLongerWhen.Length > 0 && FightRoll.ConditionMatches(HidesUserLongerWhen, Degree))
                {
                    AddedTurns = AddedHiddenTurns;
                }

                Fight.Awareness.NoteDiversion(Creature, SpellUser, AddedTurns);
            }
        }

        // The spell user draws the attention of its foes away from an ally, with one check compared to the DC of each.
        public void DivertFoes(PlayerCharacter SpellUser, PlayerCharacter HiddenAlly, Skirmish Fight)
        {
            foreach (PlayerCharacter Foe in Fight.Bodies)
            {
                if (Foe.CurrentHP <= 0 || !Fight.Relations.IsHostile(SpellUser, Foe))
                {
                    continue;
                }

                StrikeDegree Degree = UserCheck.Roll(Foe, Fight, RandomHelper.Next(20) + 1);
                RememberCreature(SpellUser, Foe);
                if (FightRoll.ConditionMatches(DivertsFoesWhen, Degree))
                {
                    Fight.Awareness.NoteDiversion(Foe, HiddenAlly, 0);
                }
            }
        }

        // The damage of the spell counts with that of the Strike that delivered it against the defenses of the creature struck.
        public void CombineWithStrike(PlayerCharacter StruckCreature, Dictionary<string, int> DicStrikeDamageByType)
        {
            CombinedCreature = StruckCreature;
            DicCombinedDamageByType.Clear();
            foreach (KeyValuePair<string, int> StrikeDamage in DicStrikeDamageByType)
            {
                DicCombinedDamageByType.Add(StrikeDamage.Key, StrikeDamage.Value);
            }
        }

        public void StartCooldowns(PlayerCharacter SpellUser)
        {
            foreach (string ReadiedAbility in ListReadiedAbility)
            {
                SpellUser.Combat.EndAbilityCooldown(ReadiedAbility);
            }

            foreach (AbilityCooldown StartedCooldown in ListCooldown)
            {
                StartedCooldown.Start(SpellUser);
            }

            if (SpentSlotRank > 0)
            {
                SpellUser.Combat.SpendSlotOfRank(SpentSlotRank);
            }

            if (DailyUseName.Length > 0)
            {
                SpellUser.Combat.InnateUses.Use(DailyUseName);
            }
        }

        // The creature pays for the state it was in, as one that comes back from a mist it turned into to stay alive.
        public void TakeToll(PlayerCharacter Creature, Skirmish Fight)
        {
            if (AddedWounds > 0)
            {
                Creature.Combat.Wounded = Math.Min(FightRoll.GetMaximumWounded(Creature), Creature.Combat.Wounded + AddedWounds);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" is now wounded ").AddNumber(Creature.Combat.Wounded).AddText("."));
            }

            if (DropsToZeroHitPoints && Creature.CurrentHP > 0)
            {
                Fight.Hurt(Creature, Creature.CurrentHP + Creature.Combat.TempHP, false, null);
            }
        }

        // The move the creature is starting is hindered as the degree says, once the move's reactions are over (OverworldEncounter.HinderMovement).
        public void HinderMovement(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter == null || Creature.CurrentHP <= 0)
            {
                return;
            }

            foreach (SpellMovementHindrance ActiveHindrance in ListMovementHindrance)
            {
                if (FightRoll.ConditionMatches(ActiveHindrance.When, Degree))
                {
                    Encounter.HinderMovement(Creature, ActiveHindrance.Hindrance, SpellUser);
                }
            }
        }

        // At the degree that redirects it, the attack that triggered the reaction spell is resolved against the creature instead of the spell user.
        public void RedirectTargetedAttack(PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (RedirectsAttackWhen.Length > 0 && FightRoll.ConditionMatches(RedirectsAttackWhen, Degree) && Creature.CurrentHP > 0)
            {
                LifeSimCharacterParams.GlobalParams.TargetedAttackContext.UsedReaction.RedirectedTarget = Creature;
            }
        }

        // At the degree that says so, the attacker whose attack triggered the reaction spell rolls that attack twice and keeps the worse result, and takes the backlash
        // of the degree when the attack ends badly, as fate twisted against a blow at a familiar.
        public void HinderTargetedAttack(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            TargetedAttackReaction UsedReaction = LifeSimCharacterParams.GlobalParams.TargetedAttackContext.UsedReaction;
            if (AttackMisfortuneWhen.Length > 0 && FightRoll.ConditionMatches(AttackMisfortuneWhen, Degree))
            {
                UsedReaction.ImposesMisfortune = true;
            }

            foreach (SpellAttackBacklash ActiveBacklash in ListAttackBacklash)
            {
                if (FightRoll.ConditionMatches(ActiveBacklash.When, Degree))
                {
                    UsedReaction.ListBacklash.Add(new AttackBacklash(SpellUser, ActiveBacklash.MaxAttackDegree, ActiveBacklash.Damage));
                }
            }
        }

        // The move the creature is making carries on once it ends, as a wind at its back (OverworldEncounter.PropelMovement).
        public void PropelMovement(PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (PropelledMovementFeet > 0 && Encounter != null && Creature.CurrentHP > 0)
            {
                Encounter.PropelMovement(Creature, PropelledMovementFeet, SpellUser);
            }
        }

        // The spell user's companion of the class flies to the creature and rides on it while the spell lasts (CompanionShelter).
        public void ShelterWithCompanion(PlayerCharacter SpellUser, PlayerCharacter Creature, ActiveSpell LastingSpell)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (ShelteringCompanionClassPath.Length > 0 && Encounter != null && Creature.CurrentHP > 0)
            {
                CompanionShelter.Shelter(Encounter, SpellUser, Creature, LastingSpell, ShelteringCompanionClassPath, ShelteringFlightFeet);
            }
        }

        // The creature gets what the spell does against the damage of the effect that triggered it, kept with that effect's damage reactions: a resistance to the types,
        // or to the one of them the effect deals the most of, precision damage ignored, a part of the damage its user takes instead, and the prevented damage kept
        // in the spell as a charge.
        public void ProtectFromTriggeringDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, ActiveSpell LastingSpell)
        {
            LifeSimDamageContext DamageContext = LifeSimCharacterParams.GlobalParams.DamageContext;
            foreach (SpellDamageProtection ActiveProtection in ListDamageProtection)
            {
                string DamageTypes = ActiveProtection.DamageTypes;
                if (ActiveProtection.ChoosesOneType)
                {
                    DamageTypes = GetMostDamagingType(DamageContext.DicDamageByType, ActiveProtection.DamageTypes);
                }

                DamageProtection Protection = new DamageProtection(Creature, DamageTypes, ActiveProtection.Resistance);
                Protection.IgnoresPrecision = ActiveProtection.IgnoresPrecision;
                Protection.RedirectedDamage = ActiveProtection.RedirectedDamage;
                Protection.RedirectTo = SpellUser;
                if (ActiveProtection.StoresPrevented)
                {
                    Protection.StoringSpell = LastingSpell;
                }

                DamageContext.Reactions.ListProtection.Add(Protection);
            }
        }

        // Among the types listed, the one the effect deals the most damage of: a resistance to it prevents the most. Empty when the effect deals none of them.
        public static string GetMostDamagingType(Dictionary<string, int> DicDamageByType, string ListedTypes)
        {
            string ChosenType = string.Empty;
            int MostDamage = 0;
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                if (ActiveDamage.Value > MostDamage && DamageTypeGroups.CoversAny(ListedTypes, ActiveDamage.Key))
                {
                    ChosenType = ActiveDamage.Key;
                    MostDamage = ActiveDamage.Value;
                }
            }

            return ChosenType;
        }

        // The user of the spell loses Hit Points that nothing reduces, and the creature regains as many.
        public void GiveHitPoints(PlayerCharacter SpellUser, PlayerCharacter Creature, Skirmish Fight)
        {
            foreach (DamageExpression GivenHitPoints in ListGivenHitPoints)
            {
                int Lost = GivenHitPoints.Bonus;
                for (int D = 0; D < GivenHitPoints.Count; D++)
                {
                    Lost += RandomHelper.Next(GivenHitPoints.Faces) + 1;
                }

                Lost = LifeSimCombatOperations.ApplyHurt(SpellUser, Lost);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" gives ").AddNumber(Lost).AddText(" Hit Points."));
                HealingSource Source = new HealingSource(SourceSpell, SourceSpell.CastSpell.ListTraitsRelativePath, SourceSpell.DifficultyClass);
                Fight.Spells.CastHeal(Creature, new CombatLogLine().AddCombatant(SpellUser).AddText(" gives its life to ").AddCombatant(Creature).AddText("."), Lost, Source);
            }
        }

        // The creature gets the spell's resistances for a turn: until the end of the turn in progress, or the start of its own next turn.
        public void GiveTimedResistance(PlayerCharacter Creature, Skirmish Fight)
        {
            foreach (SpellTimedResistance ActiveResistance in ListTimedResistance)
            {
                SpellClock.ClockEnds ClockEnd = SpellClock.ClockEnds.TurnInProgressEnd;
                if (ActiveResistance.EndsAtOwnTurnStart)
                {
                    ClockEnd = SpellClock.ClockEnds.CreatureTurnStart;
                }

                SpellClock ResistanceClock = new SpellClock(ClockEnd, 1, Creature, SourceSpell.SpellUser, Fight);
                Creature.ActiveSpells.AddTimedResistance(new TimedResistance(ActiveResistance.DamageTypes, ActiveResistance.Resistance, ActiveResistance.ExceptMaterial, ResistanceClock));
            }
        }

        // The spell user draws the weapon the spell that granted this one keeps aside, which it no longer keeps.
        // At the degree of its save, the creature can't observe the spell user until the end of its turn.
        public void BlockObservation(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            if (BlocksObservationWhen.Length == 0 || !FightRoll.ConditionMatches(BlocksObservationWhen, Degree))
            {
                return;
            }

            Fight.Awareness.BlockObservation(Fight, Creature, SpellUser);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" can't see ").AddCombatant(SpellUser).AddText(" until the end of its turn."));
        }

        // The spell user flies directly away from the creature that saved, provoking reactions as a move, except from that creature at the degree that says so
        // (EncounterSpellUserFlight).
        public void FlySpellUserAway(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            if (SpellUserFlightFeet <= 0 || Encounter == null || SpellUser.CurrentHP <= 0)
            {
                return;
            }

            bool IgnoresCreatureReactions = FlightIgnoresReactionsWhen.Length > 0 && FightRoll.ConditionMatches(FlightIgnoresReactionsWhen, Degree);
            Fight.StartSequence(new EncounterSpellUserFlight(Encounter, SpellUser, Creature, SpellUserFlightFeet, IgnoresCreatureReactions), SpellUser);
        }

        public void DrawStoredWeapon(PlayerCharacter SpellUser, ActiveSpell GrantingSpell, Skirmish Fight)
        {
            if (!DrawsStoredWeapon || GrantingSpell == null || GrantingSpell.StoredWeapon == null)
            {
                return;
            }

            Weapon DrawnWeapon = GrantingSpell.StoredWeapon;
            GrantingSpell.StoredWeapon = null;
            SpellUser.Combat.Hold(DrawnWeapon);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" draws ").AddAction(DrawnWeapon.Name).AddText(" from its extradimensional space."));
        }

        // The attack that triggered the reaction spell is held back until the spell ends, or taken by a block in the target's place.
        public void HoldBackTriggeringAttack(ActiveSpell LastingSpell)
        {
            TargetedAttackReaction UsedReaction = LifeSimCharacterParams.GlobalParams.TargetedAttackContext.UsedReaction;
            if (LastingSpell.DelaysTriggeringAttack)
            {
                UsedReaction.DelayingSpell = LastingSpell;
            }

            if (TriggeringAttackAbsorber != null)
            {
                UsedReaction.Absorber = TriggeringAttackAbsorber;
            }
        }

        // In an encounter, an immunity of 1 minute or less is counted in rounds; a longer one, or one outside an encounter, in hours of the world.
        public static void GrantTemporaryImmunity(PlayerCharacter Creature, string Key, int Rounds, double Hours)
        {
            if (Creature.Combat.CombatEncounter != null && Rounds > 0 && Rounds <= EncounterImmunityRounds)
            {
                Creature.Combat.StartEncounterImmunity(Key, Rounds);
                return;
            }

            Creature.Combat.SetTemporaryImmunity(Key, Hours + Rounds * HoursPerRound);
        }

        // In an encounter, the spell moves the creature as each of its forced movements on the degree says. The conditions of a movement that stops short follow it.
        public void MoveCreature(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeRoll Roll, StrikeDegree Degree)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter == null || Creature.CurrentHP <= 0)
            {
                return;
            }

            foreach (SpellForcedMovement ActiveMovement in ListForcedMovement)
            {
                // The spell user chooses where a creature goes once every creature saved (AddChosenMovements).
                if (!FightRoll.ConditionMatches(ActiveMovement.When, Degree) || ActiveMovement.IsChosen())
                {
                    continue;
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.SwapWithSpellUser)
                {
                    Encounter.Fight.Spells.SwapPlaces(SpellUser, Creature, SourceSpell);
                    continue;
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.TeleportAtRandom)
                {
                    BlindTeleport.SendAway(Encounter.Fight, Creature, ActiveMovement.DistanceFeet, SourceSpell);
                    continue;
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.TeleportOutOfOtherArea)
                {
                    BlindTeleport.SendOutOfOtherArea(Encounter.Fight, Creature, SourceSpell);
                    continue;
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.TeleportTowardSpellUser)
                {
                    Encounter.Fight.Spells.TeleportToward(Creature, SpellUser, ActiveMovement.DistanceFeet, SourceSpell);
                    continue;
                }

                Vector3 Direction = GetMovementDirection(SpellUser, Creature, ActiveMovement.Direction);
                Direction.Z = 0f;
                int Steps = ActiveMovement.DistanceFeet / 5;
                if (ActiveMovement.Direction == SpellForcedMovement.Directions.AsSpellUserMoved)
                {
                    Steps = Math.Min(Steps, Convert.ToInt32(Direction.Length() / PracticeMath.ToUnits(5f)));
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.TowardSpellUser || ActiveMovement.Direction == SpellForcedMovement.Directions.TowardAreaOrigin
                    || ActiveMovement.Direction == SpellForcedMovement.Directions.IntoLine)
                {
                    // A pull stops where it would pass the spell user, the origin or the line.
                    Steps = Math.Min(Steps, Convert.ToInt32(Math.Floor(Direction.Length() / PracticeMath.ToUnits(5f))));
                }

                Encounter.ForceCombatantMovement(SpellUser, Creature, Direction, Steps, ActiveMovement.DistanceChosen, new SpellMovementStopRule(SpellUser, Roll));
            }
        }

        // The movements whose direction or end the spell user chooses, on the degree of the creature, join what follows the spell.
        public void AddChosenMovements(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeRoll Roll, StrikeDegree Degree, List<EncounterSequence> ListFollowUpSequence)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return;
            }

            foreach (SpellForcedMovement ActiveMovement in ListForcedMovement)
            {
                if (!ActiveMovement.IsChosen() || !FightRoll.ConditionMatches(ActiveMovement.When, Degree))
                {
                    continue;
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.TeleportChosenBySpellUser)
                {
                    ListFollowUpSequence.Add(new EncounterChosenTeleport(Encounter, SpellUser, Creature, ActiveMovement.DistanceFeet, SourceSpell));
                    continue;
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.TossChosenBySpellUser)
                {
                    ListFollowUpSequence.Add(new EncounterChosenToss(Encounter, SpellUser, Creature, ActiveMovement.DistanceFeet, OffersStrikeAfterToss));
                    continue;
                }

                if (ActiveMovement.IsReposition())
                {
                    bool GoesThroughSpellUser = ActiveMovement.Direction == SpellForcedMovement.Directions.RepositionedThroughSpellUser;
                    ListFollowUpSequence.Add(new EncounterChosenReposition(Encounter, SpellUser, Creature, ActiveMovement.DistanceFeet, GoesThroughSpellUser));
                    continue;
                }

                ListFollowUpSequence.Add(new EncounterChosenMovement(Encounter, SpellUser, Creature, ActiveMovement.DistanceFeet, new SpellMovementStopRule(SpellUser, Roll)));
            }
        }

        // The creature is afflicted with each affliction of the degree, at its stage, against the spell's DC.
        public void AfflictCreature(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            foreach (SpellAfflictionGrant AppliedGrant in ListAffliction)
            {
                if (!FightRoll.ConditionMatches(AppliedGrant.When, Degree) || Creature.CurrentHP <= 0)
                {
                    continue;
                }

                Affliction GrantedAffliction = LifeSimCharacterParams.DicAfflictionByPath[AppliedGrant.AfflictionPath];
                int IncapacitationRank = 0;
                if (GrantedAffliction.Incapacitation)
                {
                    IncapacitationRank = AppliedGrant.CastRank;
                }

                Creature.Afflictions.Afflict(GrantedAffliction, AppliedGrant.Stage, AppliedGrant.DifficultyClass, IncapacitationRank, true, SpellUser, Fight);
                if (SourceSpell.HoldsAffliction)
                {
                    Creature.Afflictions.TieToSpell(GrantedAffliction, SourceSpell);
                }
            }
        }

        // The spell user gains the temporary Hit Points of every creature the spell reached, added together.
        public void GiveHitPointsPerCreature(PlayerCharacter SpellUser, List<PlayerCharacter> ListReachedCreature, Skirmish Fight)
        {
            if (HitPointsPerCreature == null)
            {
                return;
            }

            int Total = 0;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (!CharacterActiveSpells.HasOneTrait(ReachedCreature, HitPointsExcludedTraitPaths))
                {
                    Total += FightRoll.PacketAmount(HitPointsPerCreature, 0, false);
                }
            }

            if (Total > 0)
            {
                SpellUser.Combat.GainTemporaryHitPoints(Total, false);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" gains ").AddNumber(Total).AddText(" temporary Hit Points."));
            }
        }

        // The zones of the spell grow by a step when a creature gets the degree, as a cloud of rust fed by metal.
        public void GrowZones(StrikeDegree Degree)
        {
            if (ZoneGrowthWhen.Length > 0 && FightRoll.ConditionMatches(ZoneGrowthWhen, Degree))
            {
                foreach (SpellZone GrowingZone in SourceSpell.ListZone)
                {
                    GrowingZone.GrowBy(ZoneGrowthFeet, ZoneGrowthMaximumFeet);
                }
            }
        }

        // The spell user gains the temporary Hit Points of the degree the creature got, the most of them when several apply.
        // DicDamageTakenByType: the damage the target took by type, for Hit Points that count only some types.
        public void GiveSpellUserHitPoints(PlayerCharacter SpellUser, PlayerCharacter Target, StrikeDegree Degree, int HitPointsLost, Dictionary<string, int> DicDamageTakenByType, Skirmish Fight)
        {
            foreach (SpellUserHitPointsGrant AppliedGrant in ListSpellUserHitPoints)
            {
                if (!FightRoll.ConditionMatches(AppliedGrant.When, Degree) || (AppliedGrant.OnlyWhenTargetDies && !Target.Combat.Dead))
                {
                    continue;
                }

                int Amount = AppliedGrant.GetCountedLoss(HitPointsLost, DicDamageTakenByType) / Math.Max(1, AppliedGrant.LostHitPointsDivisor);
                if (!AppliedGrant.FromHitPointsLost)
                {
                    Amount = FightRoll.PacketAmount(AppliedGrant.Amount, 0, false);
                }

                if (Amount > 0 && AppliedGrant.IsTemporary)
                {
                    SpellUser.Combat.GainTemporaryHitPoints(Amount, AppliedGrant.ExpiresAtTurnStart);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" gains ").AddNumber(Amount).AddText(" temporary Hit Points."));
                }
                else if (Amount > 0)
                {
                    int HitPointsBefore = SpellUser.CurrentHP;
                    HealingSource Source = new HealingSource(SourceSpell, SourceSpell.CastSpell.ListTraitsRelativePath, SourceSpell.DifficultyClass);
                    SpellUser.CurrentHP = Math.Min(SpellUser.MaxHP, SpellUser.CurrentHP + HealingRules.GetRestoredHitPoints(Fight, SpellUser, Amount, Source));
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" regains ").AddNumber(SpellUser.CurrentHP - HitPointsBefore).AddText(" Hit Points."));
                }
            }
        }

        // The conditions the spell raises on the degree go up by their increase, never above their maximum; a creature without one gains it at the increase.
        // On the degree of its save, the creature is caged by each barrier the spell raises around it, which its spell keeps. On a degree that says so, the spell
        // ends at the start of its user's next turn.
        public void RaiseBarriers(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            foreach (SpellBarrierRaise ActiveRaise in ListBarrierRaise)
            {
                if (!FightRoll.ConditionMatches(ActiveRaise.When, Degree))
                {
                    continue;
                }

                ActiveRaise.LastingSpell.ListBarrier.Add(new SpellBarrier(ActiveRaise.LastingSpell, ActiveRaise.Form, Creature, ActiveRaise.GetSectionHitPoints()));
                if (ActiveRaise.EndsAtSpellUserTurnStart)
                {
                    ActiveRaise.LastingSpell.RoundsLeft = System.Math.Min(ActiveRaise.LastingSpell.RoundsLeft, 1);
                }

                Fight.ReportOutcome(new CombatLogLine().AddAction(ActiveRaise.LastingSpell.CastSpell.Name).AddText(" closes around ").AddCombatant(Creature).AddText("."));
            }
        }

        public void IncreaseConditions(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            foreach (SpellConditionIncrease ActiveIncrease in ListConditionIncrease)
            {
                if (!FightRoll.ConditionMatches(ActiveIncrease.When, Degree))
                {
                    continue;
                }

                if (ActiveIncrease.Increase < 0)
                {
                    LowerCondition(Creature, ActiveIncrease, Fight);
                    continue;
                }

                ActiveCondition HeldCondition = Creature.Combat.FindCondition(ActiveIncrease.ConditionName);
                if (HeldCondition == null)
                {
                    RollCondition GainedCondition = new RollCondition();
                    GainedCondition.Name = ActiveIncrease.ConditionName;
                    GainedCondition.Value = Math.Min(ActiveIncrease.Maximum, ActiveIncrease.Increase);
                    Creature.Combat.TakeCondition(GainedCondition, SpellUser);
                    HeldCondition = Creature.Combat.FindCondition(ActiveIncrease.ConditionName);
                }
                else
                {
                    HeldCondition.Value = Math.Min(ActiveIncrease.Maximum, HeldCondition.Value + ActiveIncrease.Increase);
                }

                // A creature immune to the condition doesn't gain it.
                if (HeldCondition != null)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText("'s ").AddCondition(ActiveIncrease.ConditionName.ToLowerInvariant()).AddText(" rises to ")
                        .AddNumber(HeldCondition.Value).AddText("."));
                }
            }
        }

        // A condition the spell lowers ends once its value would be 0, as fear that confidence chases.
        private static void LowerCondition(PlayerCharacter Creature, SpellConditionIncrease Decrease, Skirmish Fight)
        {
            ActiveCondition HeldCondition = Creature.Combat.FindCondition(Decrease.ConditionName);
            if (HeldCondition == null)
            {
                return;
            }

            HeldCondition.Value += Decrease.Increase;
            if (HeldCondition.Value <= 0)
            {
                Creature.Combat.RemoveCondition(Decrease.ConditionName);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" is no longer ").AddCondition(Decrease.ConditionName.ToLowerInvariant()).AddText("."));
                return;
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText("'s ").AddCondition(Decrease.ConditionName.ToLowerInvariant()).AddText(" falls to ")
                .AddNumber(HeldCondition.Value).AddText("."));
        }

        // The way the creature moves, as long as the distance to the spell user or the origin of the area for a pull. Without an area, the spell user stands for its origin.
        // It is measured in the frame of the creature's chunk, where it moves.
        private Vector3 GetMovementDirection(PlayerCharacter SpellUser, PlayerCharacter Creature, SpellForcedMovement.Directions Direction)
        {
            Vector3 SpellUserPosition = CombatFrame.PositionSeenBy(Creature, SpellUser);
            Vector3 Origin = SpellUserPosition;
            if (MovementArea != null)
            {
                Origin = MovementArea.InFrame(CombatFrame.FrameOf(Creature)).GetPieceAt(Creature.Position).Origin;
            }

            switch (Direction)
            {
                case SpellForcedMovement.Directions.TowardSpellUser:
                    return SpellUserPosition - Creature.Position;

                case SpellForcedMovement.Directions.AwayFromAreaOrigin:
                    // One that stands in the very middle goes away from the spell user.
                    if (Vector3.Distance(Creature.Position, Origin) < PracticeMath.ToUnits(1f))
                    {
                        return Creature.Position - SpellUserPosition;
                    }

                    return Creature.Position - Origin;

                case SpellForcedMovement.Directions.TowardAreaOrigin:
                    return Origin - Creature.Position;

                case SpellForcedMovement.Directions.AlongArea:
                    if (MovementArea != null && (MovementArea.Shape == SpellDamageArea.Shapes.Line || MovementArea.Shape == SpellDamageArea.Shapes.Cone))
                    {
                        return MovementArea.Direction;
                    }

                    return Creature.Position - SpellUserPosition;

                case SpellForcedMovement.Directions.AsSpellUserMoved:
                    return SpellUser.Position - SourceSpell.UserPlaceAtCast.GetPointFor(SpellUser);

                case SpellForcedMovement.Directions.IntoLine:
                    if (MovementArea == null)
                    {
                        return Vector3.Zero;
                    }

                    Vector3 FromOrigin = Creature.Position - Origin;
                    FromOrigin.Z = 0f;
                    return MovementArea.Direction * Vector3.Dot(FromOrigin, MovementArea.Direction) - FromOrigin;

                default:
                    return Creature.Position - SpellUserPosition;
            }
        }

        // The damage of the spell ignores that much of the resistance to the type: the most counts.
        public void LowerResistance(string DamageType, int Amount)
        {
            int LoweredAmount;
            if (!DicLoweredResistanceByType.TryGetValue(DamageType, out LoweredAmount) || Amount > LoweredAmount)
            {
                DicLoweredResistanceByType[DamageType] = Amount;
            }
        }

        // The rules as the spell was cast, kept by its roll: the context of the cast is reused by the next one.
        public SpellOutcomeRules Copy()
        {
            SpellOutcomeRules CopyRules = new SpellOutcomeRules();
            CopyRules.HasIncapacitation = HasIncapacitation;
            CopyRules.IncapacitationRank = IncapacitationRank;
            CopyRules.CastRank = CastRank;
            CopyRules.SpentSlotRank = SpentSlotRank;
            CopyRules.CastingSpell = CastingSpell;
            CopyRules.ImmunityKey = ImmunityKey;
            CopyRules.ImmunityWhen = ImmunityWhen;
            CopyRules.ImmunityRounds = ImmunityRounds;
            CopyRules.ImmunityAtSpellEnd = ImmunityAtSpellEnd;
            CopyRules.ImmunityHours = ImmunityHours;
            CopyRules.ImmunityIncludesSpellUser = ImmunityIncludesSpellUser;
            CopyRules.ImmunityIsToSpellUser = ImmunityIsToSpellUser;
            CopyRules.WillingCreaturesFail = WillingCreaturesFail;
            CopyRules.RedirectsAttackWhen = RedirectsAttackWhen;
            CopyRules.DailyUseName = DailyUseName;
            CopyRules.AddedWounds = AddedWounds;
            CopyRules.DropsToZeroHitPoints = DropsToZeroHitPoints;
            CopyRules.AttackAgainstSave = AttackAgainstSave;
            CopyRules.SourceSpell = SourceSpell;
            CopyRules.ActsByItself = ActsByItself;
            CopyRules.OffersStrikeAfterToss = OffersStrikeAfterToss;
            CopyRules.LastingEffectWhen = LastingEffectWhen;
            CopyRules.EndsForCreatureWhen = EndsForCreatureWhen;
            CopyRules.EndsSpellWhen = EndsSpellWhen;
            CopyRules.BarsZonesWhen = BarsZonesWhen;
            CopyRules.HoldsInZonesWhen = HoldsInZonesWhen;
            CopyRules.RepelsBarredCreature = RepelsBarredCreature;
            CopyRules.ListConditionImmunity.AddRange(ListConditionImmunity);
            CopyRules.ListCooldown.AddRange(ListCooldown);
            CopyRules.ListReadiedAbility.AddRange(ListReadiedAbility);
            CopyRules.CombinedCreature = CombinedCreature;
            foreach (KeyValuePair<string, int> CombinedDamage in DicCombinedDamageByType)
            {
                CopyRules.DicCombinedDamageByType.Add(CombinedDamage.Key, CombinedDamage.Value);
            }

            CopyRules.AlternativeSaveSkill = AlternativeSaveSkill;
            CopyRules.ReplacesSaveWithSkill = ReplacesSaveWithSkill;
            CopyRules.AttacksInMelee = AttacksInMelee;
            CopyRules.HalvesDamageOnFailedAttack = HalvesDamageOnFailedAttack;
            CopyRules.IgnoredHardness = IgnoredHardness;
            CopyRules.Stabilizes = Stabilizes;
            CopyRules.EscapesBindings = EscapesBindings;
            CopyRules.ListMovementHindrance.AddRange(ListMovementHindrance);
            CopyRules.AttackMisfortuneWhen = AttackMisfortuneWhen;
            CopyRules.ListAttackBacklash.AddRange(ListAttackBacklash);
            CopyRules.PropelledMovementFeet = PropelledMovementFeet;
            CopyRules.ShelteringCompanionClassPath = ShelteringCompanionClassPath;
            CopyRules.ShelteringFlightFeet = ShelteringFlightFeet;
            CopyRules.ListDamageProtection.AddRange(ListDamageProtection);
            CopyRules.ListTimedResistance.AddRange(ListTimedResistance);
            CopyRules.ListPersistentRecovery.AddRange(ListPersistentRecovery);
            CopyRules.ListAfflictionChange.AddRange(ListAfflictionChange);
            CopyRules.DrawnAfflictionTypes = DrawnAfflictionTypes;
            CopyRules.SaveCircumstancePenalty = SaveCircumstancePenalty;
            CopyRules.SaveStatusPenalty = SaveStatusPenalty;
            CopyRules.SaveDegreeChange = SaveDegreeChange;
            CopyRules.CriticalFailureTakesFullDamage = CriticalFailureTakesFullDamage;
            CopyRules.SustainsSpell = SustainsSpell;
            CopyRules.ZoneGrowthWhen = ZoneGrowthWhen;
            CopyRules.ZoneGrowthFeet = ZoneGrowthFeet;
            CopyRules.ZoneGrowthMaximumFeet = ZoneGrowthMaximumFeet;
            CopyRules.HitPointsPerCreature = HitPointsPerCreature;
            CopyRules.HitPointsExcludedTraitPaths = HitPointsExcludedTraitPaths;
            CopyRules.TriggeringAttackAbsorber = TriggeringAttackAbsorber;
            CopyRules.DisarmsIntoSpell = DisarmsIntoSpell;
            CopyRules.UsesGrantedSpellAtOnce = UsesGrantedSpellAtOnce;
            CopyRules.DrawsStoredWeapon = DrawsStoredWeapon;
            CopyRules.SpellUserFlightFeet = SpellUserFlightFeet;
            CopyRules.FlightIgnoresReactionsWhen = FlightIgnoresReactionsWhen;
            CopyRules.BlocksObservationWhen = BlocksObservationWhen;
            CopyRules.WorseSaveTraitPaths = WorseSaveTraitPaths;
            CopyRules.WorsensSaveAfterCriticalStrike = WorsensSaveAfterCriticalStrike;
            CopyRules.FollowsCriticalStrike = FollowsCriticalStrike;
            CopyRules.SelfStrikeWhen = SelfStrikeWhen;
            CopyRules.DischargedDamageType = DischargedDamageType;
            CopyRules.KillsWhen = KillsWhen;
            CopyRules.BanishesWhen = BanishesWhen;
            CopyRules.DropsWeaponsWhen = DropsWeaponsWhen;
            CopyRules.DropsOneWeapon = DropsOneWeapon;
            CopyRules.LoosensGripWhen = LoosensGripWhen;
            CopyRules.SaveCircumstanceBonus = SaveCircumstanceBonus;
            CopyRules.GoesOnWithResult = GoesOnWithResult;
            CopyRules.GrantingSpell = GrantingSpell;
            CopyRules.EndsGrantingSpellWhen = EndsGrantingSpellWhen;
            CopyRules.GrapplingAttackName = GrapplingAttackName;
            CopyRules.ListForcedMovement.AddRange(ListForcedMovement);
            CopyRules.ListBreathTheft.AddRange(ListBreathTheft);
            CopyRules.ListLeash.AddRange(ListLeash);
            CopyRules.ListHurtShare.AddRange(ListHurtShare);
            CopyRules.ListAffliction.AddRange(ListAffliction);
            CopyRules.ListZonePlacement.AddRange(ListZonePlacement);
            CopyRules.ListZoneChange.AddRange(ListZoneChange);
            CopyRules.ListFall.AddRange(ListFall);
            CopyRules.GroundsWhen = GroundsWhen;
            CopyRules.GroundsGently = GroundsGently;
            CopyRules.ListDamageMaterial.AddRange(ListDamageMaterial);
            CopyRules.CircumstanceArmorReduction = CircumstanceArmorReduction;
            CopyRules.TargetIsOffGuard = TargetIsOffGuard;
            CopyRules.ListSpellUserDamage.AddRange(ListSpellUserDamage);
            CopyRules.KillsAtZeroHitPoints = KillsAtZeroHitPoints;
            CopyRules.StopsAtCriticalSuccess = StopsAtCriticalSuccess;
            CopyRules.HungerRelief = HungerRelief;
            CopyRules.ListNeedRelief.AddRange(ListNeedRelief);
            CopyRules.Hospitality = Hospitality;
            CopyRules.Words = Words;
            CopyRules.LightsFires = LightsFires;
            CopyRules.SnuffsFires = SnuffsFires;
            CopyRules.ListDeed.AddRange(ListDeed);
            CopyRules.RestNights = RestNights;
            CopyRules.RestHitPointsMultiplier = RestHitPointsMultiplier;
            CopyRules.SharesInitiativeRoll = SharesInitiativeRoll;
            CopyRules.SavePenaltyTraitPaths = SavePenaltyTraitPaths;
            CopyRules.SavePenalty = SavePenalty;
            CopyRules.ListSpellUserHitPoints.AddRange(ListSpellUserHitPoints);
            CopyRules.ListConditionIncrease.AddRange(ListConditionIncrease);
            CopyRules.ListSplash.AddRange(ListSplash);
            CopyRules.ListAttackSave.AddRange(ListAttackSave);
            CopyRules.ListBarrierRaise.AddRange(ListBarrierRaise);
            CopyRules.TimedOutcome.AddRules(TimedOutcome);
            CopyRules.ListResultDuration.AddRange(ListResultDuration);
            CopyRules.ExtendsSpellWhen = ExtendsSpellWhen;
            CopyRules.MaximumRoundsLeft = MaximumRoundsLeft;
            CopyRules.WastesActionWhen = WastesActionWhen;
            CopyRules.WastedAction = WastedAction;
            CopyRules.ActionsToAvoidSave = ActionsToAvoidSave;
            CopyRules.WeaponFall = WeaponFall;
            CopyRules.FallenWeaponFeet = FallenWeaponFeet;
            CopyRules.SparesDefenderWhen = SparesDefenderWhen;
            CopyRules.SparedSave = SparedSave;
            CopyRules.RaisesSaveWhen = RaisesSaveWhen;
            CopyRules.ShapesNextSpell = ShapesNextSpell;
            CopyRules.NextSpellQuickening = NextSpellQuickening;
            CopyRules.NeedsResult = NeedsResult;
            CopyRules.SwitchesViewpoint = SwitchesViewpoint;
            CopyRules.Duplication = Duplication;
            CopyRules.Companion = Companion;
            CopyRules.AddedDamageRanks = AddedDamageRanks;
            CopyRules.CastRankResistanceTypes = CastRankResistanceTypes;
            CopyRules.ShapingCheck = ShapingCheck;
            CopyRules.WaitingActionPath = WaitingActionPath;
            CopyRules.ReleasesWaitingCast = ReleasesWaitingCast;
            CopyRules.NextSpellRankChange = NextSpellRankChange;
            CopyRules.KeepsSpellSlot = KeepsSpellSlot;
            CopyRules.RecoversSpellSlot = RecoversSpellSlot;
            CopyRules.GrantedFreeSustains = GrantedFreeSustains;
            CopyRules.UserFocusChange = UserFocusChange;
            CopyRules.TargetFocusChange = TargetFocusChange;
            CopyRules.SparesSpellUser = SparesSpellUser;
            CopyRules.SparedCreatureCount = SparedCreatureCount;
            CopyRules.ListGivenHitPoints.AddRange(ListGivenHitPoints);
            foreach (KeyValuePair<string, int> LoweredResistance in DicLoweredResistanceByType)
            {
                CopyRules.DicLoweredResistanceByType[LoweredResistance.Key] = LoweredResistance.Value;
            }

            CopyRules.RaisedSaveBonus = RaisedSaveBonus;
            CopyRules.RaisingReaction = RaisingReaction;
            CopyRules.ListSaveAid.AddRange(ListSaveAid);
            CopyRules.GivesAfterHurt = GivesAfterHurt;
            CopyRules.UserCheck = UserCheck;
            CopyRules.Treatment.AddRules(Treatment);
            CopyRules.ListCreatureMemory.AddRange(ListCreatureMemory);
            CopyRules.ListMemoryChange.AddRange(ListMemoryChange);
            CopyRules.HidesUserWhen = HidesUserWhen;
            CopyRules.HidesUserLongerWhen = HidesUserLongerWhen;
            CopyRules.AddedHiddenTurns = AddedHiddenTurns;
            CopyRules.DivertsFoesWhen = DivertsFoesWhen;
            CopyRules.Origin = Origin;
            CopyRules.Area = Area;
            CopyRules.DealsAreaDamage = DealsAreaDamage;
            CopyRules.MovementArea = MovementArea;
            return CopyRules;
        }
    }
}
