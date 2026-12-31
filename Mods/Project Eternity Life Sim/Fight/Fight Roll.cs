using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifeSimCombatOperations
    {
        // In a fight, the creature takes the hurt with the reactions to it; out of one, at once. Returns the damage dealt.
        public static int ApplyHurt(PlayerCharacter Target, int Damage)
        {
            return FightRoll.Hurt(Target, Damage, false, null);
        }

        // What would kill the creature the hurt brings to 0 Hit Points, or did once taken. None when it kills nothing.
        public static CreatureDeath.DeathCauses GetDeathCause(HurtEvent Hurt)
        {
            if (Hurt.IsTaken)
            {
                return Hurt.DeathCause;
            }

            return FightRoll.GetDeathCause(Hurt);
        }

        public static void RunTraits(List<Trait> ListTrait, StrikeRoll Roll)
        {
            FightRoll.RunTraits(ListTrait, Roll);
        }

        // Runs every skill that acts on a Strike at one of its moments (FightRoll.PlayStrikeMoment).
        public static void PlayStrikeMoment(Skirmish Fight, PlayerCharacter Target, StrikeRoll Roll, string MomentRequirementName)
        {
            FightRoll.PlayStrikeMoment(Fight, Target, Roll, MomentRequirementName);
        }

        // A separate weapon with the same properties, to try a change on it, as another grip.
        public static Weapon CopyWeapon(Weapon Source)
        {
            return FightRoll.CopyWeapon(Source);
        }

        // The natural a creature's check keeps, its misfortune applied (FightRoll.RollCheckNatural).
        public static int RollCheckNatural(PlayerCharacter Creature, CheckEvent.CheckKinds Kind, string SkillName, int Natural)
        {
            return FightRoll.RollCheckNatural(Creature, CheckEvent.GetRollName(Kind, SkillName), Natural);
        }

        // A creature's check against one DC, its misfortune applied and the creatures asked about its result (FightRoll.RollCheck). Returns its degree.
        public static StrikeDegree RollCheck(PlayerCharacter Creature, CheckEvent.CheckKinds Kind, string SkillName, int Natural, int Bonus, int Penalty, int DC)
        {
            return FightRoll.RollCheck(Creature, Kind, SkillName, Natural, Bonus, Penalty, DC);
        }

        // A creature's skill check against one opponent: a spell that marks that opponent can give it a bonus.
        public static StrikeDegree RollSkillCheckAgainst(PlayerCharacter Creature, PlayerCharacter Opponent, string SkillName, int Natural, int Bonus, int Penalty, int DC)
        {
            return RollSkillCheckAgainst(Creature, Opponent, SkillName, Natural, Bonus, Penalty, DC, string.Empty);
        }

        // ActionName: the action the check is for, as Trip, which a feat can answer.
        public static StrikeDegree RollSkillCheckAgainst(PlayerCharacter Creature, PlayerCharacter Opponent, string SkillName, int Natural, int Bonus, int Penalty, int DC, string ActionName)
        {
            int MarkedBonus = Bonus + Creature.ActiveSpells.GetExtraSkillBonusAgainst(SkillName, Opponent);
            if (Creature.Combat.OffGuardCheckBonus > 0 && Creature.Combat.CombatEncounter != null && Creature.Combat.CombatEncounter.Fight.TargetOffGuard(Creature, Opponent, false))
            {
                MarkedBonus += Creature.Combat.OffGuardCheckBonus;
            }

            Creature.Combat.AsksAfterFailedCheck = false;
            StrikeDegree Degree = FightRoll.RollCheck(Creature, Opponent, CheckEvent.CheckKinds.Skill, SkillName, Natural, MarkedBonus, Penalty, DC, ActionName);
            if (Degree == StrikeDegree.Success && Creature.Combat.ImprovesCheckSuccess)
            {
                Degree = StrikeDegree.CriticalSuccess;
            }

            Creature.Combat.LastCheckDegree = Degree;
            if (Degree < StrikeDegree.Success && Creature.Combat.AsksAfterFailedCheck)
            {
                Creature.Combat.OfferFreeAction(new FreeActionOffer(Creature.Combat.AskingCapabilityPath, Opponent));
            }

            return Degree;
        }

        // The creatures are asked about the result of a check rolled against several DCs, its worst degree (FightRoll.OfferCheckResult).
        public static void OfferCheckResult(CheckEvent Check)
        {
            FightRoll.OfferCheckResult(Check);
        }

        public static void RunDamage(Trait DamageTrait, StrikeRoll Roll)
        {
            FightRoll.RunDamage(DamageTrait, Roll);
        }

        public static void ApplyDamage(PlayerCharacter Target, string DamageType, int Damage, bool Nonlethal = false)
        {
            FightRoll.Hurt(Target, GetDamageAfterResistance(Target, DamageType, Damage), Nonlethal, null);
        }

        // What the target would take of damage that comes with neither a weapon nor a spell, as from a fall.
        public static int GetDamageAfterResistance(PlayerCharacter Target, string DamageType, int Damage)
        {
            return GetDamageAfterResistance(Target, DamageType, Damage, new StrikeRoll());
        }

        // DamageRoll is what the damage comes with against the defenses of the target, such as the material of a weapon.
        public static int GetDamageAfterResistance(PlayerCharacter Target, string DamageType, int Damage, StrikeRoll DamageRoll)
        {
            return FightRoll.ApplyResistance(Target, DamageType, Damage, DamageRoll);
        }

        public static bool AddPersistentDamage(PlayerCharacter Target, DamagePacket Packet, PlayerCharacter Source)
        {
            return FightRoll.AddPersistentPacket(Target, Packet, Packet.IsMagical, Source);
        }

        public static bool TryBeginRealTimeStrike(PlayerCharacter Attacker, PlayerCharacter Target, double Seconds, out string Result)
        {
            Result = string.Empty;
            if (Attacker == null || Target == null || Attacker.RealTimeAction.RecoveryRemaining > 0 || Attacker.CurrentHP <= 0 || Target.CurrentHP <= 0)
            {
                Result = "Cannot Strike now.";
                return false;
            }

            Weapon Attack = Attacker.Combat.CurrentWeapon();
            if (Attack == null)
            {
                Attack = Attacker.Combat.EquippedWeapon();
            }

            if (Attack == null)
            {
                Result = "No weapon equipped.";
                return false;
            }

            Attack.EnsureTraits();
            Attacker.DayAttackBonus = Attacker.Life.AttackNow(Attacker.SimHour);

            Skirmish Field = new Skirmish();
            Field.Strikes.Make(Attacker, Target, Attack, RandomHelper.Next(20) + 1, 0, false, string.Empty, false);
            Result = Field.LastResult;
            if (Result == "Out of reach." || Result == "No target." || Result == "Not loaded." || Result == "Muzzled.")
            {
                return false;
            }

            if (Seconds < CharacterRealTimeAction.MinimumRecoverySeconds)
            {
                Attacker.RealTimeAction.RecoveryRemaining = CharacterRealTimeAction.MinimumRecoverySeconds;
            }
            else
            {
                Attacker.RealTimeAction.RecoveryRemaining = Seconds;
            }
            Attacker.Logs.AddLog(Result);
            if (Target != Attacker)
            {
                Target.Logs.AddLog(Result);
            }

            return true;
        }
    }

    public static class FightRoll
    {
        // The flat check DC that ends persistent damage.
        private const int PersistentCheckDifficulty = 15;
        // A day, for what a creature does once in it.
        private const int DayRounds = 14400;
        private const double DayHours = 24d;
        // Damage high enough to tell which of two types the defenses of a creature let more of through.
        private const int DefenseComparisonDamage = 1000;

        internal static bool FailsFlatCheck(Skirmish Field, PlayerCharacter Attacker, PlayerCharacter Target, bool IgnoreConcealment = false)
        {
            if (Field == null || Attacker == null || Target == null)
            {
                return false;
            }

            int SightDifficulty = EncounterSight.GetTargetingDifficulty(Field, Attacker, Target, IgnoreConcealment);
            return FailsFlatCheckAgainst(Field, Attacker, Target, SightDifficulty, Math.Max(SightDifficulty, GetOwnSightCheck(Attacker, IgnoreConcealment)));
        }

        // An attack also asks the flat check its target's spells give against the attacks of its range, as a cloak of mist that has the target treated as hidden
        // from ranged attacks. Ignoring concealment doesn't ignore it. A spell on the target can lay bare what conceals it, as a trail of light.
        internal static bool FailsAttackFlatCheck(Skirmish Field, PlayerCharacter Attacker, PlayerCharacter Target, StrikeRoll Roll, bool IsRanged)
        {
            if (Field == null || Attacker == null || Target == null)
            {
                return false;
            }

            bool IgnoresConcealment = Roll.IgnoresConcealment || Target.ActiveSpells.NegatesConcealment();
            int SightDifficulty = EncounterSight.GetTargetingDifficulty(Field, Attacker, Target, IgnoresConcealment);
            if (Roll.SeesInvisibleAsConcealed && ConditionRules.IsInvisible(Target))
            {
                SightDifficulty = Math.Min(SightDifficulty, EncounterSight.ConcealedDifficulty);
            }

            int DC = Roll.GetSightDifficulty(Math.Max(SightDifficulty, GetOwnSightCheck(Attacker, IgnoresConcealment)));
            // A spell can have the attacker's next attack ignore them all.
            if (Attacker.ActiveSpells.IgnoresAttackHindrances())
            {
                return false;
            }

            return FailsFlatCheckAgainst(Field, Attacker, Target, SightDifficulty, Math.Max(DC, Target.ActiveSpells.GetAttackFlatCheck(IsRanged)));
        }

        // The flat check the conditions of the attacker itself ask, as blinded or dazzled, with what it learned of fighting those it doesn't see well.
        private static int GetOwnSightCheck(PlayerCharacter Attacker, bool IgnoreConcealment)
        {
            SightTraining Training = Attacker.Combat.SightTraining;
            return Training.GetDifficulty(BattleCondition.GetSightCheck(Attacker.Combat.Conditions, IgnoreConcealment || Training.IgnoresConcealment), false);
        }

        // SightDifficulty: the part of the DC that comes from how well the target is concealed.
        private static bool FailsFlatCheckAgainst(Skirmish Field, PlayerCharacter Attacker, PlayerCharacter Target, int SightDifficulty, int DC)
        {
            if (DC <= 0 || (Attacker.Combat.SeesConcealed && DC <= 5))
            {
                return false;
            }

            bool IsDazzled = SightDifficulty > 0 && DazzlesSeeker(Field, Attacker, Target);
            DC += GetShadowDifficulty(Field, Attacker, Target);
            int Flat = RollFlatCheck(Field);
            if (IsDazzled)
            {
                Flat = Math.Min(Flat, RollFlatCheck(Field));
            }

            return Flat < DC;
        }

        // The target spends its reaction to dazzle an enemy that seeks it, when it has one for that. The rules read a flat check at once: it does so without being asked.
        private static bool DazzlesSeeker(Skirmish Field, PlayerCharacter Attacker, PlayerCharacter Target)
        {
            string DazzleName = Target.Combat.SeekerDazzleName;
            if (DazzleName.Length == 0 || !Field.Relations.IsHostile(Target, Attacker) || !Field.HasReaction(Target, DazzleName) || !Field.SpendReaction(Target, DazzleName))
            {
                return false;
            }

            Field.Report(new CombatLogLine().AddCombatant(Target).AddText(" uses ").AddAction(DazzleName).AddText(": ").AddCombatant(Attacker).AddText(" must find it twice."));
            return true;
        }

        // How much harder the target makes the flat check to target it, with its reaction, while dim light or darkness conceals or hides it. As for a dazzled seeker, it does so
        // without being asked.
        private static int GetShadowDifficulty(Skirmish Field, PlayerCharacter Attacker, PlayerCharacter Target)
        {
            string ShadowName = Target.Combat.ShadowReactionName;
            if (ShadowName.Length == 0 || !Field.Relations.IsHostile(Target, Attacker) || EncounterSight.GetLightDifficulty(Field, Attacker, Target) <= 0
                || !Field.HasReaction(Target, ShadowName) || !Field.SpendReaction(Target, ShadowName))
            {
                return 0;
            }

            Field.Report(new CombatLogLine().AddCombatant(Target).AddText(" uses ").AddAction(ShadowName).AddText(": it is harder to target."));
            return Target.Combat.ShadowReactionAmount;
        }

        // The die of a flat check.
        public static int RollFlatCheck(Skirmish Field)
        {
            int Flat;
            if (Field.NextFlatCheck > 0)
            {
                Flat = Field.NextFlatCheck;
            }
            else
            {
                Flat = RandomHelper.Next(20) + 1;
            }

            Field.NextFlatCheck = 0;
            return Flat;
        }

        // The one flat check the conditions of the acting creature ask before an action, at the highest DC of them all, as for an auditory action while deafened or for a spell
        // while stupefied. True when the action is lost.
        public static bool FailsActionFlatCheck(Skirmish Field, CreatureAction StartedAction)
        {
            ActiveCondition AskingCondition;
            int DC = ConditionRules.GetActionFlatCheck(StartedAction, out AskingCondition);
            if (DC <= 0)
            {
                return false;
            }

            int Flat = RollFlatCheck(Field);
            if (Flat >= DC)
            {
                return false;
            }

            CombatLogLine LostLine = new CombatLogLine().AddCombatant(StartedAction.ActingCreature).AddText(" wastes its action, ").AddAction(StartedAction.Name);
            Field.Report(LostLine.AddText(": flat check ").AddNumber(Flat).AddText(" against DC ").AddNumber(DC).AddText(", ").AddCondition(AskingCondition.Name).AddText("."));
            return true;
        }

        internal static void ApplyConditions(PlayerCharacter Target, StrikeRoll Roll, StrikeDegree Degree, PlayerCharacter Source)
        {
            if (Target == null || Roll == null)
            {
                return;
            }

            for (int C = 0; C < Roll.Conditions.Count; C++)
            {
                RollCondition Condition = Roll.Conditions[C];
                // A condition under the Persistent clock comes with the persistent damage it lasts with.
                if (!ConditionMatches(Condition.When, Degree) || Condition.Clock == "Persistent" || Roll.SpellOutcome.IsImmuneToCondition(Target, Condition.Name))
                {
                    continue;
                }

                Target.Combat.TakeCondition(Condition, Source);
                if (Roll.Save.Length > 0)
                {
                    Target.ActiveSpells.EndRelievingSpells(Condition.Name, Degree);
                }
            }
        }

        // True when the degree is one When names: Always, Hit, Success, Failure (with a critical failure), FailureOnly, CriticalFailure, Critical, NotCriticalFailure,
        // or several of them separated by |, as Success|Failure for every degree but a critical success.
        public static bool ConditionMatches(string When, StrikeDegree Degree)
        {
            if (When.Contains("|"))
            {
                foreach (string ListedWhen in When.Split('|'))
                {
                    if (ConditionMatches(ListedWhen.Trim(), Degree))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (When == "Always")
            {
                return true;
            }

            if (When == "NotCriticalFailure")
            {
                return Degree != StrikeDegree.CriticalFailure;
            }

            if (When == "Hit")
            {
                return Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
            }

            if (When == "Success")
            {
                return Degree == StrikeDegree.Success;
            }

            if (When == "Failure")
            {
                return Degree == StrikeDegree.Failure || Degree == StrikeDegree.CriticalFailure;
            }

            if (When == "FailureOnly")
            {
                return Degree == StrikeDegree.Failure;
            }

            if (When == "CriticalFailure")
            {
                return Degree == StrikeDegree.CriticalFailure;
            }

            if (When == "Critical")
            {
                return Degree == StrikeDegree.CriticalSuccess;
            }

            return false;
        }

        internal static int SumPackets(StrikeRoll Roll, StrikeDegree Degree, int DieFace)
        {
            int DamageBonus = Roll.WeaponSpecializationDamage + Roll.CircumstanceDamageBonus + Roll.StatusDamageBonus;
            bool DoublesDamage = Degree == StrikeDegree.CriticalSuccess && !Roll.TargetIgnoresCriticalHits;
            int Total = SumWhen(Roll, "Hit", DieFace, DoublesDamage, 2) + DamageBonus;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                Total += SumWhen(Roll, "Critical", DieFace, false, 2);
            }

            if (DoublesDamage)
            {
                Total += DamageBonus;
            }

            return Total;
        }

        internal static int SumWhen(StrikeRoll Roll, string When, int DieFace, bool Double, int BasicMode)
        {
            if (Roll == null)
            {
                return 0;
            }

            int Total = 0;
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                if (Packet.When != When)
                {
                    continue;
                }

                if (BasicMode == 1 && !Packet.Basic)
                {
                    continue;
                }

                if (BasicMode == 2 && Packet.Basic)
                {
                    continue;
                }

                Total += GetRolledAmount(Roll, Packet, DieFace, Double, Roll.ListDamageDetail, Roll.SharedDice);
            }

            return Total;
        }

        internal static Dictionary<string, int> RollSaveDamage(StrikeRoll Roll, string When, int DieFace)
        {
            bool Basic = HasBasic(Roll);
            // The spell user's status bonus to damage counts once, with the first damage rolled.
            int StatusBonus = Roll.StatusDamageBonus;
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>();
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                if (Packet.When != When || (Basic && !Packet.Basic))
                {
                    continue;
                }

                int Damage = GetRolledAmount(Roll, Packet, DieFace, false, null, null) + StatusBonus;
                StatusBonus = 0;
                if (DicDamageByType.ContainsKey(Packet.Type))
                {
                    DicDamageByType[Packet.Type] += Damage;
                }
                else
                {
                    DicDamageByType.Add(Packet.Type, Damage);
                }
            }

            return DicDamageByType;
        }

        // Takes the amount off the damage, from one type then the next.
        public static void LowerDamage(Dictionary<string, int> DicDamageByType, int Amount)
        {
            int AmountLeft = Amount;
            foreach (string DamageType in new List<string>(DicDamageByType.Keys))
            {
                int LoweredAmount = Math.Min(AmountLeft, DicDamageByType[DamageType]);
                DicDamageByType[DamageType] -= LoweredAmount;
                AmountLeft -= LoweredAmount;
            }
        }

        // The damage a spell's save deals to the creature by type at the degree of its result, before its defenses: the damage rolled for every creature,
        // as the degree says, basic or not, and the damage of the degree itself.
        internal static Dictionary<string, int> GetSavedDamageByType(StrikeRoll Roll, Dictionary<string, int> DicDamageByType, SavingThrowResult SaveResult)
        {
            bool Basic = HasBasic(Roll);
            StrikeDegree Degree = SaveResult.Degree;
            // The degree the damage rolled for every creature counts, as a critical failure that takes no more than a failure.
            StrikeDegree DamageDegree = Degree;
            if (Degree == StrikeDegree.CriticalFailure && Roll.SpellOutcome.CriticalFailureTakesFullDamage)
            {
                DamageDegree = StrikeDegree.Failure;
            }

            Dictionary<string, int> DicSavedDamage = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                int Damage = ActiveDamage.Value;
                if (Basic)
                {
                    Damage = BasicAmount(Damage, DamageDegree);
                }
                else if (DamageDegree == StrikeDegree.Success || DamageDegree == StrikeDegree.CriticalSuccess)
                {
                    Damage = 0;
                }
                else if (DamageDegree == StrikeDegree.CriticalFailure)
                {
                    Damage *= 2;
                }

                AddDamage(DicSavedDamage, ActiveDamage.Key, Damage / SaveResult.DamageDivisor);
            }

            foreach (DamagePacket DegreePacket in Roll.Packets)
            {
                if (DegreePacket.When != "Hit" && DegreePacket.When != "Persistent" && ConditionMatches(DegreePacket.When, Degree))
                {
                    AddDamage(DicSavedDamage, DegreePacket.Type, GetRolledAmount(Roll, DegreePacket, 0, false, null, null));
                }
            }

            return DicSavedDamage;
        }

        // The damage a spell attack deals by type at its degree, before the target's defenses.
        internal static Dictionary<string, int> GetSpellAttackDamageByType(StrikeRoll Roll, StrikeDegree Degree, int DieFace)
        {
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int HitBonus = Roll.CircumstanceDamageBonus + Roll.StatusDamageBonus;
            bool DoublesDamage = Degree == StrikeDegree.CriticalSuccess && !Roll.TargetIgnoresCriticalHits;
            if (DoublesDamage)
            {
                HitBonus *= 2;
            }
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                int Damage = 0;
                if ((Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess) && Packet.When == "Hit" && !Packet.Basic)
                {
                    Damage = GetRolledAmount(Roll, Packet, DieFace, DoublesDamage, null, null) + HitBonus;
                    HitBonus = 0;
                }
                else if (Degree == StrikeDegree.Failure && Packet.When == "Failure" && !Packet.Basic)
                {
                    Damage = GetRolledAmount(Roll, Packet, DieFace, false, null, null);
                }
                else if (Degree == StrikeDegree.Failure && Packet.When == "Hit" && !Packet.Basic && Roll.SpellOutcome.HalvesDamageOnFailedAttack)
                {
                    Damage = (GetRolledAmount(Roll, Packet, DieFace, false, null, null) + HitBonus) / 2;
                    HitBonus = 0;
                }
                else if (Degree == StrikeDegree.CriticalSuccess && Packet.When == "Critical" && !Packet.Basic)
                {
                    Damage = GetRolledAmount(Roll, Packet, DieFace, false, null, null);
                }
                else if (Degree == StrikeDegree.Success && Packet.When == "Success" && !Packet.Basic)
                {
                    Damage = GetRolledAmount(Roll, Packet, DieFace, false, null, null);
                }

                AddDamage(DicDamageByType, Packet.Type, Damage);
            }

            return DicDamageByType;
        }

        // Rolled damage by type, the damage of each type once. Damage dealt without a roll of its own, as a spell's that hits automatically, rolls its packets here.
        // Persistent damage deals nothing yet.
        // StatusBonus: the status bonus to damage of the creature that deals it, which counts once.
        internal static Dictionary<string, int> RollDamageByType(List<DamagePacket> ListDamage, int StatusBonus)
        {
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DamagePacket ActivePacket in ListDamage)
            {
                if (ActivePacket.When == "Persistent")
                {
                    continue;
                }

                AddDamage(DicDamageByType, ActivePacket.Type, PacketAmount(ActivePacket, 0, false) / ActivePacket.Divisor + StatusBonus);
                StatusBonus = 0;
            }

            return DicDamageByType;
        }

        // True when some of the damage isn't persistent.
        public static bool DealsDamageAtOnce(List<DamagePacket> ListDamage)
        {
            foreach (DamagePacket ActivePacket in ListDamage)
            {
                if (ActivePacket.When != "Persistent")
                {
                    return true;
                }
            }

            return false;
        }

        internal static void AddDamage(Dictionary<string, int> DicDamageByType, string Type, int Damage)
        {
            if (DicDamageByType.ContainsKey(Type))
            {
                DicDamageByType[Type] += Damage;
            }
            else
            {
                DicDamageByType.Add(Type, Damage);
            }
        }

        private static HitDefenses CreateDefenses(PlayerCharacter Target, Dictionary<string, int> DicDamageByType, StrikeRoll Roll, DamageReactions Reactions, int ReactionResistance)
        {
            HitDefenses Defenses = new HitDefenses(Target, Roll.GetDamageTraits());
            Defenses.AddResistance(DamageTypeGroups.All, ReactionResistance);
            Reactions.AddResistances(Target, Defenses);
            List<string> ListMaterial = Roll.GetMaterials();
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                Defenses.AddDamage(ActiveDamage.Key, ActiveDamage.Key, ActiveDamage.Value, 0, ListMaterial, Roll.GetResistanceBypass(ActiveDamage.Key));
            }

            Defenses.Apply();
            return Defenses;
        }

        // What a spell deals the creature struck by the Strike that delivered it: what both deal together against its defenses, less what the Strike dealt.
        private static int ApplyCombinedDefenses(PlayerCharacter Target, Dictionary<string, int> DicDamageByType, StrikeRoll Roll, DamageReactions Reactions, int ReactionResistance)
        {
            Dictionary<string, int> DicStrikeDamageByType = Roll.SpellOutcome.DicCombinedDamageByType;
            Dictionary<string, int> DicCombinedDamageByType = new Dictionary<string, int>(DicStrikeDamageByType);
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                AddDamage(DicCombinedDamageByType, ActiveDamage.Key, ActiveDamage.Value);
            }

            HitDefenses StrikeDefenses = CreateDefenses(Target, DicStrikeDamageByType, Roll, new DamageReactions(), 0);
            HitDefenses CombinedDefenses = CreateDefenses(Target, DicCombinedDamageByType, Roll, Reactions, ReactionResistance);
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                int AddedDamage = Math.Max(0, CombinedDefenses.GetDamage(ActiveDamage.Key) - StrikeDefenses.GetDamage(ActiveDamage.Key));
                Reactions.RecordResistedDamage(Target, ActiveDamage.Key, ActiveDamage.Value, AddedDamage);
            }

            CombinedDefenses.RemoveCounted(StrikeDefenses);
            Reactions.RecordDefenses(Target, CombinedDefenses);
            return Math.Max(0, CombinedDefenses.GetTotalDamage() - StrikeDefenses.GetTotalDamage());
        }

        // The damage the creature takes once its defenses count (HitDefenses), with the resistances the reactions to the effect give it and ReactionResistance against all
        // damage, as a reaction's against an area. The reactions record what each type left and which defenses counted, and keep what their resistance prevented.
        public static int ApplyDamageDefenses(PlayerCharacter Target, Dictionary<string, int> DicDamageByType, StrikeRoll Roll, DamageReactions Reactions, int ReactionResistance)
        {
            if (Roll.SpellOutcome.CombinedCreature == Target)
            {
                return ApplyCombinedDefenses(Target, DicDamageByType, Roll, Reactions, ReactionResistance);
            }

            HitDefenses Defenses = CreateDefenses(Target, DicDamageByType, Roll, Reactions, ReactionResistance);
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                Reactions.RecordResistedDamage(Target, ActiveDamage.Key, ActiveDamage.Value, Defenses.GetDamage(ActiveDamage.Key));
            }

            Reactions.RecordDefenses(Target, Defenses);
            return Defenses.GetTotalDamage();
        }

        // What a packet of the roll deals. A spell on the one that deals it can have it rolled twice, and one of the two rolls kept.
        private static int GetRolledAmount(StrikeRoll Roll, DamagePacket Packet, int DieFace, bool Double, List<string> ListDetail, SharedDamageDice SharedDice)
        {
            int Amount = PacketAmount(Packet, DieFace, Double, ListDetail, SharedDice);
            switch (Roll.GetDamageLuck())
            {
                case SpellDamageLuck.Better:
                    return Math.Max(Amount, PacketAmount(Packet, DieFace, Double, null, null));

                case SpellDamageLuck.Worse:
                    return Math.Min(Amount, PacketAmount(Packet, DieFace, Double, null, null));

                default:
                    return Amount;
            }
        }

        internal static int PacketAmount(DamagePacket Packet, int DieFace, bool Double)
        {
            return PacketAmount(Packet, DieFace, Double, null, null);
        }

        // ListDetail, when given, receives the dice of the packet and its total. SharedDice: the dice several Strikes share, null for a packet that rolls its own.
        public static int PacketAmount(DamagePacket Packet, int DieFace, bool Double, List<string> ListDetail, SharedDamageDice SharedDice)
        {
            if (Packet == null)
            {
                return 0;
            }

            List<int> ListFace = new List<int>();
            int Total = Packet.Flat;
            int Face = DieFace;
            if (Packet.Faces > 0 && Face > Packet.Faces)
            {
                Face = Packet.Faces;
            }

            for (int P = 0; P < Packet.Count; P++)
            {
                int TotalAdjustment;

                if (DieFace < 1)
                {
                    int TotalAdjustment2;
                    if (Packet.Faces > 0 && SharedDice != null)
                    {
                        TotalAdjustment2 = SharedDice.Roll(Packet.Faces);
                    }
                    else if (Packet.Faces > 0)
                    {
                        TotalAdjustment2 = RandomHelper.Next(Packet.Faces) + 1;
                        if (TotalAdjustment2 <= Packet.HighestRerolledFace)
                        {
                            TotalAdjustment2 = RandomHelper.Next(Packet.Faces) + 1;
                        }
                    }
                    else
                    {
                        TotalAdjustment2 = 0;
                    }
                
                    TotalAdjustment = TotalAdjustment2;
                }
                else
                {
                    TotalAdjustment = Face;
                }

                ListFace.Add(TotalAdjustment);
                Total += TotalAdjustment;
            }

            string Detail = Packet.Count + "d" + Packet.Faces + " " + Packet.Type + " " + FormatFaces(ListFace) + " + " + Packet.Flat + " = " + Total;
            if (Double)
            {
                Total *= 2;
                Detail += ", doubled = " + Total;
            }

            if (ListDetail != null)
            {
                ListDetail.Add("  " + Packet.When + ": " + Detail);
            }
            return Total;
        }

        // The faces rolled, such as [4, 2].
        public static string FormatFaces(List<int> ListFace)
        {
            string Text = "[";
            for (int F = 0; F < ListFace.Count; F++)
            {
                if (F > 0)
                {
                    Text += ", ";
                }
                Text += ListFace[F];
            }

            return Text + "]";
        }

        internal static int BasicAmount(int Amount, StrikeDegree Degree)
        {
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                return 0;
            }

            if (Degree == StrikeDegree.Success)
            {
                return Amount / 2;
            }

            if (Degree == StrikeDegree.CriticalFailure)
            {
                return Amount * 2;
            }

            return Amount;
        }

        internal static bool HasWhen(StrikeRoll Roll, string When)
        {
            if (Roll == null)
            {
                return false;
            }

            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                if (Roll.Packets[P].When == When)
                {
                    return true;
                }
            }

            return false;
        }

        // The damage of a save spell that names one degree, or Always, in place of Hit: dealt in full on that degree, such as a sting's piercing damage whatever the save
        // or poison damage on a success only. Rolled for each creature, then combined by type against its resistances and weaknesses.
        // The creature takes each of its persistent damage, then a flat check of 15 or more ends them all. In an encounter at the end of its turn, outside one each round
        // of the world. Returns the damage taken.
        internal static int TakePersistentDamage(PlayerCharacter Who, int Check, int DieFace)
        {
            int Damage = 0;
            for (int P = Who.Combat.Persistent.Count - 1; P >= 0; P--)
            {
                DamagePacket Packet = Who.Combat.Persistent[P];
                Damage += ApplyPersistentDamage(Who, Packet, RollPersistentDamage(Packet, DieFace), new DamageReactions(), null);
                EndPersistentDamageOnRecovery(Who, Packet, Check);
            }

            return Damage;
        }

        // The damage a persistent damage deals this time, by its type: rolled, multiplied, then divided.
        public static Dictionary<string, int> RollPersistentDamage(DamagePacket Packet, int DieFace)
        {
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicDamageByType.Add(Packet.Type, PacketAmount(Packet, DieFace, false) * Packet.Multiplier / Packet.Divisor);
            return DicDamageByType;
        }

        // The creature takes a persistent damage against its defenses and the reactions to it. Returns the Hit Points it lost.
        public static int ApplyPersistentDamage(PlayerCharacter Who, DamagePacket Packet, Dictionary<string, int> DicDamageByType, DamageReactions Reactions, Skirmish Fight)
        {
            StrikeRoll PersistentRoll = new StrikeRoll();
            PersistentRoll.IsMagical = Packet.IsMagical;
            PersistentRoll.DealsSpellDamage = Packet.IsSpellDamage;
            PersistentRoll.IgnoresResistance = Packet.IgnoresResistance;
            int Amount = ApplyDamageDefenses(Who, DicDamageByType, PersistentRoll, Reactions, 0);
            Amount = Reactions.ReduceDamage(Fight, Who, Amount);
            Amount = Reactions.RedirectDamage(Fight, Who, Amount);
            if (Amount > 0)
            {
                SpellPunishment.WearSpells(Who, Packet);
            }

            // Out of an encounter, no sequence holds the damage for the reactions to it.
            if (Fight == null)
            {
                return Hurt(Who, Amount, Packet.Nonlethal, Packet.Source);
            }

            return Reactions.Hurt(Fight, new HurtEvent(Who, Packet.Source, Amount, Packet.Nonlethal, 1, 1, true, false));
        }

        // A flat check of 15 or more, or of the lower DC a spell gives the creature, ends the persistent damage once the creature took it.
        public static void EndPersistentDamageOnRecovery(PlayerCharacter Who, DamagePacket Packet, int Check)
        {
            if (Check >= Who.ActiveSpells.GetPersistentCheckDifficulty(Packet.Type, PersistentCheckDifficulty))
            {
                EndPersistentDamage(Who, Packet);
            }
        }

        // The worst persistent damage the creature takes among the types, separated by |, by its average each turn. Null for none.
        public static DamagePacket GetWorstPersistentDamage(PlayerCharacter Who, string DamageTypes)
        {
            DamagePacket WorstDamage = null;
            int WorstDoubleAverage = 0;
            foreach (DamagePacket ActivePacket in Who.Combat.Persistent)
            {
                int DoubleAverage = (ActivePacket.Count * (ActivePacket.Faces + 1) + ActivePacket.Flat * 2) * ActivePacket.Multiplier / ActivePacket.Divisor;
                if (DamageTypeGroups.CoversAny(DamageTypes, ActivePacket.Type) && (WorstDamage == null || DoubleAverage > WorstDoubleAverage))
                {
                    WorstDamage = ActivePacket;
                    WorstDoubleAverage = DoubleAverage;
                }
            }

            return WorstDamage;
        }

        // The persistent damage ends for the creature. The countdown of a creature left without any stops.
        public static void EndPersistentDamage(PlayerCharacter Who, DamagePacket Packet)
        {
            int PacketIndex = Who.Combat.Persistent.IndexOf(Packet);
            if (PacketIndex >= 0)
            {
                Who.Combat.RemovePersistentDamageAt(PacketIndex);
            }

            if (Who.Combat.Persistent.Count == 0)
            {
                Who.Combat.PersistentDamageRemaining = 0;
            }
        }

        internal static bool HasBasic(StrikeRoll Roll)
        {
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                if (Roll.Packets[P].Basic && Roll.Packets[P].When != "Persistent")
                {
                    return true;
                }
            }

            return false;
        }

        // What the target takes of damage of one type, dealt apart from any other, once its defenses count (HitDefenses). The roll is what the damage comes with, such as
        // the material of the weapon.
        public static int ApplyResistance(PlayerCharacter Target, string Type, int Damage, StrikeRoll Roll)
        {
            string DefenseType = Type;
            if (Type == Roll.DamageType)
            {
                DefenseType = GetWeakestDefenseType(Target, Roll);
            }

            return ApplyResistance(Target, Type, DefenseType, Damage, Roll);
        }

        private static int ApplyResistance(PlayerCharacter Target, string Type, string DefenseType, int Damage, StrikeRoll Roll)
        {
            HitDefenses Defenses = new HitDefenses(Target, Roll.GetDamageTraits());
            Defenses.AddDamage(Type, DefenseType, Damage, 0, Roll.GetMaterials(), Roll.GetResistanceBypass(Type));
            Defenses.Apply();
            return Defenses.GetTotalDamage();
        }

        // The type whose immunity and resistance of the target count against the weapon damage of the roll: its own type, or the one of its other defense types
        // that protects the target least.
        public static string GetWeakestDefenseType(PlayerCharacter Target, StrikeRoll Roll)
        {
            string WeakestType = Roll.DamageType;
            if (Roll.ListDefenseType.Count == 0)
            {
                return WeakestType;
            }

            int HighestDamage = ApplyResistance(Target, Roll.DamageType, WeakestType, DefenseComparisonDamage, Roll);
            foreach (string DefenseType in Roll.ListDefenseType)
            {
                int DamageLeft = ApplyResistance(Target, Roll.DamageType, DefenseType, DefenseComparisonDamage, Roll);
                if (DamageLeft > HighestDamage)
                {
                    WeakestType = DefenseType;
                    HighestDamage = DamageLeft;
                }
            }

            return WeakestType;
        }

        internal static void TryPersistentRecovery(PlayerCharacter Who, string Types, int Flat)
        {
            if (Who == null)
            {
                return;
            }

            int Check = Flat;
            if (Check < 1 || Check > 20)
            {
                Check = RandomHelper.Next(20) + 1;
            }

            if (Check < 15)
            {
                return;
            }

            for (int P = Who.Combat.Persistent.Count - 1; P >= 0; P--)
            {
                if (TypeListed(Types, Who.Combat.Persistent[P].Type))
                {
                    Who.Combat.RemovePersistentDamageAt(P);
                }
            }
        }

        internal static bool TypeListed(string Types, string Type)
        {
            if (string.IsNullOrEmpty(Types) || string.IsNullOrEmpty(Type))
            {
                return false;
            }

            string[] ArrayParts = Types.Split(',');
            for (int P = 0; P < ArrayParts.Length; P++)
            {
                if (ArrayParts[P].Trim() == Type)
                {
                    return true;
                }
            }

            return false;
        }

        internal static void RememberPersistent(PlayerCharacter Target, StrikeRoll Roll, bool Attach)
        {
            if (!Attach || Target == null || Roll == null)
            {
                return;
            }

            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                if (Packet.When == "Persistent")
                {
                    Packet.IgnoresResistance = Roll.ListIgnoredResistanceType.Contains(Packet.Type);
                    AddPersistentPacket(Target, Packet, Roll.IsMagical, Roll.Who);
                }
            }
        }

        // Attaches the persistent damage of a spell on the degree each packet names, or on the spell's own degree for one that names none. Against a save, a basic
        // persistent damage attaches on every degree but a critical success, halved on a success and doubled on a critical failure. The conditions of the degree
        // under the Persistent clock last as long as the first persistent damage attached.
        public static void RememberSpellPersistent(PlayerCharacter Target, StrikeRoll Roll, StrikeDegree Degree, string DefaultWhen)
        {
            foreach (DamagePacket InflictedPacket in Roll.Packets)
            {
                InflictedPacket.IsSpellDamage = true;
            }

            List<RollCondition> ListLinkedCondition = new List<RollCondition>();
            foreach (RollCondition LinkedCondition in Roll.Conditions)
            {
                if (LinkedCondition.Clock == "Persistent" && ConditionMatches(LinkedCondition.When, Degree))
                {
                    ListLinkedCondition.Add(LinkedCondition);
                }
            }

            foreach (DamagePacket SpellPacket in Roll.Packets)
            {
                if (SpellPacket.When != "Persistent")
                {
                    continue;
                }

                int Multiplier = 1;
                int Divisor = 1;
                if (SpellPacket.Basic && Roll.Save.Length > 0)
                {
                    if (Degree == StrikeDegree.Success)
                    {
                        Divisor = 2;
                    }
                    else if (Degree == StrikeDegree.CriticalFailure)
                    {
                        Multiplier = 2;
                    }
                }

                if (AttachesSpellPersistent(SpellPacket, Roll, Degree, DefaultWhen) && AddPersistentPacket(Target, SpellPacket, Roll.IsMagical, Multiplier, Divisor, ListLinkedCondition, Roll.Who))
                {
                    ListLinkedCondition.Clear();
                }
            }
        }

        // A spell's persistent damage attaches on the degree its packet names, or on the spell's own degree for one that names none. Against a save, a basic one
        // attaches on every degree but a critical success.
        private static bool AttachesSpellPersistent(DamagePacket SpellPacket, StrikeRoll Roll, StrikeDegree Degree, string DefaultWhen)
        {
            if (SpellPacket.Basic && Roll.Save.Length > 0)
            {
                return Degree != StrikeDegree.CriticalSuccess;
            }

            string AttachWhen = SpellPacket.PersistentWhen;
            if (AttachWhen.Length == 0)
            {
                AttachWhen = DefaultWhen;
            }

            return ConditionMatches(AttachWhen, Degree);
        }

        // The types of persistent damage a spell inflicts at the degree of its result, as RememberSpellPersistent attaches them.
        public static List<string> GetSpellPersistentTypes(StrikeRoll Roll, StrikeDegree Degree, string DefaultWhen)
        {
            List<string> ListInflictedType = new List<string>();
            foreach (DamagePacket SpellPacket in Roll.Packets)
            {
                if (SpellPacket.When == "Persistent" && AttachesSpellPersistent(SpellPacket, Roll, Degree, DefaultWhen))
                {
                    ListInflictedType.Add(SpellPacket.Type);
                }
            }

            return ListInflictedType;
        }

        // The types of persistent damage a Strike that hits inflicts, as RememberPersistent attaches them.
        public static List<string> GetStrikePersistentTypes(StrikeRoll Roll)
        {
            List<string> ListInflictedType = new List<string>();
            foreach (DamagePacket StrikePacket in Roll.Packets)
            {
                if (StrikePacket.When == "Persistent")
                {
                    ListInflictedType.Add(StrikePacket.Type);
                }
            }

            return ListInflictedType;
        }

        internal static bool AddPersistentPacket(PlayerCharacter Target, DamagePacket Packet, bool IsMagical, PlayerCharacter Source)
        {
            List<RollCondition> ListLinkedCondition = new List<RollCondition>();
            if (Packet.LinkedCondition != null)
            {
                ListLinkedCondition.Add(Packet.LinkedCondition);
            }

            if (AddPersistentPacket(Target, Packet, IsMagical, 1, 1, ListLinkedCondition, Source))
            {
                return true;
            }

            // The creature inflicts again a damage it already inflicted: the condition lasts as long as that one.
            foreach (DamagePacket ExistingPacket in Target.Combat.Persistent)
            {
                if (Packet.LinkedCondition != null && ExistingPacket.Type == Packet.Type && ExistingPacket.Source == Source)
                {
                    Target.Combat.TakeCondition(Packet.LinkedCondition, Source, ExistingPacket);
                }
            }

            return false;
        }

        // The persistent damage replaces a smaller one of its type, and is refused when one as large is there. Its damage each turn is multiplied, then divided;
        // the linked conditions, given by Source, last as long as it.
        internal static bool AddPersistentPacket(PlayerCharacter Target, DamagePacket Packet, bool IsMagical, int Multiplier, int Divisor, List<RollCondition> ListLinkedCondition,
            PlayerCharacter Source)
        {
            if (Target.Combat.IsImmune(Packet.Type))
            {
                EffectImmunity.ReportImmunity(Target, Packet.Type);
                return false;
            }

            int Score = (Packet.Count * Math.Max(1, Packet.Faces) + Packet.Flat) * Multiplier / Divisor;
            for (int P = 0; P < Target.Combat.Persistent.Count; P++)
            {
                DamagePacket Existing = Target.Combat.Persistent[P];
                if (Existing.Type != Packet.Type)
                {
                    continue;
                }
                int ExistingScore = (Existing.Count * Math.Max(1, Existing.Faces) + Existing.Flat) * Existing.Multiplier / Existing.Divisor;
                if (Score <= ExistingScore)
                {
                    return false;
                }
                Target.Combat.RemovePersistentDamageAt(P);
                break;
            }

            DamagePacket Stored = new DamagePacket
            {
                Count = Packet.Count,
                Faces = Packet.Faces,
                Flat = Packet.Flat,
                Type = Packet.Type,
                When = "Persistent",
                IsMagical = IsMagical,
                Multiplier = Multiplier,
                Divisor = Divisor,
                LastsWithCondition = Packet.LastsWithCondition,
                Source = Source,
                IsSpellDamage = Packet.IsSpellDamage,
                IgnoresResistance = Packet.IgnoresResistance,
            };
            Target.Combat.Persistent.Add(Stored);
            foreach (RollCondition LinkedCondition in ListLinkedCondition)
            {
                Target.Combat.TakeCondition(LinkedCondition, Source, Stored);
            }
            if (Target.Combat.PersistentDamageRemaining <= 0)
            {
                Target.Combat.PersistentDamageRemaining = 6;
            }
            return true;
        }

        // The creature dies, as one its dying condition, a hurt or a death effect killed (EncounterDeath).
        public static void Kill(PlayerCharacter Target)
        {
            Target.CurrentHP = 0;
            Target.Combat.TempHP = 0;
            Target.Combat.KnockedOut = false;
            Target.Combat.DyingValue = 0;
            Target.Combat.DyingRecoveryRemaining = 0;
            Target.Combat.Dead = true;
            Target.Orders.EnterIncapacitated();
        }

        // A creature whose death a reaction prevented stays alive: at 0 Hit Points, its dying condition stays one below the value it dies at. One healed meanwhile
        // keeps its Hit Points.
        public static void KeepAlive(PlayerCharacter Target)
        {
            if (Target.CurrentHP > 0)
            {
                return;
            }

            Target.Combat.DyingValue = GetMaximumDying(Target) - 1;
            if (Target.Combat.DyingValue <= 0)
            {
                Target.Combat.DyingValue = 0;
                Target.Combat.KnockedOut = true;
                return;
            }

            Target.Combat.DyingRecoveryRemaining = 6;
        }

        /// <summary>
        /// The natural a creature's check keeps: a condition that gives misfortune on that roll (RollName: Attack, Perception or a skill, CheckEvent.GetRollName) has it
        /// roll a second d20 and keep the worse (RollWithMisfortune). A spell that gives it fortune has it keep the better, or cancels the misfortune.
        /// </summary>
        public static int RollCheckNatural(PlayerCharacter Creature, string RollName, int Natural)
        {
            return RollCheckNatural(Creature, RollName, Natural, string.Empty);
        }

        // ActionName: the action the check is for, which its user can roll twice. Empty for none.
        public static int RollCheckNatural(PlayerCharacter Creature, string RollName, int Natural, string ActionName)
        {
            bool HasMisfortune = EndMisfortuneConditions(Creature, RollName);
            // A fortune it always has comes before one a spell keeps for it.
            bool HasFortune = Creature.Combat.RollsCheckTwice(ActionName) || Creature.ActiveSpells.UseRollFortune(RollName, HasMisfortune);
            if (HasFortune != HasMisfortune && FateTwist.Offer(Creature, HasMisfortune).IsDisrupted)
            {
                return Natural;
            }

            return Creature.ActiveSpells.LimitNatural(RollName, KeepNatural(Creature, Natural, HasFortune, HasMisfortune));
        }

        private static int KeepNatural(PlayerCharacter Creature, int Natural, bool HasFortune, bool HasMisfortune)
        {
            if (HasMisfortune)
            {
                return RollWithMisfortune(Creature, Natural, Natural, HasFortune);
            }

            if (HasFortune)
            {
                return RollWithFortune(Creature, Natural);
            }

            return Natural;
        }

        // The natural a roll keeps under the fortune of a spell: a second roll is made and the better one kept.
        public static int RollWithFortune(PlayerCharacter Creature, int Natural)
        {
            int SecondNatural = RandomHelper.Next(20) + 1;
            ReportFortune(Creature, new CombatLogLine().AddAction("Fortune").AddText(": ").AddCombatant(Creature).AddText(" rolls ").AddNumber(Natural).AddText(" and ")
                .AddNumber(SecondNatural).AddText(" and keeps the better."));
            return Math.Max(Natural, SecondNatural);
        }

        // One of its conditions would give the creature misfortune on the roll.
        public static bool HasMisfortune(PlayerCharacter Creature, string RollName)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (RollNames.Includes(HeldCondition.Misfortune, RollName))
                {
                    return true;
                }
            }

            return false;
        }

        // Ends the conditions that give the creature misfortune on the roll until its next such roll; one can last for all its rolls. Returns whether one gave it.
        public static bool EndMisfortuneConditions(PlayerCharacter Creature, string RollName)
        {
            bool HasMisfortune = false;
            for (int C = Creature.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition HeldCondition = Creature.Combat.Conditions[C];
                if (RollNames.Includes(HeldCondition.Misfortune, RollName))
                {
                    HasMisfortune = true;
                    if (!HeldCondition.MisfortuneLasts)
                    {
                        Creature.Combat.EndCondition(HeldCondition);
                    }
                }
            }

            return HasMisfortune;
        }

        /// <summary>
        /// The natural a roll keeps under a misfortune, from a condition or from fate twisted against an attack: a fortune that changed the roll cancels it and the
        /// first roll stands; otherwise a second roll is made and the worse one kept. Misfortunes don't stack: one roll, however many apply.
        /// </summary>
        public static int RollWithMisfortune(PlayerCharacter Creature, int Natural, int RolledNatural, bool UsesFortune)
        {
            if (UsesFortune)
            {
                ReportFortune(Creature, new CombatLogLine().AddAction("Misfortune").AddText(" cancels ").AddCombatant(Creature).AddText("'s fortune."));
                return RolledNatural;
            }

            int SecondNatural = RandomHelper.Next(20) + 1;
            ReportFortune(Creature, new CombatLogLine().AddAction("Misfortune").AddText(": ").AddCombatant(Creature).AddText(" rolls ").AddNumber(Natural).AddText(" and ")
                .AddNumber(SecondNatural).AddText(" and keeps the worse."));
            return Math.Min(Natural, SecondNatural);
        }

        // In a fight, its log tells the fortune or the misfortune. A check rolled outside a fight, as studying a spell, tells nothing.
        public static void ReportFortune(PlayerCharacter Creature, CombatLogLine Line)
        {
            if (Creature.Combat.CombatEncounter != null)
            {
                Creature.Combat.CombatEncounter.Fight.ReportOutcome(Line);
            }
        }

        // The check of a creature that tries to counteract an effect with its magic.
        public static StrikeDegree RollCounteractCheck(PlayerCharacter Creature, int Modifier, int DifficultyClass)
        {
            return PracticeMath.Degree(RollCheckNatural(Creature, "Counteract", RandomHelper.Next(20) + 1), Modifier, 0, DifficultyClass);
        }

        // The degree of a check, whose natural 1 can be only a 1 (CharacterActiveSpells.SteadiesRoll).
        public static StrikeDegree GetCheckDegree(PlayerCharacter Creature, string RollName, int Natural, int Bonus, int Penalty, int DC)
        {
            if (Natural == 1 && Creature.ActiveSpells.SteadiesRoll(RollName))
            {
                return PracticeMath.Degree(Natural + 1, Bonus - 1, Penalty, DC);
            }

            return PracticeMath.Degree(Natural, Bonus, Penalty, DC);
        }

        /// <summary>
        /// A creature's check against one DC, an attack roll, a Perception check or a skill check (SkillName for a skill check): its natural is kept as its misfortune says
        /// (RollCheckNatural), and in a fight the other creatures are asked about its result (Check Result). Returns its degree.
        /// </summary>
        public static StrikeDegree RollCheck(PlayerCharacter Creature, CheckEvent.CheckKinds Kind, string SkillName, int Natural, int Bonus, int Penalty, int DC)
        {
            return RollCheck(Creature, null, Kind, SkillName, Natural, Bonus, Penalty, DC, string.Empty);
        }

        // ActionName: the action the check is for when it is one against a creature, the opponent, as Trip (CheckEvent). The opponent is null for another check.
        public static StrikeDegree RollCheck(PlayerCharacter Creature, PlayerCharacter Opponent, CheckEvent.CheckKinds Kind, string SkillName, int Natural, int Bonus, int Penalty,
            int DC, string ActionName)
        {
            string RollName = CheckEvent.GetRollName(Kind, SkillName);
            if (Kind == CheckEvent.CheckKinds.Skill && Creature.Combat.AssuredChecks.IsUsedFor(SkillName, Bonus, Penalty, DC))
            {
                Creature.Combat.AssuredChecks.Take(SkillName);
                StrikeDegree SureDegree = Creature.Combat.AssuredChecks.GetDegree(SkillName, DC);
                return OfferCheckDegree(Creature, Opponent, Kind, SkillName, Creature.Combat.GetImprovedDegree(ActionName, SkillName, SureDegree), ActionName);
            }

            bool HasMisfortune = EndMisfortuneConditions(Creature, RollName);
            bool HasFortune = Creature.Combat.RollsCheckTwice(ActionName) || Creature.ActiveSpells.UseRollFortune(RollName, HasMisfortune) || Creature.ActiveSpells.UseTurnFate(Opponent);
            bool IsTwisted = HasMisfortune || HasFortune;
            if (HasFortune != HasMisfortune)
            {
                FateTwist Twist = FateTwist.Offer(Creature, HasMisfortune);
                Bonus += Twist.CircumstanceBonus;
                if (Twist.IsDisrupted)
                {
                    HasFortune = false;
                    HasMisfortune = false;
                }
            }

            int KeptNatural = Creature.ActiveSpells.LimitNatural(RollName, KeepNatural(Creature, Natural, HasFortune, HasMisfortune));
            StrikeDegree Degree = GetCheckDegree(Creature, RollName, KeptNatural, Bonus, Penalty, DC);
            SpellReroll Reroll = null;
            if (!IsTwisted && Degree < StrikeDegree.Success)
            {
                Reroll = Creature.ActiveSpells.RerollNumber(RollName, KeptNatural);
                if (Reroll != null)
                {
                    KeptNatural = Reroll.Natural;
                    Degree = PracticeMath.Degree(KeptNatural, Bonus, Penalty, DC);
                }
            }

            // A failed check without a fortune can be rolled again by a reaction of the creature.
            if (Reroll == null && !IsTwisted)
            {
                CheckEvent RolledCheck = new CheckEvent(Creature, Kind, SkillName, Degree, ActionName);
                RolledCheck.Opponent = Opponent;
                RolledCheck.DifficultyClass = DC;
                RolledCheck.Natural = KeptNatural;
                RolledCheck.Bonus = Bonus;
                RolledCheck.Penalty = Penalty;
                DefensiveRollChoice OwnReroll = RerollFailedCheck(RolledCheck, KeptNatural);
                if (OwnReroll != null && OwnReroll.SureNatural > 0)
                {
                    Degree = PracticeMath.Degree(OwnReroll.SureNatural, Creature.Combat.AssuredChecks.GetBonus(SkillName), 0, DC);
                }
                else if (OwnReroll != null && OwnReroll.SoftensCriticalFailure)
                {
                    Degree = StrikeDegree.Failure;
                }
                else if (OwnReroll != null)
                {
                    KeptNatural = OwnReroll.SelectedNatural;
                    Bonus += OwnReroll.CircumstanceBonus + OwnReroll.GetAddedStatusBonus(Creature, RollName);
                    Degree = PracticeMath.Degree(KeptNatural, Bonus, Penalty, DC);
                }
            }

            if (Reroll != null && Reroll.IsCriticalFailure)
            {
                Degree = StrikeDegree.CriticalFailure;
            }
            else if (Kind == CheckEvent.CheckKinds.Skill && Degree < StrikeDegree.Success)
            {
                StrikeDegree NudgedDegree = PracticeMath.Degree(KeptNatural, Bonus + Creature.ActiveSpells.GetRollNudge(SkillName), Penalty, DC);
                if (NudgedDegree > Degree)
                {
                    Degree = NudgedDegree;
                    Creature.ActiveSpells.SpendRollNudge(SkillName);
                }
            }

            StrikeDegree FinalDegree = Creature.Combat.GetImprovedDegree(ActionName, SkillName, Degree);
            if (Opponent != null)
            {
                FinalDegree = Opponent.Combat.GetOpponentDegree(ActionName, FinalDegree);
            }

            return OfferCheckDegree(Creature, Opponent, Kind, SkillName, FinalDegree, ActionName);
        }

        // The creatures are asked about the result of the check. Returns its degree.
        private static StrikeDegree OfferCheckDegree(PlayerCharacter Creature, PlayerCharacter Opponent, CheckEvent.CheckKinds Kind, string SkillName, StrikeDegree Degree, string ActionName)
        {
            CheckEvent MadeCheck = new CheckEvent(Creature, Kind, SkillName, Degree, ActionName);
            MadeCheck.Opponent = Opponent;
            OfferCheckResult(MadeCheck);
            return Degree;
        }

        // In a fight, a creature that fails a Perception check or a skill check uses its reaction to roll it again. Null for another roll or without a reaction for it.
        public static DefensiveRollChoice RerollFailedCheck(CheckEvent RolledCheck, int Natural)
        {
            OverworldEncounter Encounter = RolledCheck.Creature.Combat.CombatEncounter;
            if (Encounter == null || RolledCheck.Kind == CheckEvent.CheckKinds.Attack || RolledCheck.Degree >= StrikeDegree.Success)
            {
                return null;
            }

            return Encounter.Fight.RerollCheck(RolledCheck, Natural);
        }

        // In a fight, the creatures are asked about the result of the creature's check (Check Result). The spells that lasted until that check end.
        public static void OfferCheckResult(CheckEvent Check)
        {
            Check.Creature.ActiveSpells.EndSpellsForRoll(CheckEvent.GetRollName(Check.Kind, Check.SkillName));
            if (Check.Kind == CheckEvent.CheckKinds.Skill && Check.Opponent != null)
            {
                Check.Creature.ActiveSpells.UseNextRollModifiers(Check.SkillName, Check.Opponent);
            }

            if (Check.Creature.Combat.CombatEncounter != null)
            {
                Skirmish Fight = Check.Creature.Combat.CombatEncounter.Fight;
                Fight.OfferCheckResult(Check);
                PlayerCharacter CheckOpponent = Check.Opponent;
                if (CheckOpponent == null)
                {
                    CheckOpponent = Check.Creature;
                }

                TraitMoment.PlayCheck(Fight, CheckOpponent, LifeSimRequirement.MadeCheckRequirementName, Check);
            }
        }

        // The dying value at which the creature dies: 4, or more for one that is hard to kill, lowered by the doomed condition.
        public static int GetRecoveryDifficulty(PlayerCharacter Who)
        {
            int DyingValue = Who.Combat.DyingValue;
            if (Who.Combat.RecoversSteadily)
            {
                DyingValue = 0;
            }

            return 10 + DyingValue - Who.Combat.RecoveryDifficultyReduction;
        }

        public static int GetMaximumDying(PlayerCharacter Target)
        {
            return Math.Max(1, 4 + Target.Combat.AddedDyingLimit - Math.Max(0, ConditionRules.GetDyingThresholdReduction(Target)));
        }

        // The highest wounded value of the creature: one more would kill it as soon as it falls.
        public static int GetMaximumWounded(PlayerCharacter Target)
        {
            return 3 + Target.Combat.AddedDyingLimit;
        }

        // In a fight, the creature takes the hurt with the reactions to it (Skirmish.Hurt); out of one, at once. Returns the damage it deals.
        public static int Hurt(PlayerCharacter Target, int Damage, bool Nonlethal, PlayerCharacter Source)
        {
            if (Target.Combat.CombatEncounter != null)
            {
                return Target.Combat.CombatEncounter.Fight.Hurt(Target, Damage, Nonlethal, Source);
            }

            return ApplyHurt(Target, Damage, Nonlethal);
        }

        internal static int ApplyHurt(PlayerCharacter Target, int Damage)
        {
            return ApplyHurt(Target, Damage, false, 1);
        }

        internal static int ApplyHurt(PlayerCharacter Target, int Damage, bool Nonlethal)
        {
            return ApplyHurt(Target, Damage, Nonlethal, 1);
        }

        internal static int ApplyHurt(PlayerCharacter Target, int Damage, bool Nonlethal, int DyingIncrease, int HardnessDivisor = 1)
        {
            return ApplyHurt(Target, Damage, Nonlethal, DyingIncrease, HardnessDivisor, true);
        }

        // Out of a fight, the creature takes the hurt at once, and dies of it when it would. In a fight, Skirmish.Hurt asks the creatures about it first.
        // AllowsDamageFlatCheck is false for damage that gives no flat check to end conditions such as confused. Returns the damage dealt past its hardness.
        internal static int ApplyHurt(PlayerCharacter Target, int Damage, bool Nonlethal, int DyingIncrease, int HardnessDivisor, bool AllowsDamageFlatCheck)
        {
            if (Target == null || Target.Combat.Dead)
            {
                return 0;
            }

            HurtEvent TakenHurt = new HurtEvent(Target, null, Damage, Nonlethal, DyingIncrease, HardnessDivisor, AllowsDamageFlatCheck, false);
            TakeHurt(TakenHurt);
            if (TakenHurt.DeathCause != CreatureDeath.DeathCauses.None)
            {
                Kill(Target);
            }

            return TakenHurt.DamageDealt;
        }

        // The damage left once the creature's Hardness took its share: its own less what the spells on it take from it, unless the hurt ignores that much.
        // Nothing hurts a weapon that fights on its own.
        public static int GetDamageAfterHardness(HurtEvent Hurt)
        {
            if (Hurt.Target.Combat.FreedWeapon != null)
            {
                return 0;
            }

            int Hardness = GetHardness(Hurt.Target);
            if (Hardness <= Hurt.IgnoredHardness)
            {
                return Math.Max(0, Hurt.Damage);
            }

            return Math.Max(0, Hurt.Damage - Hardness / Math.Max(1, Hurt.HardnessDivisor));
        }

        public static int GetHardness(PlayerCharacter Creature)
        {
            return Math.Max(0, Creature.Combat.Hardness - Creature.ActiveSpells.GetPenalty("Untyped", CharacterActiveSpells.HardnessRoll));
        }

        // True when the hurt would bring the creature from above 0 Hit Points to 0, which a reaction can still prevent (EncounterHurt).
        public static bool WouldReduceToZeroHitPoints(HurtEvent Hurt)
        {
            PlayerCharacter Target = Hurt.Target;
            int Damage = GetDamageAfterHardness(Hurt);
            if (Target.Combat.Dead || Target.CurrentHP <= 0 || Damage <= 0 || Hurt.MinimumHitPoints > 0)
            {
                return false;
            }

            return IsMassiveDamage(Target, Damage, Hurt.Nonlethal) || GetHitPointDamage(Hurt) >= Target.CurrentHP;
        }

        // The Hit Points the hurt takes once the creature's temporary ones took their share, less what the same effect already took from the creature that shares them.
        private static int GetHitPointDamage(HurtEvent Hurt)
        {
            int Damage = Math.Max(0, GetDamageAfterHardness(Hurt) - Hurt.Target.Combat.TempHP);
            return Math.Max(0, Damage - Hurt.Target.Vitality.GetAlreadyCounted(Hurt.Target, Hurt.SourceSpell, false));
        }

        // What would kill the creature the hurt brings to 0 Hit Points or hurts there: twice its maximum Hit Points at once, a death effect, a creature of the bestiary
        // at 0 Hit Points (PF2e, GM Core), or its dying condition reaching the value it dies at. None when the hurt kills nothing.
        public static CreatureDeath.DeathCauses GetDeathCause(HurtEvent Hurt)
        {
            PlayerCharacter Target = Hurt.Target;
            int Damage = GetDamageAfterHardness(Hurt);
            bool WasAlive = Target.CurrentHP > 0;
            if (Target.Combat.Dead || Damage <= 0 || (WasAlive && Hurt.MinimumHitPoints > 0))
            {
                return CreatureDeath.DeathCauses.None;
            }

            if (IsMassiveDamage(Target, Damage, Hurt.Nonlethal))
            {
                return CreatureDeath.DeathCauses.MassiveDamage;
            }

            if ((WasAlive && GetHitPointDamage(Hurt) < Target.CurrentHP) || Hurt.Nonlethal)
            {
                return CreatureDeath.DeathCauses.None;
            }

            PlayerCharacter FallingCreature = Target.Vitality.Holder;
            if (Hurt.KillsAtZeroHitPoints && FallingCreature == Target)
            {
                return CreatureDeath.DeathCauses.KillingEffect;
            }

            if (FallingCreature.Combat.Creature != null)
            {
                return CreatureDeath.DeathCauses.ZeroHitPoints;
            }

            if (GetDyingAfterHurt(FallingCreature, Hurt.DyingIncrease, WasAlive) >= GetMaximumDying(FallingCreature))
            {
                return CreatureDeath.DeathCauses.Dying;
            }

            return CreatureDeath.DeathCauses.None;
        }

        private static bool IsMassiveDamage(PlayerCharacter Target, int Damage, bool Nonlethal)
        {
            return !Nonlethal && Target.MaxHP > 0 && (long)Damage >= (long)Target.MaxHP * 2;
        }

        // The dying value of a creature the lethal hurt brings to 0 Hit Points or hurts there: the increase plus its wounded value when it falls, the increase added
        // when it is dying already, 1 plus its wounded value when it was unconscious without dying.
        private static int GetDyingAfterHurt(PlayerCharacter Target, int DyingIncrease, bool WasAlive)
        {
            if (WasAlive)
            {
                return Math.Max(1, DyingIncrease) + Math.Max(0, Target.Combat.Wounded);
            }

            if (Target.Combat.DyingValue > 0)
            {
                return Target.Combat.DyingValue + Math.Max(1, DyingIncrease);
            }

            return 1 + Math.Max(0, Target.Combat.Wounded);
        }

        /// <summary>
        /// The creature takes the hurt: its hardness, then its temporary Hit Points take their share, and its Hit Points never go below the minimum a reaction left it.
        /// Brought to 0 Hit Points, it is knocked out by nonlethal damage or gains the dying condition. One the hurt would kill is left alive at the dying value it dies
        /// at: the hurt says what would kill it (DeathCause), and the caller kills it (Kill) or keeps it alive (KeepAlive).
        /// </summary>
        public static void TakeHurt(HurtEvent Hurt)
        {
            PlayerCharacter Target = Hurt.Target;
            int Damage = GetDamageAfterHardness(Hurt);
            Hurt.IsTaken = true;
            if (Target.Combat.Dead || Damage <= 0)
            {
                return;
            }

            bool WasAlive = Target.CurrentHP > 0;
            Hurt.DeathCause = GetDeathCause(Hurt);
            // The one whose Hit Points they are.
            PlayerCharacter FallingCreature = Target.Vitality.Holder;
            int DyingAfterHurt = GetDyingAfterHurt(FallingCreature, Hurt.DyingIncrease, WasAlive);
            Target.Combat.EndConditionsOnDamage(Hurt.AllowsDamageFlatCheck);
            Hurt.DamageDealt = Damage;
            if (Hurt.Source != null && Damage > 0)
            {
                Hurt.Source.Combat.NoteHurt(Target);
                IllusionExamination.NoteImageHurt(Hurt.Source, Target, Damage);
            }

            if (Hurt.DeathCause == CreatureDeath.DeathCauses.MassiveDamage)
            {
                Target.Combat.TempHP = 0;
                Hurt.ReducedToZeroHitPoints = WasAlive;
                HoldDeath(FallingCreature);
                return;
            }

            int Left = Damage;
            if (Target.Combat.TempHP > 0)
            {
                int Soak = Math.Min(Target.Combat.TempHP, Left);
                Target.Combat.TempHP -= Soak;
                Left -= Soak;
                if (Target.Combat.TempHP == 0)
                {
                    Target.ActiveSpells.EndSpellsWithoutTemporaryHitPoints();
                }
            }

            Left = Target.Vitality.CountOnce(Target, Hurt.SourceSpell, false, Left);
            if (WasAlive && Hurt.MinimumHitPoints > 0)
            {
                int DamageLimit = Math.Max(0, Target.CurrentHP - Hurt.MinimumHitPoints);
                Hurt.AbsorbedDamage = Math.Max(0, Left - DamageLimit);
                Left = Math.Min(Left, DamageLimit);
            }

            if (Hurt.Nonlethal && WasAlive && Left >= Target.CurrentHP)
            {
                Target.CurrentHP = 0;
                FallingCreature.Combat.KnockedOut = true;
                FallingCreature.Combat.DyingValue = 0;
                Hurt.ReducedToZeroHitPoints = true;
                FallingCreature.Orders.EnterIncapacitated();
                return;
            }

            Target.CurrentHP = Math.Max(0, Target.CurrentHP - Left);
            if (Target.CurrentHP > 0 || Hurt.Nonlethal)
            {
                return;
            }

            Hurt.ReducedToZeroHitPoints = WasAlive;
            if (Hurt.DeathCause != CreatureDeath.DeathCauses.None)
            {
                HoldDeath(FallingCreature);
                return;
            }

            FallingCreature.Combat.KnockedOut = false;
            if (WasAlive || FallingCreature.Combat.DyingValue == 0)
            {
                FallingCreature.Combat.DyingRecoveryRemaining = 6;
            }

            FallingCreature.Combat.DyingValue = DyingAfterHurt;
            FallingCreature.Combat.HasBeenDying = true;
            FallingCreature.Orders.EnterIncapacitated();
        }

        // A creature the hurt would kill stays at 0 Hit Points, its dying condition at the value it dies at, until it dies or a reaction keeps it alive.
        private static void HoldDeath(PlayerCharacter Target)
        {
            Target.CurrentHP = 0;
            Target.Combat.KnockedOut = false;
            Target.Combat.DyingValue = GetMaximumDying(Target);
            Target.Combat.HasBeenDying = true;
            Target.Combat.DyingRecoveryRemaining = 0;
            Target.Orders.EnterIncapacitated();
        }

        internal static void RecoverFromDying(PlayerCharacter Target)
        {
            if (Target == null || Target.Combat.DyingValue <= 0)
            {
                return;
            }

            Stabilize(Target);
        }

        // Spends the first ability left that keeps the creature from being more wounded as it stops dying. False when it has none.
        private static bool SparesWound(PlayerCharacter Target)
        {
            foreach (string SparedWoundName in Target.Combat.ListSparedWoundName)
            {
                if (!Target.Combat.HasAbilityCooldown(SparedWoundName))
                {
                    Target.Combat.StartAbilityCooldown(SparedWoundName, DayRounds, DayHours);
                    return true;
                }
            }

            return false;
        }

        internal static void Stabilize(PlayerCharacter Target)
        {
            if (Target == null)
            {
                return;
            }

            Target.Combat.DyingValue = 0;
            Target.Combat.DyingRecoveryRemaining = 0;
            if (!SparesWound(Target))
            {
                Target.Combat.Wounded = Math.Min(GetMaximumWounded(Target), Target.Combat.Wounded + 1);
            }

            if (Target.CurrentHP <= 0)
            {
                Target.Combat.KnockedOut = true;
            }
        }

        /// <summary>
        /// The dying creature's recovery check, a flat check against 10 plus its dying value, less for a tough one: the value goes down by 1 on a success and 2 on a critical success, up by 1
        /// on a failure and 2 on a critical failure. At 0 the creature stabilizes. At the value it dies at, it stays there: its death is held for the reactions to it
        /// (Skirmish.StartDeath). Returns the line that tells the outcome.
        /// </summary>
        public static string RollRecoveryCheck(PlayerCharacter Who, int Natural)
        {
            if (Who.Combat.Dead || Who.Combat.DyingValue <= 0)
            {
                return string.Empty;
            }

            StrikeDegree Degree = PracticeMath.Degree(Natural, 0, 0, GetRecoveryDifficulty(Who));
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                Who.Combat.DyingValue -= 2;
            }
            else if (Degree == StrikeDegree.Success)
            {
                Who.Combat.DyingValue--;
            }
            else if (Degree == StrikeDegree.CriticalFailure)
            {
                Who.Combat.DyingValue += 2;
            }
            else
            {
                Who.Combat.DyingValue++;
            }

            if (Who.Combat.DyingValue <= 0)
            {
                Stabilize(Who);
                return Who.Name + " stabilizes.";
            }

            int MaximumDying = GetMaximumDying(Who);
            if (Who.Combat.DyingValue >= MaximumDying)
            {
                Who.Combat.DyingValue = MaximumDying;
                Who.Combat.DyingRecoveryRemaining = 0;
                return Who.Name + "'s dying condition reaches " + MaximumDying + ".";
            }

            return Who.Name + " remains dying (" + Who.Combat.DyingValue + ").";
        }

        internal static bool IsNonlethal(StrikeRoll Roll, string When, string AdditionalWhen, int BasicMode)
        {
            if (Roll == null)
            {
                return false;
            }

            bool Found = false;
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                if (Packet.When != When && Packet.When != AdditionalWhen)
                {
                    continue;
                }

                if (BasicMode == 1 && !Packet.Basic || BasicMode == 2 && Packet.Basic)
                {
                    continue;
                }

                Found = true;
                if (!Packet.Nonlethal)
                {
                    return false;
                }
            }

            return Found;
        }

        internal static void RunDamage(List<Trait> Traits, StrikeRoll Roll)
        {
            if (Traits == null)
            {
                return;
            }

            foreach (Trait ActiveTrait in Traits)
            {
                RunDamage(ActiveTrait, Roll);
            }
        }

        internal static void RunDamage(Trait DamageTrait, StrikeRoll Roll)
        {
            if (DamageTrait == null)
            {
                return;
            }

            ActivateStrikeSkills(DamageTrait.ListActiveSkill, Roll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
        }

        // Runs every skill that acts on a Strike at one of its moments: those of the weapon's traits, of the attacker's combat traits, feats and class, of the spells
        // that affect the attacker, then of the traits the Strike got since, as the runes one of those spells put on the weapon.
        // Target is the creature the Strike is made at, or the one that took its hit. Null for a Strike at a thing.
        public static void PlayStrikeMoment(Skirmish Fight, PlayerCharacter Target, StrikeRoll Roll, string MomentRequirementName)
        {
            PlayerCharacter Attacker = Roll.Who;
            PlayTraitStrikeMoment(Roll.Weapon.ListTraits, Fight, Target, Roll, MomentRequirementName);
            PlayTraitStrikeMoment(Attacker.GetActingTraits(Roll.AIPreviewedSpell), Fight, Target, Roll, MomentRequirementName);
            PlaySharedTraitStrikeMoment(Attacker, Fight, Target, Roll, MomentRequirementName);
            foreach (Feat ActiveFeat in Attacker.ListFeat)
            {
                ActivateStrikeMomentSkills(ActiveFeat.ListActiveSkill, Fight, Target, Roll, MomentRequirementName);
            }

            foreach (Feat GrantedFeat in Attacker.ActiveSpells.GetGrantedFeats())
            {
                ActivateStrikeMomentSkills(GrantedFeat.ListActiveSkill, Fight, Target, Roll, MomentRequirementName);
            }

            Attacker.ActiveSpells.PlayStrikeMoment(Fight, Target, Roll, MomentRequirementName);
            PlayTraitStrikeMoment(Roll.ListAddedTrait, Fight, Target, Roll, MomentRequirementName);
        }

        // The traits other creatures share with the attacker, without those it has.
        private static void PlaySharedTraitStrikeMoment(PlayerCharacter Attacker, Skirmish Fight, PlayerCharacter Target, StrikeRoll Roll, string MomentRequirementName)
        {
            foreach (Trait SharedTrait in Attacker.ActiveSpells.GetSharedTraits())
            {
                if (!Attacker.HasCreatureTrait(SharedTrait.AssetPath))
                {
                    ActivateStrikeMomentSkills(SharedTrait.ListActiveSkill, Fight, Target, Roll, MomentRequirementName);
                }
            }
        }

        public static void PlayTraitStrikeMoment(List<Trait> ListTrait, Skirmish Fight, PlayerCharacter Target, StrikeRoll Roll, string MomentRequirementName)
        {
            if (ListTrait == null)
            {
                return;
            }

            foreach (Trait ActiveTrait in ListTrait)
            {
                if (ActiveTrait != null)
                {
                    ActivateStrikeMomentSkills(ActiveTrait.ListActiveSkill, Fight, Target, Roll, MomentRequirementName);
                }
            }
        }

        // The skills of one source act at a moment of a Strike, for the attacker and against its target.
        public static void ActivateStrikeMomentSkills(List<BaseAutomaticSkill> ListStrikeSkill, Skirmish Fight, PlayerCharacter Target, StrikeRoll Roll, string MomentRequirementName)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            foreach (BaseAutomaticSkill ActiveSkill in ListStrikeSkill)
            {
                // Written before each skill: an effect can start another strike.
                BattleContext.Self = Roll.Who;
                BattleContext.Opponent = Target;
                BattleContext.Roll = Roll;
                BattleContext.Fight = Fight;
                ActiveSkill.AddSkillEffectsToTarget(MomentRequirementName);
            }
        }

        // The skills of a weapon's traits on their own, for a roll with no fight around it.
        private static void ActivateStrikeSkills(List<BaseAutomaticSkill> ListStrikeSkill, StrikeRoll Roll, string RequirementName)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            foreach (BaseAutomaticSkill ActiveSkill in ListStrikeSkill)
            {
                // Written before each skill: an effect can run another strike roll.
                BattleContext.Self = Roll.Who;
                BattleContext.Opponent = null;
                BattleContext.Roll = Roll;
                ActiveSkill.AddSkillEffectsToTarget(RequirementName);
            }
        }

        internal static void RunTraits(List<Trait> Traits, StrikeRoll Roll)
        {
            if (Traits == null)
            {
                return;
            }

            for (int T = 0; T < Traits.Count; T++)
            {
                Trait Trait = Traits[T];
                if (Trait == null)
                {
                    continue;
                }

                ActivateStrikeSkills(Trait.ListActiveSkill, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            }
        }

        internal static Weapon CopyWeapon(Weapon Source)
        {
            if (Source == null)
            {
                return null;
            }

            Weapon Copy = new Weapon();
            Copy.Name = Source.Name;
            Copy.Damage = Source.Damage;
            Copy.DamageType = Source.DamageType;
            Copy.ConfiguredDamageType = Source.ConfiguredDamageType;
            Copy.WeaponType = Source.WeaponType;
            Copy.WeaponCategory = Source.WeaponCategory;
            Copy.WeaponGroup = Source.WeaponGroup;
            Copy.GroupName = Source.GroupName;
            Copy.HandType = Source.HandType;
            Copy.NearRange = Source.NearRange;
            Copy.FarRange = Source.FarRange;
            Copy.Reload = Source.Reload;
            Copy.Material = Source.Material;
            Copy.TechniqueName = Source.GetTechnique().Name;
            Copy.ListTraits = Source.ListTraits;
            if (Source.ListTraitsRelativePath != null)
            {
                Copy.ListTraitsRelativePath.AddRange(Source.ListTraitsRelativePath);
            }
            return Copy;
        }

        internal static List<Weapon> WeaponsOf(PlayerCharacter Who)
        {
            List<Weapon> ListHands = new List<Weapon>();
            if (Who != null && Who.Combat.ListWeapon != null && Who.Combat.ListWeapon.Count > 0)
            {
                ListHands.AddRange(Who.Combat.ListWeapon);
                return ListHands;
            }

            if (Who != null && Who.Combat.Weapon != null)
            {
                ListHands.Add(Who.Combat.Weapon);
            }

            if (Who != null && Who.Combat.OtherWeapon != null && Who.Combat.OtherWeapon != Who.Combat.Weapon)
            {
                ListHands.Add(Who.Combat.OtherWeapon);
            }

            return ListHands;
        }

        internal static string DegreeName(StrikeDegree Degree)
        {
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                return "critical success";
            }

            if (Degree == StrikeDegree.Success)
            {
                return "success";
            }

            if (Degree == StrikeDegree.CriticalFailure)
            {
                return "critical failure";
            }

            return "failure";
        }

    }
}
