using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifeSimCombatOperations
    {
        public static void ApplyHurt(PlayerCharacter Target, int Damage)
        {
            FightRoll.ApplyHurt(Target, Damage);
        }

        public static bool TryBeginRealTimeStrike(PlayerCharacter Actor, PlayerCharacter Target, double Seconds, out string Result)
        {
            return TryBeginRealTimeStrike(Actor, Target, Seconds, out Result, out StrikeDegree? Degree);
        }

        internal static bool TryBeginRealTimeStrike(PlayerCharacter Actor, PlayerCharacter Target, double Seconds, out string Result, out StrikeDegree? Degree)
        {
            Degree = null;
            Result = string.Empty;
            if (Actor == null || Target == null || Actor.SwingRemaining > 0 || Actor.CurrentHP <= 0 || Target.CurrentHP <= 0)
            {
                Result = "Cannot Strike now.";
                return false;
            }

            Weapon Attack = Actor.Combat.CurrentWeapon();
            if (Attack == null)
            {
                Attack = Actor.Combat.EquippedWeapon();
            }

            if (Attack == null)
            {
                Result = "No weapon equipped.";
                return false;
            }

            Attack.EnsureTraits();
            Actor.DayAttackBonus = Actor.Life.AttackNow(Actor.SimHour);

            Skirmish Field = new Skirmish();
            Field.Strikes.Make(Actor, Target, Attack, RandomHelper.Next(20) + 1, 0, false, string.Empty, false);
            Result = Field.LastResult;
            Degree = Field.LastDegree;
            if (Result == "Out of reach." || Result == "No target." || Result == "Not loaded." || Result == "Muzzled.")
            {
                return false;
            }

            if (Seconds < 0.2)
            {
                Actor.SwingRemaining = 0.2;
            }
            else
            {
                Actor.SwingRemaining = Seconds;
            }
            Actor.Logs.AddLog(Result);
            if (Target != Actor)
            {
                Target.Logs.AddLog(Result);
            }

            return true;
        }
    }

    internal static class FightRoll
    {
        internal static bool FailsFlatCheck(Skirmish Field, PlayerCharacter Actor, PlayerCharacter Target)
        {
            if (Field == null || Actor == null || Target == null)
            {
                return false;
            }

            int DC = Target.Combat.FlatCheckDC();
            if (DC <= 0 || (Actor.Combat.SeesConcealed && DC <= 5))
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

        internal static bool FailsCastCheck(Skirmish Field, PlayerCharacter Caster)
        {
            if (Field == null || Caster == null)
            {
                return false;
            }

            int DC = Caster.Combat.CastCheckDC();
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
                if (!ConditionMatches(Condition.When, Degree))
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

            if (When == "Hit")
            {
                return Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
            }

            if (When == "Failure")
            {
                return Degree == StrikeDegree.Failure || Degree == StrikeDegree.CriticalFailure;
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
            int Total = SumWhen(Roll, "Hit", DieFace, Degree == StrikeDegree.CriticalSuccess, 2);
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                Total += SumWhen(Roll, "Critical", DieFace, false, 2);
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

                Total += PacketAmount(Packet, DieFace, Double);
            }

            return Total;
        }

        internal static int SumWhenWithResistance(PlayerCharacter Target, StrikeRoll Roll, string When, int DieFace, int BasicMode, int Multiplier)
        {
            if (Target == null || Roll == null || Multiplier <= 0)
            {
                return 0;
            }

            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>();
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                if (Packet.When != When || (BasicMode == 1 && !Packet.Basic) || (BasicMode == 2 && Packet.Basic))
                {
                    continue;
                }

                int Damage = PacketAmount(Packet, DieFace, false) * Multiplier;
                if (DicDamageByType.ContainsKey(Packet.Type))
                {
                    DicDamageByType[Packet.Type] += Damage;
                }
                else
                {
                    DicDamageByType.Add(Packet.Type, Damage);
                }
            }

            int Total = 0;
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                Total += ApplyResistance(Target, ActiveDamage.Key, ActiveDamage.Value);
            }

            return Total;
        }

        internal static float ExpectedWhenWithResistance(PlayerCharacter Target, StrikeRoll Roll, string When, int BasicMode, int Multiplier)
        {
            if (Target == null || Roll == null || Multiplier <= 0)
            {
                return 0f;
            }

            Dictionary<string, float> DicDamageByType = new Dictionary<string, float>();
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                if (Packet.When != When || (BasicMode == 1 && !Packet.Basic) || (BasicMode == 2 && Packet.Basic))
                {
                    continue;
                }

                float Damage = (Packet.Count * (Packet.Faces + 1f) * 0.5f + Packet.Flat) * Multiplier;
                if (DicDamageByType.ContainsKey(Packet.Type))
                {
                    DicDamageByType[Packet.Type] += Damage;
                }
                else
                {
                    DicDamageByType.Add(Packet.Type, Damage);
                }
            }

            float Total = 0f;
            foreach (KeyValuePair<string, float> ActiveDamage in DicDamageByType)
            {
                Total += Math.Max(0f, ActiveDamage.Value - EstimateResistance(Target, ActiveDamage.Key));
            }

            return Total;
        }

        internal static int SumSaveWithResistance(PlayerCharacter Target, StrikeRoll Roll, string When, int DieFace, StrikeDegree Degree)
        {
            if (Target == null || Roll == null)
            {
                return 0;
            }

            bool Basic = Roll.Basic || HasBasic(Roll);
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

            int Total = 0;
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

                Total += ApplyResistance(Target, ActiveDamage.Key, Damage);
            }

            return Total;
        }

        internal static float ExpectedSaveWithResistance(PlayerCharacter Target, StrikeRoll Roll, string When, StrikeDegree Degree)
        {
            if (Target == null || Roll == null)
            {
                return 0f;
            }

            bool Basic = Roll.Basic || HasBasic(Roll);
            Dictionary<string, float> DicDamageByType = new Dictionary<string, float>();
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                if (Packet.When != When || (Basic && !Packet.Basic))
                {
                    continue;
                }

                float Damage = Packet.Count * (Packet.Faces + 1f) * 0.5f + Packet.Flat;
                if (DicDamageByType.ContainsKey(Packet.Type))
                {
                    DicDamageByType[Packet.Type] += Damage;
                }
                else
                {
                    DicDamageByType.Add(Packet.Type, Damage);
                }
            }

            float Total = 0f;
            foreach (KeyValuePair<string, float> ActiveDamage in DicDamageByType)
            {
                float Damage = ActiveDamage.Value;
                if (Basic)
                {
                    if (Degree == StrikeDegree.CriticalSuccess)
                    {
                        Damage = 0f;
                    }
                    else if (Degree == StrikeDegree.Success)
                    {
                        Damage *= 0.5f;
                    }
                    else if (Degree == StrikeDegree.CriticalFailure)
                    {
                        Damage *= 2f;
                    }
                }
                else if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
                {
                    Damage = 0f;
                }
                else if (Degree == StrikeDegree.CriticalFailure)
                {
                    Damage *= 2f;
                }

                Total += Math.Max(0f, Damage - EstimateResistance(Target, ActiveDamage.Key));
            }

            return Total;
        }

        internal static int SumSpellAttackWithResistance(PlayerCharacter Target, StrikeRoll Roll, StrikeDegree Degree, int DieFace)
        {
            if (Target == null || Roll == null)
            {
                return 0;
            }

            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>();
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                int Damage = 0;
                if ((Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess) && Packet.When == "Hit" && !Packet.Basic)
                {
                    Damage = PacketAmount(Packet, DieFace, Degree == StrikeDegree.CriticalSuccess);
                }
                else if (Degree == StrikeDegree.Failure && Packet.When == "Failure" && !Packet.Basic)
                {
                    Damage = PacketAmount(Packet, DieFace, false);
                }
                else if (Degree == StrikeDegree.CriticalSuccess && Packet.When == "Critical" && !Packet.Basic)
                {
                    Damage = PacketAmount(Packet, DieFace, false);
                }

                if (DicDamageByType.ContainsKey(Packet.Type))
                {
                    DicDamageByType[Packet.Type] += Damage;
                }
                else
                {
                    DicDamageByType.Add(Packet.Type, Damage);
                }
            }

            int Total = 0;
            foreach (KeyValuePair<string, int> ActiveDamage in DicDamageByType)
            {
                Total += ApplyResistance(Target, ActiveDamage.Key, ActiveDamage.Value);
            }

            return Total;
        }

        internal static float ExpectedSpellAttackWithResistance(PlayerCharacter Target, StrikeRoll Roll, StrikeDegree Degree)
        {
            if (Target == null || Roll == null)
            {
                return 0f;
            }

            Dictionary<string, float> DicDamageByType = new Dictionary<string, float>();
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                DamagePacket Packet = Roll.Packets[P];
                float Damage = 0f;
                if ((Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess) && Packet.When == "Hit" && !Packet.Basic)
                {
                    Damage = Packet.Count * (Packet.Faces + 1f) * 0.5f + Packet.Flat;
                    if (Degree == StrikeDegree.CriticalSuccess)
                    {
                        Damage *= 2f;
                    }
                }
                else if (Degree == StrikeDegree.Failure && Packet.When == "Failure" && !Packet.Basic)
                {
                    Damage = Packet.Count * (Packet.Faces + 1f) * 0.5f + Packet.Flat;
                }
                else if (Degree == StrikeDegree.CriticalSuccess && Packet.When == "Critical" && !Packet.Basic)
                {
                    Damage = Packet.Count * (Packet.Faces + 1f) * 0.5f + Packet.Flat;
                }

                if (DicDamageByType.ContainsKey(Packet.Type))
                {
                    DicDamageByType[Packet.Type] += Damage;
                }
                else
                {
                    DicDamageByType.Add(Packet.Type, Damage);
                }
            }

            float Total = 0f;
            foreach (KeyValuePair<string, float> ActiveDamage in DicDamageByType)
            {
                Total += Math.Max(0f, ActiveDamage.Value - EstimateResistance(Target, ActiveDamage.Key));
            }

            return Total;
        }

        internal static int PacketAmount(DamagePacket Packet, int DieFace, bool Double)
        {
            if (Packet == null)
            {
                return 0;
            }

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

                Total += TotalAdjustment;
            }

            if (Double)
            {
                Total *= 2;
            }

            return Total;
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

        internal static bool HasBasic(StrikeRoll Roll)
        {
            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                if (Roll.Packets[P].Basic)
                {
                    return true;
                }
            }

            return false;
        }

        internal static int ApplyResistance(PlayerCharacter Target, string Type, int Damage)
        {
            if (Target == null || Damage <= 0)
            {
                return Damage;
            }

            StrikeRoll Roll = ResistanceRoll(Target, Type);
            if (Roll.ResistanceType == Type)
            {
                if (Roll.GrantResistance > 0)
                {
                    Target.Combat.RaiseResistance(Type, Roll.GrantResistance);
                }

                if (Roll.GrantWeakness > 0)
                {
                    Target.Combat.RaiseWeakness(Type, Roll.GrantWeakness);
                }

                if (Roll.GrantImmune)
                {
                    Target.Combat.SetImmune(Type, true);
                }
            }

            if (Target.Combat.IsImmune(Type))
            {
                return 0;
            }

            Damage += Target.Combat.Weakness(Type);
            Damage -= Target.Combat.Resistance(Type);
            if (Damage < 0)
            {
                return 0;
            }

            return Damage;
        }

        internal static int EstimateResistance(PlayerCharacter Target, string Type)
        {
            if (Target == null || string.IsNullOrEmpty(Type))
            {
                return 0;
            }

            StrikeRoll Roll = ResistanceRoll(Target, Type);
            int Granted;
            if (Roll.ResistanceType == Type)
            {
                Granted = Roll.GrantResistance;
            }
            else
            {
                Granted = 0;
            }
            int Stored = Target.Combat.Resistance(Type);
            if (Granted > Stored)
            {
                return Granted;
            }
            else
            {
                return Stored;
            }
        }

        private static StrikeRoll ResistanceRoll(PlayerCharacter Target, string Type)
        {
            StrikeRoll Roll = new StrikeRoll();
            Roll.Trigger = Type;
            RunTraits(Target.Combat.Feats, Roll);
            return Roll;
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
                    Who.Combat.Persistent.RemoveAt(P);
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
                if (Packet.When != "Persistent")
                {
                    continue;
                }

                int ScoreAdjustment;

                if (Packet.Faces < 1)
                {
                    ScoreAdjustment = 1;
                }
                else
                {
                    ScoreAdjustment = Packet.Faces;
                }

                int Score = Packet.Count * (ScoreAdjustment) + Packet.Flat;
                int Found = -1;
                for (int I = 0; I < Target.Combat.Persistent.Count; I++)
                {
                    if (Target.Combat.Persistent[I].Type == Packet.Type)
                    {
                        Found = I;
                        break;
                    }
                }

                if (Found >= 0)
                {
                    DamagePacket Old = Target.Combat.Persistent[Found];
                    int OldScoreAdjustment;

                    if (Old.Faces < 1)
                    {
                        OldScoreAdjustment = 1;
                    }
                    else
                    {
                        OldScoreAdjustment = Old.Faces;
                    }

                    int OldScore = Old.Count * (OldScoreAdjustment) + Old.Flat;
                    if (Score <= OldScore)
                    {
                        continue;
                    }

                    Target.Combat.Persistent.RemoveAt(Found);
                }

                DamagePacket Copy = new DamagePacket();
                Copy.Count = Packet.Count;
                Copy.Faces = Packet.Faces;
                Copy.Flat = Packet.Flat;
                Copy.Type = Packet.Type;
                Copy.When = "Persistent";
                Target.Combat.Persistent.Add(Copy);
            }

            if (Target.Combat.Persistent.Count > 0 && Target.Combat.PersistentDamageRemaining <= 0)
            {
                Target.Combat.PersistentDamageRemaining = 6;
            }
        }

        internal static void ApplyHurt(PlayerCharacter Target, int Damage)
        {
            ApplyHurt(Target, Damage, false, 1);
        }

        internal static void ApplyHurt(PlayerCharacter Target, int Damage, bool Nonlethal)
        {
            ApplyHurt(Target, Damage, Nonlethal, 1);
        }

        internal static void ApplyHurt(PlayerCharacter Target, int Damage, bool Nonlethal, int DyingIncrease)
        {
            if (Target == null || Target.Combat.Dead || Damage <= 0)
            {
                return;
            }

            bool WasAlive = Target.CurrentHP > 0;
            if (!Nonlethal && Target.MaxHP > 0 && (long)Damage >= (long)Target.MaxHP * 2)
            {
                Target.CurrentHP = 0;
                Target.Combat.TempHP = 0;
                Target.Combat.KnockedOut = false;
                Target.Combat.DyingValue = 0;
                Target.Combat.DyingRecoveryRemaining = 0;
                Target.Combat.Dead = true;
                Target.Orders.EnterIncapacitated();
                return;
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
                return;
            }

            Target.CurrentHP -= Left;
            if (Target.CurrentHP < 0)
            {
                Target.CurrentHP = 0;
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
                    int MaximumDying = Math.Max(1, 4 - Math.Max(0, Target.Combat.Doomed));
                    if (Target.Combat.DyingValue >= MaximumDying)
                    {
                        Target.Combat.DyingValue = MaximumDying;
                        Target.Combat.Dead = true;
                        Target.Combat.DyingRecoveryRemaining = 0;
                    }

                    Target.Orders.EnterIncapacitated();
                }
            }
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

            int MaximumDying = Math.Max(1, 4 - Math.Max(0, Who.Combat.Doomed));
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

            for (int T = 0; T < Traits.Count; T++)
            {
                Trait Trait = Traits[T];
                if (Trait == null || Trait.ListEffect == null)
                {
                    continue;
                }

                for (int E = 0; E < Trait.ListEffect.Count; E++)
                {
                    if (Trait.ListEffect[E] != null)
                    {
                        Trait.ListEffect[E].AlterDamage(Roll);
                    }
                }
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
                if (Trait == null || Trait.ListEffect == null)
                {
                    continue;
                }

                for (int E = 0; E < Trait.ListEffect.Count; E++)
                {
                    if (Trait.ListEffect[E] != null)
                    {
                        Trait.ListEffect[E].AlterAttack(Roll);
                    }
                }
            }
        }

        internal static SkirmishSide Opposite(SkirmishSide Side)
        {
            if (Side == SkirmishSide.Hero)
            {
                return SkirmishSide.Monster;
            }
            else
            {
                return SkirmishSide.Hero;
            }
        }

        internal static bool Named(PlayerCharacter Who, string Name)
        {
            if (Who == null || Who.Combat.Feats == null)
            {
                return false;
            }

            for (int F = 0; F < Who.Combat.Feats.Count; F++)
            {
                if (Who.Combat.Feats[F] != null && Who.Combat.Feats[F].Name == Name)
                {
                    return true;
                }
            }

            return false;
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
            Copy.GroupName = Source.GroupName;
            Copy.HandType = Source.HandType;
            Copy.FarRange = Source.FarRange;
            Copy.Reload = Source.Reload;
            Copy.ListTraits = Source.ListTraits;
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
