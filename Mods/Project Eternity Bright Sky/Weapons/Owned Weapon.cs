using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A weapon a character carries, as the game's WEAPON_HAVE keeps it: its own stats that grow with each level,
    /// its level, its ABS and its current WHP, and the attachments set in its slots.
    /// </summary>
    public class OwnedWeapon
    {
        public const int MaximumLevel = 99;
        public const int MaximumStat = 99;

        /// <summary>
        /// WeaponDataChangeByRGate: RGATE_WHP_UP and RGATE_WHP_DOWN move the maximum WHP by 3 to 5, RGATE_STAT_DOWN lowers a stat by 2 to 4.
        /// </summary>
        private const int GateWHPChangeBase = 3;
        private const int GateWHPChangeRange = 3;
        private const int GateStatLossBase = 2;
        private const int GateStatLossRange = 3;
        private const int GateWHPQuarter = 4;

        /// <summary>
        /// LocalWeaponDataChange's slices for RGATE_STAT_DOWN: the five elements lose 2 to 4 on one of them, then three groups of the anti-monster
        /// values (3, 3 and 4 of them) lose 2 or 3 on one of each.
        /// </summary>
        private const int GateElementLossBase = 2;
        private const int GateElementLossRange = 3;
        private const int GateFamilyLossBase = 2;
        private const int GateFamilyLossRange = 2;

        public readonly Weapon Definition;
        public readonly bool IsBroken;
        public readonly WeaponAttributes Attributes;
        public readonly List<Attachment> ListAttachment;
        public int Level;
        public float Abs;
        public float WHP;
        public int MaximumWHP;
        public int Attack;
        public int Endurance;
        public int Speed;
        public int Magic;

        /// <summary>
        /// fusion_point: the synth points a Dark Cloud 2 weapon has.
        /// </summary>
        public int SynthPoints;

        public string Name
        {
            get
            {
                return Definition.Name;
            }
        }

        public int AbsForNextLevel
        {
            get
            {
                return Definition.GetAbsForNextLevel(Level);
            }
        }

        public bool CanLevelUp
        {
            get
            {
                return !IsBroken && Level < MaximumLevel && Abs >= AbsForNextLevel;
            }
        }

        /// <summary>
        /// IsBroken marks the weapon a character falls back to once theirs breaks: it never wears and never gains ABS.
        /// </summary>
        public OwnedWeapon(Weapon Definition, bool IsBroken)
        {
            this.Definition = Definition;
            this.IsBroken = IsBroken;
            Attributes = new WeaponAttributes();
            ListAttachment = new List<Attachment>();
            Attributes.CopyFrom(Definition.Attributes);
            Level = 0;
            Abs = 0f;
            WHP = Definition.WHP;
            MaximumWHP = Definition.WHP;
            Attack = Definition.Attack;
            Endurance = Definition.Endurance;
            Speed = Definition.Speed;
            Magic = Definition.Magic;
            SynthPoints = Definition.SynthPoints;
        }

        /// <summary>
        /// Whether the attachment fits a free socket. A broken weapon has none. The Synthesis Sphere only fits a synthesis socket;
        /// other attachments fit any socket.
        /// </summary>
        public bool CanAttach(Attachment NewAttachment)
        {
            if (IsBroken)
            {
                return false;
            }

            int SocketCount = 0;
            int SynthesisSocketCount = 0;
            Weapon.SlotKinds[] ArraySlot = new Weapon.SlotKinds[] { Definition.Slot1, Definition.Slot2, Definition.Slot3, Definition.Slot4, Definition.Slot5, Definition.Slot6 };
            foreach (Weapon.SlotKinds ActiveSlot in ArraySlot)
            {
                if (ActiveSlot != Weapon.SlotKinds.None)
                {
                    ++SocketCount;
                }

                if (ActiveSlot == Weapon.SlotKinds.Synthesis)
                {
                    ++SynthesisSocketCount;
                }
            }

            if (ListAttachment.Count >= SocketCount)
            {
                return false;
            }

            if (NewAttachment.Category != Attachment.AttachmentCategories.SynthesisSphere)
            {
                return true;
            }

            int SphereCount = 0;
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                if (ActiveAttachment.Category == Attachment.AttachmentCategories.SynthesisSphere)
                {
                    ++SphereCount;
                }
            }

            return SphereCount < SynthesisSocketCount;
        }

        /// <summary>
        /// Attack of the weapon with the attachments in its slots, as a hit deals it.
        /// </summary>
        public int GetTotalAttack()
        {
            int TotalAttack = Attack;
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                TotalAttack += ActiveAttachment.Attack;
            }

            return TotalAttack;
        }

        /// <summary>
        /// The element the weapon strikes with: the highest of its five elements, the first one on a tie, or -1 without any.
        /// </summary>
        public int GetBestElement()
        {
            int BestElement = -1;
            int BestValue = 0;

            for (int E = 0; E < WeaponAttributes.ElementCount; ++E)
            {
                if (Attributes.GetValue(E) > BestValue)
                {
                    BestValue = Attributes.GetValue(E);
                    BestElement = E;
                }
            }

            return BestElement;
        }

        /// <summary>
        /// Damage of one weapon hit on a monster (hitvalue.cpp), without the game's random part: the damage the hit carries minus defense,
        /// raised by the weapon's strongest element and the monster's weakness to it, raised by the weapon's value against the monster's family,
        /// then scaled by CharacterDamageRate, the percentage the hit body sphere lets the character deal (100 unless the monster's script set it),
        /// and by Multiplier. HitDamage is what the game records with the hit: the attack already scaled by the swing or the shot.
        /// </summary>
        public int GetDamage(Monster Target, int HitDamage, int CharacterDamageRate, float Multiplier)
        {
            return GetDamage(Target, (float)HitDamage, CharacterDamageRate, Multiplier, false);
        }

        /// <summary>
        /// The damage of a hit already scaled by its range, with the monster's defense halved for Ruby's magic, rounded up.
        /// </summary>
        public int GetDamage(Monster Target, float HitDamage, int CharacterDamageRate, float Multiplier, bool IsDefenseHalved)
        {
            return RoundUpDamage(GetDamageValue(Target, HitDamage, CharacterDamageRate, Multiplier, IsDefenseHalved));
        }

        /// <summary>
        /// CheckDmg's damage before it is rounded up, which a Drain weapon heals from. Each step is CheckDmg's own float operation in its
        /// order (exe 0x1DBECC-0x1DC154), rounded as the PS2 does (EmotionEngineFloat); never under 0.
        /// </summary>
        public float GetDamageValue(Monster Target, float HitDamage, int CharacterDamageRate, float Multiplier, bool IsDefenseHalved)
        {
            int[] ArrayElementRate = { Target.FireRate, Target.IceRate, Target.ThunderRate, Target.WindRate, Target.HolyRate };
            return GetDamageValue(Target, ArrayElementRate, HitDamage, CharacterDamageRate, Multiplier, IsDefenseHalved);
        }

        /// <summary>
        /// GetDamageValue with the monster's own share of each element's damage (attachment_weight, fire to holy), which its script may change.
        /// </summary>
        public float GetDamageValue(Monster Target, int[] ArrayElementRate, float HitDamage, int CharacterDamageRate, float Multiplier, bool IsDefenseHalved)
        {
            float Defense = Target.Defense;
            if (IsDefenseHalved)
            {
                Defense = EmotionEngineFloat.Divide(Defense, 2f);
            }

            float Damage = EmotionEngineFloat.Subtract(HitDamage, Defense);
            if (Damage <= 0f)
            {
                Damage = 1f;
            }

            int BestElement = GetBestElement();
            if (BestElement >= 0)
            {
                float BonusRate = EmotionEngineFloat.Add(EmotionEngineFloat.Multiply(0.005f, Magic),
                    EmotionEngineFloat.Multiply(0.004f, Attributes.GetValue(BestElement)));
                Damage = EmotionEngineFloat.Add(Damage, EmotionEngineFloat.Multiply(Damage, BonusRate));
                Damage = EmotionEngineFloat.Multiply(Damage, EmotionEngineFloat.Multiply(0.01f, ArrayElementRate[BestElement]));
            }

            float FamilyRate = EmotionEngineFloat.Multiply(0.015f, Attributes.GetValue(WeaponAttributes.ElementCount + (int)Target.Family));
            Damage = EmotionEngineFloat.Add(Damage, EmotionEngineFloat.Multiply(Damage, FamilyRate));
            Damage = EmotionEngineFloat.Multiply(EmotionEngineFloat.Divide(Damage, 100f), CharacterDamageRate);
            Damage = EmotionEngineFloat.Multiply(Damage, Multiplier);
            if (Damage <= 0f)
            {
                return 0f;
            }

            return Damage;
        }

        /// <summary>
        /// CheckDmg's amount: the whole part of the damage, one more when a fraction is left.
        /// </summary>
        public static int RoundUpDamage(float Damage)
        {
            return (int)Math.Ceiling(Damage);
        }

        /// <summary>
        /// The HP a Drain weapon gives back for a hit of this damage before it is rounded up (CheckDmg, exe 0x1DC218): 1 for each whole 100,
        /// from 100 on.
        /// </summary>
        public static int GetDrainedHP(float DamageValue)
        {
            if (DamageValue < 100f)
            {
                return 0;
            }

            return (int)EmotionEngineFloat.Multiply(0.01f, DamageValue);
        }

        public void GainAbs(float Amount)
        {
            if (IsBroken)
            {
                return;
            }

            Abs = Math.Min(Abs + Amount, AbsForNextLevel);
        }

        /// <summary>
        /// A defeat in a zone without weapon change takes the ABS away instead, down to 0 (BtMonstorStep).
        /// </summary>
        public void LoseAbs(float Amount)
        {
            if (IsBroken)
            {
                return;
            }

            Abs = Math.Max(0f, Abs - Amount);
        }

        /// <summary>
        /// Wear of one hit (hitvalue.cpp): (1.5 - 0.01 x endurance) x amount + 0.1 x hardness. Durable halves the amount, Fragile doubles it.
        /// Returns true when the weapon breaks.
        /// </summary>
        public bool Wear(float Amount, int MonsterHardness)
        {
            if (IsBroken)
            {
                return false;
            }

            if (Definition.Durable)
            {
                Amount *= 0.5f;
            }

            if (Definition.Fragile)
            {
                Amount *= 2f;
            }

            WHP -= (1.5f - 0.01f * Endurance) * Amount + 0.1f * MonsterHardness;
            return WHP <= 0f;
        }

        /// <summary>
        /// The game's weapon level-up (weaponlevelup.cpp): the attachments are absorbed for good, then attack, endurance, speed and magic gain 1,
        /// the maximum WHP gains 1 to 3, the ABS empties and the level rises. Attack and magic stop at the weapon's maximums, the rest at 99.
        /// </summary>
        public void LevelUp(Random LevelRandom)
        {
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                Attack += ActiveAttachment.Attack;
                Endurance += ActiveAttachment.Endurance;
                Speed += ActiveAttachment.Speed;
                Magic += ActiveAttachment.Magic;

                for (int A = 0; A < WeaponAttributes.AttributeCount; ++A)
                {
                    Attributes.SetValue(A, Math.Min(Attributes.GetValue(A) + ActiveAttachment.Attributes.GetValue(A), MaximumStat));
                }
            }

            ListAttachment.Clear();

            Attack = Math.Min(Attack + 1, Definition.AttackMaximum);
            Endurance = Math.Min(Endurance + 1, MaximumStat);
            Speed = Math.Min(Speed + 1, MaximumStat);
            Magic = Math.Min(Magic + 1, Definition.MagicMaximum);
            MaximumWHP = Math.Min(MaximumWHP + LevelRandom.Next(1, 4), MaximumStat);
            Abs = 0f;
            Level = Math.Min(Level + 1, MaximumLevel);
        }

        /// <summary>
        /// RGATE_ABS_FULL: the ABS reaches the next level (GetWeaponMaxExp).
        /// </summary>
        public void FillAbs()
        {
            Abs = AbsForNextLevel;
        }

        /// <summary>
        /// RGATE_WHP_UP: the maximum WHP gains 3 to 5, up to 99; the WHP stays.
        /// </summary>
        public void RaiseMaximumWHP(Random GateRandom)
        {
            MaximumWHP = Math.Min(MaximumWHP + GateRandom.Next(GateWHPChangeRange) + GateWHPChangeBase, MaximumStat);
        }

        /// <summary>
        /// RGATE_WHP_DOWN: the maximum WHP loses 3 to 5 and the WHP comes down to it, then the maximum is kept at 1 or more.
        /// </summary>
        public void LowerMaximumWHP(Random GateRandom)
        {
            MaximumWHP -= GateRandom.Next(GateWHPChangeRange) + GateWHPChangeBase;
            if (MaximumWHP < WHP)
            {
                WHP = MaximumWHP;
            }

            if (MaximumWHP <= 0)
            {
                MaximumWHP = 1;
            }
        }

        /// <summary>
        /// RGATE_WHP_CURE: the WHP is full again.
        /// </summary>
        public void RestoreWHP()
        {
            WHP = MaximumWHP;
        }

        /// <summary>
        /// RGATE_WHP_QUARTER: the WHP falls to a quarter, 1 at least.
        /// </summary>
        public void QuarterWHP()
        {
            WHP = Math.Max(WHP / GateWHPQuarter, 1f);
        }

        /// <summary>
        /// RGATE_STAT_DOWN: one of attack (1 at least), endurance, speed and magic (0 at least) loses 2 to 4, then one element loses 2 to 4 and
        /// one anti-monster value of each of its three groups 2 or 3, none below 0.
        /// </summary>
        public void LowerStats(Random GateRandom)
        {
            int Stat = GateRandom.Next(4);
            int Loss = GateRandom.Next(GateStatLossRange) + GateStatLossBase;
            switch (Stat)
            {
                case 0:
                    Attack -= Loss;
                    if (Attack <= 0)
                    {
                        Attack = 1;
                    }
                    break;

                case 1:
                    Endurance = Math.Max(Endurance - Loss, 0);
                    break;

                case 2:
                    Speed = Math.Max(Speed - Loss, 0);
                    break;

                default:
                    Magic = Math.Max(Magic - Loss, 0);
                    break;
            }

            LowerAttribute(0, WeaponAttributes.ElementCount, GateElementLossBase, GateElementLossRange, GateRandom);
            LowerAttribute(WeaponAttributes.ElementCount, 3, GateFamilyLossBase, GateFamilyLossRange, GateRandom);
            LowerAttribute(WeaponAttributes.ElementCount + 3, 3, GateFamilyLossBase, GateFamilyLossRange, GateRandom);
            LowerAttribute(WeaponAttributes.ElementCount + 6, 4, GateFamilyLossBase, GateFamilyLossRange, GateRandom);
        }

        /// <summary>
        /// LocalWeaponDataChange: one value of the slice at random loses base plus 0 to range - 1, 0 at least.
        /// </summary>
        private void LowerAttribute(int First, int Count, int LossBase, int LossRange, Random GateRandom)
        {
            int Selected = First + GateRandom.Next(Count);
            int Reduction = LossBase + GateRandom.Next(LossRange);
            Attributes.SetValue(Selected, Math.Max(Attributes.GetValue(Selected) - Reduction, 0));
        }
    }
}
