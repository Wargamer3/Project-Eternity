using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifeSimCombatOperations
    {
        public static int ApplyHurt(PlayerCharacter Target, int Damage)
        {
            return FightRoll.ApplyHurt(Target, Damage);
        }

        public static void RunTraits(List<Trait> ListTrait, StrikeRoll Roll)
        {
            FightRoll.RunTraits(ListTrait, Roll);
        }

        public static void RunDamage(Trait DamageTrait, StrikeRoll Roll)
        {
            FightRoll.RunDamage(DamageTrait, Roll);
        }

        public static void ApplyDamage(PlayerCharacter Target, string DamageType, int Damage, bool Nonlethal = false)
        {
            FightRoll.ApplyHurt(Target, FightRoll.ApplyResistance(Target, DamageType, Damage, null, 0, 0), Nonlethal);
        }

        public static int GetDamageAfterResistance(PlayerCharacter Target, string DamageType, int Damage)
        {
            return FightRoll.ApplyResistance(Target, DamageType, Damage, null, 0, 0);
        }

        public static bool AddPersistentDamage(PlayerCharacter Target, DamagePacket Packet)
        {
            return FightRoll.AddPersistentPacket(Target, Packet, Packet.IsMagical);
        }

        public static bool TryBeginRealTimeStrike(PlayerCharacter Attacker, PlayerCharacter Target, double Seconds, out string Result)
        {
            return TryBeginRealTimeStrike(Attacker, Target, Seconds, out Result, out StrikeDegree? Degree);
        }

        internal static bool TryBeginRealTimeStrike(PlayerCharacter Attacker, PlayerCharacter Target, double Seconds, out string Result, out StrikeDegree? Degree)
        {
            Degree = null;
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
            Degree = Field.LastDegree;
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

    internal static class FightRoll
    {
        internal static bool FailsFlatCheck(Skirmish Field, PlayerCharacter Attacker, PlayerCharacter Target, bool IgnoreConcealment = false)
        {
            if (Field == null || Attacker == null || Target == null)
            {
                return false;
            }

            int DC = Math.Max(EncounterSight.GetFlatCheckDifficulty(Field, Attacker, Target, IgnoreConcealment), BattleCondition.GetSightCheck(Attacker.Combat.Conditions, IgnoreConcealment));
            return FailsFlatCheckAgainst(Field, Attacker, DC);
        }

        // An attack also asks the flat check its target's spells give against the attacks of its range, as a cloak of mist that has the target treated as hidden
        // from ranged attacks. Ignoring concealment doesn't ignore it.
        internal static bool FailsAttackFlatCheck(Skirmish Field, PlayerCharacter Attacker, PlayerCharacter Target, bool IgnoreConcealment, bool IsRanged)
        {
            if (Field == null || Attacker == null || Target == null)
            {
                return false;
            }

            int DC = Math.Max(EncounterSight.GetFlatCheckDifficulty(Field, Attacker, Target, IgnoreConcealment), BattleCondition.GetSightCheck(Attacker.Combat.Conditions, IgnoreConcealment));
            return FailsFlatCheckAgainst(Field, Attacker, Math.Max(DC, Target.ActiveSpells.GetAttackFlatCheck(IsRanged)));
        }

        private static bool FailsFlatCheckAgainst(Skirmish Field, PlayerCharacter Attacker, int DC)
        {
            if (DC <= 0 || (Attacker.Combat.SeesConcealed && DC <= 5))
            {
                return false;
            }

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
            return Flat < DC;
        }

        // The flat check its conditions ask before an action with one of the traits, such as an auditory action while deafened. True when the action is lost.
        internal static bool FailsTraitFlatCheck(Skirmish Field, PlayerCharacter Character, List<string> ListActionTrait)
        {
            int DC = ConditionRules.GetTraitFlatCheck(Character, ListActionTrait);
            if (DC <= 0)
            {
                return false;
            }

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
            return Flat < DC;
        }

        internal static bool FailsCastCheck(Skirmish Field, PlayerCharacter SpellUser)
        {
            if (Field == null || SpellUser == null)
            {
                return false;
            }

            int DC = SpellUser.Combat.CastCheckDC();
            if (DC <= 0)
            {
                return false;
            }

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
            return Flat < DC;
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
                if (!ConditionMatches(Condition.When, Degree) || Condition.Clock == "Persistent")
                {
                    continue;
                }

                Target.Combat.TakeCondition(Condition, Source);
            }
        }

        internal static bool ConditionMatches(string When, StrikeDegree Degree)
        {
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
            int Total = SumWhen(Roll, "Hit", DieFace, Degree == StrikeDegree.CriticalSuccess, 2) + Roll.WeaponSpecializationDamage + Roll.CircumstanceDamageBonus;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                Total += SumWhen(Roll, "Critical", DieFace, false, 2) + Roll.WeaponSpecializationDamage + Roll.CircumstanceDamageBonus;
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

                Total += PacketAmount(Packet, DieFace, Double, Roll.ListDamageDetail);
            }

            return Total;
        }

        internal static Dictionary<string, int> RollSaveDamage(StrikeRoll Roll, string When, int DieFace)
        {
            bool Basic = HasBasic(Roll);
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>();
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                if (Packet.When != When || (Basic && !Packet.Basic))
                {
                    continue;
                }

                int Damage = PacketAmount(Packet, DieFace, false);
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

        // The damage a spell's save deals to the creature by type at the degree of its result, before its defenses: the damage rolled for every creature,
        // as the degree says, basic or not, and the damage of the degree itself.
        internal static Dictionary<string, int> GetSavedDamageByType(StrikeRoll Roll, Dictionary<string, int> DicDamageByType, SavingThrowResult SaveResult)
        {
            bool Basic = HasBasic(Roll);
            StrikeDegree Degree = SaveResult.Degree;
            Dictionary<string, int> DicSavedDamage = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                int Damage = ActiveDamage.Value;
                if (Basic)
                {
                    Damage = BasicAmount(Damage, Degree);
                }
                else if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
                {
                    Damage = 0;
                }
                else if (Degree == StrikeDegree.CriticalFailure)
                {
                    Damage *= 2;
                }

                AddDamage(DicSavedDamage, ActiveDamage.Key, Damage / SaveResult.DamageDivisor);
            }

            foreach (DamagePacket DegreePacket in Roll.Packets)
            {
                if (DegreePacket.When != "Hit" && DegreePacket.When != "Persistent" && ConditionMatches(DegreePacket.When, Degree))
                {
                    AddDamage(DicSavedDamage, DegreePacket.Type, PacketAmount(DegreePacket, 0, false));
                }
            }

            return DicSavedDamage;
        }

        // The damage a spell attack deals by type at its degree, before the target's defenses.
        internal static Dictionary<string, int> GetSpellAttackDamageByType(StrikeRoll Roll, StrikeDegree Degree, int DieFace)
        {
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int HitBonus = Roll.CircumstanceDamageBonus;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                HitBonus *= 2;
            }
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                int Damage = 0;
                if ((Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess) && Packet.When == "Hit" && !Packet.Basic)
                {
                    Damage = PacketAmount(Packet, DieFace, Degree == StrikeDegree.CriticalSuccess) + HitBonus;
                    HitBonus = 0;
                }
                else if (Degree == StrikeDegree.Failure && Packet.When == "Failure" && !Packet.Basic)
                {
                    Damage = PacketAmount(Packet, DieFace, false);
                }
                else if (Degree == StrikeDegree.CriticalSuccess && Packet.When == "Critical" && !Packet.Basic)
                {
                    Damage = PacketAmount(Packet, DieFace, false);
                }

                AddDamage(DicDamageByType, Packet.Type, Damage);
            }

            return DicDamageByType;
        }

        // Rolled damage by type, the damage of each type once. Damage dealt without a roll of its own, as a spell's that hits automatically, rolls its packets here.
        internal static Dictionary<string, int> RollDamageByType(List<DamagePacket> ListDamage)
        {
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DamagePacket ActivePacket in ListDamage)
            {
                AddDamage(DicDamageByType, ActivePacket.Type, PacketAmount(ActivePacket, 0, false));
            }

            return DicDamageByType;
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

        // The damage the creature takes once its defenses count: its immunities, weaknesses and resistances to each type, which the reactions to the effect
        // can raise, and at least ReactionResistance, as a reaction's against an area. The reactions keep what their resistance prevented.
        internal static int ApplyDamageDefenses(PlayerCharacter Target, Dictionary<string, int> DicDamageByType, StrikeRoll Roll, DamageReactions Reactions, int ReactionResistance)
        {
            int Total = 0;
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                int Resistance = Math.Max(ReactionResistance, Reactions.GetResistance(Target, ActiveDamage.Key));
                int Damage = ApplyResistance(Target, ActiveDamage.Key, ActiveDamage.Value, Roll.ListStrikeMaterial, Resistance, Roll.GetResistanceBypass(ActiveDamage.Key));
                Reactions.StorePrevented(Target, ActiveDamage.Key, ActiveDamage.Value, Damage);
                Total += Damage;
            }

            return Math.Max(0, Total);
        }

        internal static int PacketAmount(DamagePacket Packet, int DieFace, bool Double)
        {
            return PacketAmount(Packet, DieFace, Double, null);
        }

        // ListDetail, when given, receives the dice of the packet and its total.
        internal static int PacketAmount(DamagePacket Packet, int DieFace, bool Double, List<string> ListDetail)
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
                    if (Packet.Faces > 0)
                    {
                        TotalAdjustment2 = RandomHelper.Next(Packet.Faces) + 1;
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
                int Rolled = PacketAmount(Packet, DieFace, false) * Packet.Multiplier / Packet.Divisor;
                int Amount = ApplyResistance(Who, Packet.Type, Rolled, null, 0, 0);
                Damage += ApplyHurt(Who, Amount, Packet.Nonlethal);
                if (Check >= 15)
                {
                    Who.Combat.RemovePersistentDamageAt(P);
                }
            }

            if (Who.Combat.Persistent.Count == 0)
            {
                Who.Combat.PersistentDamageRemaining = 0;
            }

            return Damage;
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

        // The damage of one type the target takes after its immunity, its weakness and the highest resistance that applies: to the type, to a material of the Strike,
        // from a reaction or to all damage. Resistance to all damage reduces each type of a hit separately, so callers pass each type of damage on its own.
        public static int ApplyResistance(PlayerCharacter Target, string Type, int Damage, List<string> ListStrikeMaterial, int ReactionResistance, int ResistanceBypass)
        {
            if (Target == null || Damage <= 0)
            {
                return Damage;
            }

            if (Target.Combat.IsImmune(Type))
            {
                return 0;
            }

            Damage += Target.Combat.Weakness(Type);
            int Resistance = Math.Max(ReactionResistance, Target.Combat.Resistance(Type));
            if (ListStrikeMaterial != null)
            {
                foreach (string ActiveMaterial in ListStrikeMaterial)
                {
                    if (string.Equals(ActiveMaterial, Type, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (Target.Combat.IsImmune(ActiveMaterial))
                    {
                        return 0;
                    }
                    Damage += Target.Combat.Weakness(ActiveMaterial);
                    Resistance = Math.Max(Resistance, Target.Combat.Resistance(ActiveMaterial));
                }
            }

            Resistance = Math.Max(Resistance, Target.Combat.GetStanceResistance());
            return Math.Max(0, Damage - Math.Max(0, Resistance - ResistanceBypass));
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
                    AddPersistentPacket(Target, Packet, Roll.IsMagical);
                }
            }
        }

        // Attaches the persistent damage of a spell on the degree each packet names, or on the spell's own degree for one that names none. Against a save, a basic
        // persistent damage attaches on every degree but a critical success, halved on a success and doubled on a critical failure. The conditions of the degree
        // under the Persistent clock last as long as the first persistent damage attached.
        public static void RememberSpellPersistent(PlayerCharacter Target, StrikeRoll Roll, StrikeDegree Degree, string DefaultWhen)
        {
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
                bool Attaches;
                if (SpellPacket.Basic && Roll.Save.Length > 0)
                {
                    Attaches = Degree != StrikeDegree.CriticalSuccess;
                    if (Degree == StrikeDegree.Success)
                    {
                        Divisor = 2;
                    }
                    else if (Degree == StrikeDegree.CriticalFailure)
                    {
                        Multiplier = 2;
                    }
                }
                else
                {
                    string AttachWhen = SpellPacket.PersistentWhen;
                    if (AttachWhen.Length == 0)
                    {
                        AttachWhen = DefaultWhen;
                    }

                    Attaches = ConditionMatches(AttachWhen, Degree);
                }

                if (Attaches && AddPersistentPacket(Target, SpellPacket, Roll.IsMagical, Multiplier, Divisor, ListLinkedCondition, Roll.Who))
                {
                    ListLinkedCondition.Clear();
                }
            }
        }

        internal static bool AddPersistentPacket(PlayerCharacter Target, DamagePacket Packet, bool IsMagical)
        {
            List<RollCondition> ListLinkedCondition = new List<RollCondition>();
            if (Packet.LinkedCondition != null)
            {
                ListLinkedCondition.Add(Packet.LinkedCondition);
            }

            return AddPersistentPacket(Target, Packet, IsMagical, 1, 1, ListLinkedCondition, null);
        }

        // The persistent damage replaces a smaller one of its type, and is refused when one as large is there. Its damage each turn is multiplied, then divided;
        // the linked conditions, given by Source, last as long as it.
        internal static bool AddPersistentPacket(PlayerCharacter Target, DamagePacket Packet, bool IsMagical, int Multiplier, int Divisor, List<RollCondition> ListLinkedCondition,
            PlayerCharacter Source)
        {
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

        // The creature dies at once, as a creature brought to 0 Hit Points by a death effect.
        internal static void Kill(PlayerCharacter Target)
        {
            Target.CurrentHP = 0;
            Target.Combat.TempHP = 0;
            Target.Combat.KnockedOut = false;
            Target.Combat.DyingValue = 0;
            Target.Combat.DyingRecoveryRemaining = 0;
            Target.Combat.Dead = true;
            Target.Orders.EnterIncapacitated();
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

        // AllowsDamageFlatCheck is false for damage that gives no flat check to end conditions such as confused.
        internal static int ApplyHurt(PlayerCharacter Target, int Damage, bool Nonlethal, int DyingIncrease, int HardnessDivisor, bool AllowsDamageFlatCheck)
        {
            if (Target == null || Target.Combat.Dead)
            {
                return 0;
            }

            Damage -= Target.Combat.Hardness / Math.Max(1, HardnessDivisor);
            if (Damage <= 0)
            {
                return 0;
            }

            bool WasAlive = Target.CurrentHP > 0;
            Target.Combat.EndConditionsOnDamage(AllowsDamageFlatCheck);
            if (!Nonlethal && Target.MaxHP > 0 && (long)Damage >= (long)Target.MaxHP * 2)
            {
                Target.CurrentHP = 0;
                Target.Combat.TempHP = 0;
                Target.Combat.KnockedOut = false;
                Target.Combat.DyingValue = 0;
                Target.Combat.DyingRecoveryRemaining = 0;
                Target.Combat.Dead = true;
                Target.Orders.EnterIncapacitated();
                return Damage;
            }

            int Left = Damage;
            if (Target.Combat.TempHP > 0)
            {
                int Soak;
                if (Target.Combat.TempHP < Left)
                {
                    Soak = Target.Combat.TempHP;
                }
                else
                {
                    Soak = Left;
                }
                Target.Combat.TempHP -= Soak;
                Left -= Soak;
            }

            if (Nonlethal && Target.CurrentHP > 0 && Left >= Target.CurrentHP)
            {
                Target.CurrentHP = 0;
                Target.Combat.KnockedOut = true;
                Target.Combat.DyingValue = 0;
                Target.Orders.EnterIncapacitated();
                return Damage;
            }

            Target.CurrentHP -= Left;
            if (Target.CurrentHP < 0)
            {
                Target.CurrentHP = 0;
            }

            // A monster of the bestiary dies at 0 HP from lethal damage; only characters go dying (PF2e, GM Core).
            if (Target.CurrentHP == 0 && !Nonlethal && Target.Combat.Creature != null)
            {
                Target.Combat.KnockedOut = false;
                Target.Combat.DyingValue = 0;
                Target.Combat.DyingRecoveryRemaining = 0;
                Target.Combat.Dead = true;
                Target.Orders.EnterIncapacitated();
                return Damage;
            }

            if (Target.CurrentHP == 0 && !Nonlethal)
            {
                Target.Combat.KnockedOut = false;
                if (WasAlive)
                {
                    Target.Combat.DyingValue = Math.Max(1, DyingIncrease) + Math.Max(0, Target.Combat.Wounded);
                    Target.Combat.Wounded = 0;
                    Target.Combat.DyingRecoveryRemaining = 6;
                }
                else if (Target.Combat.DyingValue > 0)
                {
                    Target.Combat.DyingValue += Math.Max(1, DyingIncrease);
                }
                else
                {
                    Target.Combat.DyingValue = 1 + Math.Max(0, Target.Combat.Wounded);
                    Target.Combat.Wounded = 0;
                    Target.Combat.DyingRecoveryRemaining = 6;
                }

                if (Target.Combat.DyingValue > 0)
                {
                    int MaximumDying = Math.Max(1, 4 - Math.Max(0, ConditionRules.GetDyingThresholdReduction(Target)));
                    if (Target.Combat.DyingValue >= MaximumDying)
                    {
                        Target.Combat.DyingValue = MaximumDying;
                        Target.Combat.Dead = true;
                        Target.Combat.DyingRecoveryRemaining = 0;
                    }

                    Target.Orders.EnterIncapacitated();
                }
            }
            return Damage;
        }

        internal static void RecoverFromDying(PlayerCharacter Target)
        {
            if (Target == null || Target.Combat.DyingValue <= 0)
            {
                return;
            }

            Stabilize(Target);
        }

        internal static void Stabilize(PlayerCharacter Target)
        {
            if (Target == null)
            {
                return;
            }

            Target.Combat.DyingValue = 0;
            Target.Combat.DyingRecoveryRemaining = 0;
            Target.Combat.Wounded = Math.Min(3, Target.Combat.Wounded + 1);
            if (Target.CurrentHP <= 0)
            {
                Target.Combat.KnockedOut = true;
            }
        }

        internal static string ResolveRecoveryCheck(PlayerCharacter Who, int Natural)
        {
            if (Who == null || Who.Combat.Dead || Who.Combat.DyingValue <= 0)
            {
                return string.Empty;
            }

            int DC = 10 + Who.Combat.DyingValue;
            StrikeDegree Degree = PracticeMath.Degree(Natural, Who.Combat.Fortitude, 0, DC);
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

            int MaximumDying = Math.Max(1, 4 - Math.Max(0, ConditionRules.GetDyingThresholdReduction(Who)));
            if (Who.Combat.DyingValue >= MaximumDying)
            {
                Who.Combat.DyingValue = MaximumDying;
                Who.Combat.Dead = true;
                Who.Combat.KnockedOut = false;
                Who.Combat.DyingRecoveryRemaining = 0;
                return Who.Name + " dies.";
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

        internal static void RunFeatDamage(List<Feat> ListFeat, StrikeRoll Roll)
        {
            foreach (Feat ActiveFeat in ListFeat)
            {
                ActivateStrikeSkills(ActiveFeat.ListActiveSkill, Roll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            }
        }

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

        internal static void RunStrikeHitEffects(List<Trait> ListTrait, Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, StrikeRoll Roll)
        {
            if (ListTrait == null)
            {
                return;
            }

            foreach (Trait ActiveTrait in ListTrait)
            {
                if (ActiveTrait == null)
                {
                    continue;
                }

                ActivateStrikeHitSkills(ActiveTrait.ListActiveSkill, Fight, Attacker, Target, Roll);
            }
        }

        internal static void RunFeatStrikeHitEffects(List<Feat> ListFeat, Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, StrikeRoll Roll)
        {
            foreach (Feat ActiveFeat in ListFeat)
            {
                ActivateStrikeHitSkills(ActiveFeat.ListActiveSkill, Fight, Attacker, Target, Roll);
            }
        }

        private static void ActivateStrikeHitSkills(List<BaseAutomaticSkill> ListStrikeHitSkill, Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, StrikeRoll Roll)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            foreach (BaseAutomaticSkill ActiveSkill in ListStrikeHitSkill)
            {
                // Written before each skill: an effect can start another strike.
                BattleContext.Self = Attacker;
                BattleContext.Opponent = Target;
                BattleContext.Roll = Roll;
                BattleContext.Fight = Fight;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterStrikeHitRequirementName);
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

        internal static void RunFeats(List<Feat> ListFeat, StrikeRoll Roll)
        {
            foreach (Feat ActiveFeat in ListFeat)
            {
                ActivateStrikeSkills(ActiveFeat.ListActiveSkill, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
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
            Copy.WeaponType = Source.WeaponType;
            Copy.WeaponCategory = Source.WeaponCategory;
            Copy.WeaponGroup = Source.WeaponGroup;
            Copy.GroupName = Source.GroupName;
            Copy.HandType = Source.HandType;
            Copy.NearRange = Source.NearRange;
            Copy.FarRange = Source.FarRange;
            Copy.Reload = Source.Reload;
            Copy.Material = Source.Material;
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
