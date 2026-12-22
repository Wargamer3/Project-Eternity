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
        // A creature that isn't hostile to the spell user fails its save without rolling, as one that agrees to swap places.
        public bool WillingCreaturesFail;
        // The degree at which the attack that triggered the reaction spell is resolved against the target instead of the spell user, as a swap that puts the target
        // in its way. Empty for none.
        public string RedirectsAttackWhen;
        // The lasting spell of the cast these rules belong to.
        public ActiveSpell SourceSpell;
        // The degree of the result at which the creature gets what the spell gives while it lasts, as a penalty only the enemies that failed their save take.
        // Empty for every creature the spell affects.
        public string LastingEffectWhen;
        // The degree of the result at which the spell ends for the creature, as a haunting it shakes off. Empty for none.
        public string EndsForCreatureWhen;
        // The skill the creature can check instead of its save when its modifier is higher, as Acrobatics to keep its balance on grease. Empty for none.
        public string AlternativeSaveSkill;
        // The spell attack is a melee attack whatever the range of the spell, as that of a shadow beside its target.
        public bool AttacksInMelee;
        // A spell attack that fails, but not critically, deals half its damage.
        public bool HalvesDamageOnFailedAttack;
        // The Hardness the spell's damage ignores when the target has no more than it. 0 for none.
        public int IgnoredHardness;
        // A dying creature the spell reaches stops dying, and stays unconscious at 0 Hit Points.
        public bool Stabilizes;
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
        // The degree of the save at which the creature makes a Strike against itself, such as a cry that drives the creatures it confuses to lash out. Empty for none.
        public string SelfStrikeWhen;
        public List<SpellForcedMovement> ListForcedMovement;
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
        // A creature the spell brings to 0 Hit Points dies, as a death effect.
        public bool KillsAtZeroHitPoints;
        // The hunger the spell takes from the creature, as a full meal of conjured food. 0 for none.
        public int HungerRelief;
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
        // The barriers the spell raises around a creature on the degree of its save, as a cage.
        public List<SpellBarrierRaise> ListBarrierRaise;
        // The area the spell was cast in, whose origin and direction a forced movement can follow. Null for a spell without an area.
        public SpellDamageArea Area;

        public SpellOutcomeRules()
        {
            ImmunityKey = string.Empty;
            ImmunityWhen = string.Empty;
            RedirectsAttackWhen = string.Empty;
            AttackAgainstSave = string.Empty;
            LastingEffectWhen = string.Empty;
            EndsForCreatureWhen = string.Empty;
            AlternativeSaveSkill = string.Empty;
            AttackMisfortuneWhen = string.Empty;
            ShelteringCompanionClassPath = string.Empty;
            WorseSaveTraitPaths = string.Empty;
            SelfStrikeWhen = string.Empty;
            ListForcedMovement = new List<SpellForcedMovement>();
            ListHurtShare = new List<SpellHurtShare>();
            ListMovementHindrance = new List<SpellMovementHindrance>();
            ListAttackBacklash = new List<SpellAttackBacklash>();
            ListDamageProtection = new List<SpellDamageProtection>();
            ListTimedResistance = new List<SpellTimedResistance>();
            ListZonePlacement = new List<SpellZonePlacement>();
            ListZoneChange = new List<SpellZoneCreatureChange>();
            ListFall = new List<SpellFall>();
            GroundsWhen = string.Empty;
            ListDamageMaterial = new List<string>();
            SavePenaltyTraitPaths = string.Empty;
            ListAffliction = new List<SpellAfflictionGrant>();
            ListSpellUserHitPoints = new List<SpellUserHitPointsGrant>();
            ListConditionIncrease = new List<SpellConditionIncrease>();
            ListBarrierRaise = new List<SpellBarrierRaise>();
        }

        public void Clear()
        {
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
            WillingCreaturesFail = false;
            RedirectsAttackWhen = string.Empty;
            AttackAgainstSave = string.Empty;
            SourceSpell = null;
            LastingEffectWhen = string.Empty;
            EndsForCreatureWhen = string.Empty;
            AlternativeSaveSkill = string.Empty;
            AttacksInMelee = false;
            HalvesDamageOnFailedAttack = false;
            IgnoredHardness = 0;
            Stabilizes = false;
            AttackMisfortuneWhen = string.Empty;
            ListAttackBacklash.Clear();
            PropelledMovementFeet = 0;
            ShelteringCompanionClassPath = string.Empty;
            ShelteringFlightFeet = 0;
            ListDamageProtection.Clear();
            ListTimedResistance.Clear();
            TriggeringAttackAbsorber = null;
            DisarmsIntoSpell = false;
            UsesGrantedSpellAtOnce = false;
            DrawsStoredWeapon = false;
            SpellUserFlightFeet = 0;
            FlightIgnoresReactionsWhen = string.Empty;
            BlocksObservationWhen = string.Empty;
            WorseSaveTraitPaths = string.Empty;
            SelfStrikeWhen = string.Empty;
            ListForcedMovement.Clear();
            ListHurtShare.Clear();
            ListMovementHindrance.Clear();
            ListZonePlacement.Clear();
            ListZoneChange.Clear();
            ListFall.Clear();
            GroundsWhen = string.Empty;
            GroundsGently = false;
            ListDamageMaterial.Clear();
            CircumstanceArmorReduction = 0;
            KillsAtZeroHitPoints = false;
            HungerRelief = 0;
            SavePenaltyTraitPaths = string.Empty;
            SavePenalty = 0;
            ListAffliction.Clear();
            ListSpellUserHitPoints.Clear();
            ListConditionIncrease.Clear();
            ListBarrierRaise.Clear();
            Area = null;
        }

        // The key of the temporary immunity to a spell, whoever casts it.
        public static string GetImmunityKey(Spell ImmuneSpell)
        {
            return "Spell:" + ImmuneSpell.RelativePath;
        }

        public bool IsIncapacitating(PlayerCharacter Creature)
        {
            return HasIncapacitation && Creature.Level > IncapacitationRank * 2;
        }

        // True when the result against a creature does something beside damage and conditions, such as a fall or a push: the spell rolls for it.
        public bool ActsOnResult()
        {
            return ListForcedMovement.Count > 0 || ListAffliction.Count > 0 || ListSpellUserHitPoints.Count > 0 || ListConditionIncrease.Count > 0 || ListFall.Count > 0 || GroundsWhen.Length > 0
                || ListZonePlacement.Count > 0 || SelfStrikeWhen.Length > 0 || ListMovementHindrance.Count > 0 || RedirectsAttackWhen.Length > 0 || AttackMisfortuneWhen.Length > 0
                || ListAttackBacklash.Count > 0 || ListHurtShare.Count > 0 || ListBarrierRaise.Count > 0 || LastingEffectWhen.Length > 0 || EndsForCreatureWhen.Length > 0
                || ListZoneChange.Count > 0;
        }

        // The creature gets what the spell gives while it lasts, when the degree of its result says so.
        public void GiveLastingEffect(PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            if (LastingEffectWhen.Length > 0 && Creature.CurrentHP > 0 && FightRoll.ConditionMatches(LastingEffectWhen, Degree))
            {
                SourceSpell.SpellUser.ActiveSpells.GiveLastingEffect(SourceSpell, Creature, Fight);
            }
        }

        public void EndForCreature(PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (EndsForCreatureWhen.Length > 0 && FightRoll.ConditionMatches(EndsForCreatureWhen, Degree) && SourceSpell.ListAffected.Contains(Creature))
            {
                SourceSpell.SpellUser.ActiveSpells.EndForCreature(SourceSpell, Creature);
            }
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
        }

        public void Stabilize(PlayerCharacter Creature, Skirmish Fight)
        {
            if (Stabilizes && Creature.Combat.DyingValue > 0)
            {
                FightRoll.RecoverFromDying(Creature);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" stabilizes."));
            }
        }

        // How much higher the creature's modifier with the alternative skill is than its modifier to the save, its bonuses to the save included. 0 when it isn't.
        public int GetAlternativeSkillBonus(PlayerCharacter Creature, string Save)
        {
            if (AlternativeSaveSkill.Length == 0)
            {
                return 0;
            }

            int SkillModifier = Creature.Combat.GetSkillCheckModifier(AlternativeSaveSkill) - Creature.Combat.CircumstancePenalty(AlternativeSaveSkill);
            return Math.Max(0, SkillModifier + 10 - SaveDifficulty.GetDC(Creature, Save));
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

        // The creature gets the nourishment of a meal: its hunger goes down, and it recovers as after eating.
        public void Nourish(PlayerCharacter Creature)
        {
            if (HungerRelief <= 0)
            {
                return;
            }

            Creature.Hunger = Math.Max(0, Creature.Hunger - HungerRelief);
            Creature.HealthRecovery.RecoverFromMeal();
        }

        // The circumstance penalty to the creature's save against the spell for its traits.
        public int GetSavePenalty(PlayerCharacter Creature)
        {
            foreach (string TraitPath in SavePenaltyTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Creature.HasCreatureTrait(TraitPath))
                {
                    return SavePenalty;
                }
            }

            return 0;
        }

        // A fall at a degree that already has one adds its distance to it, as the extra distance of a heightened version.
        public void AddFall(string When, int FallFeet, FallArrest Arrest)
        {
            foreach (SpellFall ExistingFall in ListFall)
            {
                if (ExistingFall.When == When)
                {
                    ExistingFall.FallFeet += FallFeet;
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
                    ZonePlacement.PlacedZone.AddCreaturesInside(Field);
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
        public bool HasWorseSaveTrait(PlayerCharacter Creature)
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
        public void GrantImmunity(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (ImmunityKey.Length == 0 || ImmunityAtSpellEnd || (ImmunityWhen.Length > 0 && !FightRoll.ConditionMatches(ImmunityWhen, Degree)))
            {
                return;
            }

            GrantTemporaryImmunity(Creature, ImmunityKey, ImmunityRounds, ImmunityHours);
            if (ImmunityIncludesSpellUser && SpellUser != Creature)
            {
                GrantTemporaryImmunity(SpellUser, ImmunityKey, ImmunityRounds, ImmunityHours);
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

        // The creature gets the spell's resistances for a turn: until the end of the turn in progress, or the start of its own next turn.
        public void GiveTimedResistance(PlayerCharacter Creature, Skirmish Fight)
        {
            foreach (SpellTimedResistance ActiveResistance in ListTimedResistance)
            {
                PlayerCharacter EndTurnCreature = Fight.Acting;
                if (ActiveResistance.EndsAtOwnTurnStart)
                {
                    EndTurnCreature = Creature;
                }

                Creature.ActiveSpells.AddTimedResistance(new TimedResistance(ActiveResistance.DamageTypes, ActiveResistance.Resistance, ActiveResistance.ExceptMaterial, EndTurnCreature,
                    ActiveResistance.EndsAtOwnTurnStart));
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
                if (!FightRoll.ConditionMatches(ActiveMovement.When, Degree))
                {
                    continue;
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.SwapWithSpellUser)
                {
                    Encounter.Fight.Spells.SwapPlaces(SpellUser, Creature);
                    continue;
                }

                if (ActiveMovement.Direction == SpellForcedMovement.Directions.TeleportTowardSpellUser)
                {
                    Encounter.Fight.Spells.TeleportToward(Creature, SpellUser, ActiveMovement.DistanceFeet);
                    continue;
                }

                Vector3 Direction = GetMovementDirection(SpellUser, Creature, ActiveMovement.Direction);
                Direction.Z = 0f;
                int Steps = ActiveMovement.DistanceFeet / 5;
                if (ActiveMovement.Direction == SpellForcedMovement.Directions.TowardSpellUser || ActiveMovement.Direction == SpellForcedMovement.Directions.TowardAreaOrigin)
                {
                    // A pull stops where it would pass the spell user or the origin.
                    Steps = Math.Min(Steps, Convert.ToInt32(Math.Floor(Direction.Length() / PracticeMath.ToUnits(5f))));
                }

                Encounter.ForceCombatantMovement(SpellUser, Creature, Direction, Steps, ActiveMovement.DistanceChosen, new SpellMovementStopRule(SpellUser, Roll));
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
                    SpellUser.CurrentHP = Math.Min(SpellUser.MaxHP, SpellUser.CurrentHP + Amount);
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

                ActiveCondition HeldCondition = Creature.Combat.FindCondition(ActiveIncrease.ConditionName);
                if (HeldCondition == null)
                {
                    RollCondition GainedCondition = new RollCondition();
                    GainedCondition.Name = ActiveIncrease.ConditionName;
                    GainedCondition.Value = Math.Min(ActiveIncrease.Maximum, ActiveIncrease.Increase);
                    Creature.Combat.TakeCondition(GainedCondition, SpellUser);
                }
                else
                {
                    HeldCondition.Value = Math.Min(ActiveIncrease.Maximum, HeldCondition.Value + ActiveIncrease.Increase);
                }

                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText("'s ").AddCondition(ActiveIncrease.ConditionName.ToLowerInvariant()).AddText(" rises to ")
                    .AddNumber(Creature.Combat.FindCondition(ActiveIncrease.ConditionName).Value).AddText("."));
            }
        }

        // The way the creature moves, as long as the distance to the spell user or the origin of the area for a pull. Without an area, the spell user stands for its origin.
        // It is measured in the frame of the creature's chunk, where it moves.
        private Vector3 GetMovementDirection(PlayerCharacter SpellUser, PlayerCharacter Creature, SpellForcedMovement.Directions Direction)
        {
            Vector3 SpellUserPosition = CombatFrame.PositionSeenBy(Creature, SpellUser);
            Vector3 Origin = SpellUserPosition;
            if (Area != null)
            {
                Origin = Area.InFrame(CombatFrame.FrameOf(Creature)).Origin;
            }

            switch (Direction)
            {
                case SpellForcedMovement.Directions.TowardSpellUser:
                    return SpellUserPosition - Creature.Position;

                case SpellForcedMovement.Directions.AwayFromAreaOrigin:
                    return Creature.Position - Origin;

                case SpellForcedMovement.Directions.TowardAreaOrigin:
                    return Origin - Creature.Position;

                case SpellForcedMovement.Directions.AlongArea:
                    if (Area != null && (Area.Shape == SpellDamageArea.Shapes.Line || Area.Shape == SpellDamageArea.Shapes.Cone))
                    {
                        return Area.Direction;
                    }

                    return Creature.Position - SpellUserPosition;

                default:
                    return Creature.Position - SpellUserPosition;
            }
        }

        // The rules as the spell was cast, kept by its roll: the context of the cast is reused by the next one.
        public SpellOutcomeRules Copy()
        {
            SpellOutcomeRules CopyRules = new SpellOutcomeRules();
            CopyRules.HasIncapacitation = HasIncapacitation;
            CopyRules.IncapacitationRank = IncapacitationRank;
            CopyRules.CastRank = CastRank;
            CopyRules.CastingSpell = CastingSpell;
            CopyRules.ImmunityKey = ImmunityKey;
            CopyRules.ImmunityWhen = ImmunityWhen;
            CopyRules.ImmunityRounds = ImmunityRounds;
            CopyRules.ImmunityAtSpellEnd = ImmunityAtSpellEnd;
            CopyRules.ImmunityHours = ImmunityHours;
            CopyRules.ImmunityIncludesSpellUser = ImmunityIncludesSpellUser;
            CopyRules.WillingCreaturesFail = WillingCreaturesFail;
            CopyRules.RedirectsAttackWhen = RedirectsAttackWhen;
            CopyRules.AttackAgainstSave = AttackAgainstSave;
            CopyRules.SourceSpell = SourceSpell;
            CopyRules.LastingEffectWhen = LastingEffectWhen;
            CopyRules.EndsForCreatureWhen = EndsForCreatureWhen;
            CopyRules.AlternativeSaveSkill = AlternativeSaveSkill;
            CopyRules.AttacksInMelee = AttacksInMelee;
            CopyRules.HalvesDamageOnFailedAttack = HalvesDamageOnFailedAttack;
            CopyRules.IgnoredHardness = IgnoredHardness;
            CopyRules.Stabilizes = Stabilizes;
            CopyRules.ListMovementHindrance.AddRange(ListMovementHindrance);
            CopyRules.AttackMisfortuneWhen = AttackMisfortuneWhen;
            CopyRules.ListAttackBacklash.AddRange(ListAttackBacklash);
            CopyRules.PropelledMovementFeet = PropelledMovementFeet;
            CopyRules.ShelteringCompanionClassPath = ShelteringCompanionClassPath;
            CopyRules.ShelteringFlightFeet = ShelteringFlightFeet;
            CopyRules.ListDamageProtection.AddRange(ListDamageProtection);
            CopyRules.ListTimedResistance.AddRange(ListTimedResistance);
            CopyRules.TriggeringAttackAbsorber = TriggeringAttackAbsorber;
            CopyRules.DisarmsIntoSpell = DisarmsIntoSpell;
            CopyRules.UsesGrantedSpellAtOnce = UsesGrantedSpellAtOnce;
            CopyRules.DrawsStoredWeapon = DrawsStoredWeapon;
            CopyRules.SpellUserFlightFeet = SpellUserFlightFeet;
            CopyRules.FlightIgnoresReactionsWhen = FlightIgnoresReactionsWhen;
            CopyRules.BlocksObservationWhen = BlocksObservationWhen;
            CopyRules.WorseSaveTraitPaths = WorseSaveTraitPaths;
            CopyRules.SelfStrikeWhen = SelfStrikeWhen;
            CopyRules.ListForcedMovement.AddRange(ListForcedMovement);
            CopyRules.ListHurtShare.AddRange(ListHurtShare);
            CopyRules.ListAffliction.AddRange(ListAffliction);
            CopyRules.ListZonePlacement.AddRange(ListZonePlacement);
            CopyRules.ListZoneChange.AddRange(ListZoneChange);
            CopyRules.ListFall.AddRange(ListFall);
            CopyRules.GroundsWhen = GroundsWhen;
            CopyRules.GroundsGently = GroundsGently;
            CopyRules.ListDamageMaterial.AddRange(ListDamageMaterial);
            CopyRules.CircumstanceArmorReduction = CircumstanceArmorReduction;
            CopyRules.KillsAtZeroHitPoints = KillsAtZeroHitPoints;
            CopyRules.HungerRelief = HungerRelief;
            CopyRules.SavePenaltyTraitPaths = SavePenaltyTraitPaths;
            CopyRules.SavePenalty = SavePenalty;
            CopyRules.ListSpellUserHitPoints.AddRange(ListSpellUserHitPoints);
            CopyRules.ListConditionIncrease.AddRange(ListConditionIncrease);
            CopyRules.ListBarrierRaise.AddRange(ListBarrierRaise);
            CopyRules.Area = Area;
            return CopyRules;
        }
    }
}
