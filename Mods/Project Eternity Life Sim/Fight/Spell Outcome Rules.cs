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
        // The creatures with one of these traits get a result one degree worse than they rolled on their save, as water and plant creatures against a drying spell.
        // Empty for none.
        public string WorseSaveTraitPaths;
        // The degree of the save at which the creature makes a Strike against itself, such as a cry that drives the creatures it confuses to lash out. Empty for none.
        public string SelfStrikeWhen;
        public List<SpellForcedMovement> ListForcedMovement;
        // The falls the creature takes at the degree of its result, one per degree: the falls a spell adds at the same degree add up, as its heightened distances.
        public List<SpellFall> ListFall;
        // The degree at which a flying creature stops flying and falls, as a spell that pushes it to the ground. Empty for none.
        public string GroundsWhen;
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
        public List<SpellAfflictionGrant> ListAffliction;
        public List<SpellUserTemporaryHitPointsGrant> ListSpellUserTemporaryHitPoints;
        // The area the spell was cast in, whose origin and direction a forced movement can follow. Null for a spell without an area.
        public SpellDamageArea Area;

        public SpellOutcomeRules()
        {
            ImmunityKey = string.Empty;
            ImmunityWhen = string.Empty;
            RedirectsAttackWhen = string.Empty;
            AttackMisfortuneWhen = string.Empty;
            ShelteringCompanionClassPath = string.Empty;
            WorseSaveTraitPaths = string.Empty;
            SelfStrikeWhen = string.Empty;
            ListForcedMovement = new List<SpellForcedMovement>();
            ListMovementHindrance = new List<SpellMovementHindrance>();
            ListAttackBacklash = new List<SpellAttackBacklash>();
            ListZonePlacement = new List<SpellZonePlacement>();
            ListFall = new List<SpellFall>();
            GroundsWhen = string.Empty;
            ListDamageMaterial = new List<string>();
            SavePenaltyTraitPaths = string.Empty;
            ListAffliction = new List<SpellAfflictionGrant>();
            ListSpellUserTemporaryHitPoints = new List<SpellUserTemporaryHitPointsGrant>();
        }

        public void Clear()
        {
            HasIncapacitation = false;
            IncapacitationRank = 0;
            ImmunityKey = string.Empty;
            ImmunityWhen = string.Empty;
            ImmunityRounds = 0;
            ImmunityHours = 0d;
            ImmunityAtSpellEnd = false;
            ImmunityIncludesSpellUser = false;
            WillingCreaturesFail = false;
            RedirectsAttackWhen = string.Empty;
            AttackMisfortuneWhen = string.Empty;
            ListAttackBacklash.Clear();
            PropelledMovementFeet = 0;
            ShelteringCompanionClassPath = string.Empty;
            ShelteringFlightFeet = 0;
            WorseSaveTraitPaths = string.Empty;
            SelfStrikeWhen = string.Empty;
            ListForcedMovement.Clear();
            ListMovementHindrance.Clear();
            ListZonePlacement.Clear();
            ListFall.Clear();
            GroundsWhen = string.Empty;
            ListDamageMaterial.Clear();
            CircumstanceArmorReduction = 0;
            KillsAtZeroHitPoints = false;
            HungerRelief = 0;
            SavePenaltyTraitPaths = string.Empty;
            SavePenalty = 0;
            ListAffliction.Clear();
            ListSpellUserTemporaryHitPoints.Clear();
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

        // The result of the creature's save, one degree better when the spell's incapacitation does not hold it.
        public SavingThrowResult GetSaveResult(PlayerCharacter Creature, SavingThrowResult Result)
        {
            StrikeDegree Degree = Result.Degree;
            if (HasWorseSaveTrait(Creature))
            {
                Degree = PracticeMath.Worsen(Degree);
            }

            if (IsIncapacitating(Creature))
            {
                Degree = PracticeMath.Improve(Degree);
            }

            if (Degree == Result.Degree)
            {
                return Result;
            }

            return new SavingThrowResult(Degree, Result.DamageDivisor);
        }

        // True when the result against a creature does something beside damage and conditions, such as a fall or a push: the spell rolls for it.
        public bool ActsOnResult()
        {
            return ListForcedMovement.Count > 0 || ListAffliction.Count > 0 || ListSpellUserTemporaryHitPoints.Count > 0 || ListFall.Count > 0 || GroundsWhen.Length > 0
                || ListZonePlacement.Count > 0 || SelfStrikeWhen.Length > 0 || ListMovementHindrance.Count > 0 || RedirectsAttackWhen.Length > 0 || AttackMisfortuneWhen.Length > 0
                || ListAttackBacklash.Count > 0;
        }

        // A creature the spell brought to 0 Hit Points dies, as from a death effect.
        public void KillIfDropped(PlayerCharacter Creature, Skirmish Field)
        {
            if (KillsAtZeroHitPoints && Creature.CurrentHP <= 0 && !Creature.Combat.Dead)
            {
                FightRoll.Kill(Creature);
                Field.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" dies."));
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
                Creature.Combat.Flight.Release(Creature);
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
        public void GiveSpellUserTemporaryHitPoints(PlayerCharacter SpellUser, PlayerCharacter Target, StrikeDegree Degree, int HitPointsLost, Skirmish Fight)
        {
            foreach (SpellUserTemporaryHitPointsGrant AppliedGrant in ListSpellUserTemporaryHitPoints)
            {
                if (!FightRoll.ConditionMatches(AppliedGrant.When, Degree) || (AppliedGrant.OnlyWhenTargetDies && !Target.Combat.Dead))
                {
                    continue;
                }

                int Amount = HitPointsLost / Math.Max(1, AppliedGrant.LostHitPointsDivisor);
                if (!AppliedGrant.FromHitPointsLost)
                {
                    Amount = FightRoll.PacketAmount(AppliedGrant.Amount, 0, false);
                }

                if (Amount > 0)
                {
                    SpellUser.Combat.GainTemporaryHitPoints(Amount, AppliedGrant.ExpiresAtTurnStart);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" gains ").AddNumber(Amount).AddText(" temporary Hit Points."));
                }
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
            CopyRules.ImmunityKey = ImmunityKey;
            CopyRules.ImmunityWhen = ImmunityWhen;
            CopyRules.ImmunityRounds = ImmunityRounds;
            CopyRules.ImmunityAtSpellEnd = ImmunityAtSpellEnd;
            CopyRules.ImmunityHours = ImmunityHours;
            CopyRules.ImmunityIncludesSpellUser = ImmunityIncludesSpellUser;
            CopyRules.WillingCreaturesFail = WillingCreaturesFail;
            CopyRules.RedirectsAttackWhen = RedirectsAttackWhen;
            CopyRules.ListMovementHindrance.AddRange(ListMovementHindrance);
            CopyRules.AttackMisfortuneWhen = AttackMisfortuneWhen;
            CopyRules.ListAttackBacklash.AddRange(ListAttackBacklash);
            CopyRules.PropelledMovementFeet = PropelledMovementFeet;
            CopyRules.ShelteringCompanionClassPath = ShelteringCompanionClassPath;
            CopyRules.ShelteringFlightFeet = ShelteringFlightFeet;
            CopyRules.WorseSaveTraitPaths = WorseSaveTraitPaths;
            CopyRules.SelfStrikeWhen = SelfStrikeWhen;
            CopyRules.ListForcedMovement.AddRange(ListForcedMovement);
            CopyRules.ListAffliction.AddRange(ListAffliction);
            CopyRules.ListZonePlacement.AddRange(ListZonePlacement);
            CopyRules.ListFall.AddRange(ListFall);
            CopyRules.GroundsWhen = GroundsWhen;
            CopyRules.ListDamageMaterial.AddRange(ListDamageMaterial);
            CopyRules.CircumstanceArmorReduction = CircumstanceArmorReduction;
            CopyRules.KillsAtZeroHitPoints = KillsAtZeroHitPoints;
            CopyRules.HungerRelief = HungerRelief;
            CopyRules.SavePenaltyTraitPaths = SavePenaltyTraitPaths;
            CopyRules.SavePenalty = SavePenalty;
            CopyRules.ListSpellUserTemporaryHitPoints.AddRange(ListSpellUserTemporaryHitPoints);
            CopyRules.Area = Area;
            return CopyRules;
        }
    }
}
