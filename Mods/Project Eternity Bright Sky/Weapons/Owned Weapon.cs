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
        private const int FreshChanceRange = 1000;
        private const int FreshAbilityChance = 10;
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

        /// <summary>
        /// Status break needs a weapon of this level or more.
        /// </summary>
        public const int StatusBreakLevel = 5;

        /// <summary>
        /// The Element of a weapon that strikes without one.
        /// </summary>
        public const int NoElement = -1;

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
        /// The weapon's own abilities: those of its file, then those its spheres left at each level and those of the weapons it was built up into.
        /// </summary>
        public Weapon.WeaponAbilities Abilities;

        /// <summary>
        /// best_elem: the element the weapon strikes with (0 to 4, fire to holy), or NoElement. It starts as the highest of the weapon's file
        /// and only changes when the player chooses another or when nothing gives it a value any more.
        /// </summary>
        public int Element;

        /// <summary>
        /// fusion_point: the synth points a Dark Cloud 2 weapon has.
        /// </summary>
        public int SynthPoints;

        /// <summary>
        /// The 8 elements and the special powers (WeaponEffect.Name) a Dark Cloud 2 weapon has grown to.
        /// </summary>
        public readonly int[] ArrayElement;
        public readonly List<string> ListEffectName;

        /// <summary>
        /// rename_flag: the name the player gave the weapon in Dark Cloud 2, empty while it has its own.
        /// </summary>
        public string GivenName;

        private Weapon _Definition;

        /// <summary>
        /// The weapon's file. Building the weapon up changes it.
        /// </summary>
        public Weapon Definition
        {
            get
            {
                return _Definition;
            }
        }

        public string Name
        {
            get
            {
                if (GivenName != string.Empty)
                {
                    return GivenName;
                }

                return Definition.Name;
            }
        }

        /// <summary>
        /// GetName(ITEM_NAME_TYPE_LEVEL).
        /// </summary>
        public string GetNameWithLevel()
        {
            if (Level > 0)
            {
                return Name + "+" + Level;
            }

            return Name;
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
        /// Worn to nothing but kept (the Lasting weapons option): it strikes for nothing until it is repaired, as in Dark Cloud 2.
        /// </summary>
        public bool IsWornOut
        {
            get
            {
                return !IsBroken && MaximumWHP > 0 && WHP <= 0f;
            }
        }

        public bool CanBreakStatus
        {
            get
            {
                return !IsBroken && Level >= StatusBreakLevel;
            }
        }

        /// <summary>
        /// IsBroken marks the weapon a character falls back to once theirs breaks: it never wears and never gains ABS.
        /// </summary>
        public OwnedWeapon(Weapon Definition, bool IsBroken)
        {
            _Definition = Definition;
            this.IsBroken = IsBroken;
            GivenName = string.Empty;
            Attributes = new WeaponAttributes();
            ListAttachment = new List<Attachment>();
            ListEffectName = new List<string>();
            ArrayElement = new int[ActionHit.ElementCount];
            ReturnToBase();
        }

        /// <summary>
        /// WepDataListToHaveCopy: a weapon as it is found, bought or won. One in a hundred is Durable and one in a hundred Fragile, whatever its file
        /// says, except a character's starting weapon.
        /// </summary>
        public static OwnedWeapon CreateFresh(Weapon Definition, bool IsStartingWeapon, Random WeaponRandom)
        {
            OwnedWeapon NewWeapon = new OwnedWeapon(Definition, false);
            if (!IsStartingWeapon)
            {
                int Chance = WeaponRandom.Next(FreshChanceRange);
                if (Chance < FreshAbilityChance)
                {
                    NewWeapon.Abilities |= Weapon.WeaponAbilities.Durable;
                }
                else if (Chance >= FreshChanceRange - FreshAbilityChance)
                {
                    NewWeapon.Abilities |= Weapon.WeaponAbilities.Fragile;
                }
            }

            return NewWeapon;
        }

        /// <summary>
        /// The weapon as its file describes it, at level 0 with empty sockets, as a character's first weapon is again after a status break.
        /// </summary>
        public void ReturnToBase()
        {
            ListAttachment.Clear();
            Attributes.CopyFrom(Definition.Attributes);
            Level = 0;
            Abs = 0f;
            WHP = Definition.WHP;
            MaximumWHP = Definition.WHP;
            Attack = Definition.Attack;
            Endurance = Definition.Endurance;
            Speed = Definition.Speed;
            Magic = Definition.Magic;
            Abilities = Definition.GetAbilities();
            Element = GetHighestElement();
            SynthPoints = Definition.SynthPoints;
            Array.Copy(Definition.ArrayElement, ArrayElement, ArrayElement.Length);
            SetEffects(Definition.ListEffectName);
        }

        public void SetEffects(List<string> ListNewEffectName)
        {
            ListEffectName.Clear();
            ListEffectName.AddRange(ListNewEffectName);
        }

        /// <summary>
        /// The weapon becomes Target and keeps its values, which the rules of Dark Cloud 2 (WeaponSynthesis) then change, and the name it was
        /// given unless that is its former own.
        /// </summary>
        public void ChangeDefinition(Weapon Target)
        {
            if (GivenName == Definition.Name)
            {
                GivenName = string.Empty;
            }

            _Definition = Target;
        }

        /// <summary>
        /// CWeaponLevelUp::SetBuildUp: the weapon becomes Target at level 0 without ABS. It keeps its attack, magic, elements, anti-monster values
        /// and WHP, the better endurance, speed and maximum WHP of the two, and its abilities with the target's.
        /// </summary>
        public void BuildUp(Weapon Target)
        {
            _Definition = Target;
            Endurance = Math.Max(Endurance, Target.Endurance);
            Speed = Math.Max(Speed, Target.Speed);
            MaximumWHP = Math.Max(MaximumWHP, Target.WHP);
            Abilities = Weapon.RemoveOpposites(Abilities | Target.GetAbilities());
            Level = 0;
            Abs = 0f;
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
            foreach (Weapon.SlotKinds ActiveSlot in Definition.GetSlots())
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
        /// The attachment each of the six sockets shows: the spheres fill the synthesis sockets first, the others the plain ones first.
        /// Null for an empty socket.
        /// </summary>
        public Attachment[] GetSocketAttachments()
        {
            Weapon.SlotKinds[] ArraySlot = Definition.GetSlots();
            Attachment[] ArraySocketAttachment = new Attachment[ArraySlot.Length];
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                if (ActiveAttachment.Category == Attachment.AttachmentCategories.SynthesisSphere)
                {
                    FillSocket(ArraySlot, ArraySocketAttachment, ActiveAttachment, Weapon.SlotKinds.Synthesis);
                }
            }

            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                if (ActiveAttachment.Category != Attachment.AttachmentCategories.SynthesisSphere
                    && !FillSocket(ArraySlot, ArraySocketAttachment, ActiveAttachment, Weapon.SlotKinds.Attachment))
                {
                    FillSocket(ArraySlot, ArraySocketAttachment, ActiveAttachment, Weapon.SlotKinds.Synthesis);
                }
            }

            return ArraySocketAttachment;
        }

        private static bool FillSocket(Weapon.SlotKinds[] ArraySlot, Attachment[] ArraySocketAttachment, Attachment NewAttachment, Weapon.SlotKinds Kind)
        {
            for (int S = 0; S < ArraySlot.Length; ++S)
            {
                if (ArraySlot[S] == Kind && ArraySocketAttachment[S] == null)
                {
                    ArraySocketAttachment[S] = NewAttachment;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// SetWeaponAttachStatus: every value of a hit counts what is set in the weapon, up to the weapon's maximum attack and magic and to 99
        /// for the rest. This is the attack.
        /// </summary>
        public int GetTotalAttack()
        {
            int AddedAttack = 0;
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                AddedAttack += ActiveAttachment.Attack;
            }

            return GetTotal(Attack, AddedAttack, Definition.AttackMaximum);
        }

        public int GetTotalEndurance()
        {
            int AddedEndurance = 0;
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                AddedEndurance += ActiveAttachment.Endurance;
            }

            return GetTotal(Endurance, AddedEndurance, MaximumStat);
        }

        public int GetTotalSpeed()
        {
            int AddedSpeed = 0;
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                AddedSpeed += ActiveAttachment.Speed;
            }

            return GetTotal(Speed, AddedSpeed, MaximumStat);
        }

        public int GetTotalMagic()
        {
            int AddedMagic = 0;
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                AddedMagic += ActiveAttachment.Magic;
            }

            return GetTotal(Magic, AddedMagic, Definition.MagicMaximum);
        }

        /// <summary>
        /// One element or anti-monster value (see WeaponAttributes.GetValue).
        /// </summary>
        public int GetTotalAttribute(int Index)
        {
            int AddedValue = 0;
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                AddedValue += ActiveAttachment.Attributes.GetValue(Index);
            }

            return GetTotal(Attributes.GetValue(Index), AddedValue, MaximumStat);
        }

        /// <summary>
        /// A weapon with nothing set keeps its value as it is; a maximum of 0 is none.
        /// </summary>
        private static int GetTotal(int OwnValue, int AddedValue, int Maximum)
        {
            if (AddedValue == 0)
            {
                return OwnValue;
            }

            if (Maximum <= 0)
            {
                return OwnValue + AddedValue;
            }

            return Math.Min(OwnValue + AddedValue, Maximum);
        }

        /// <summary>
        /// The weapon's abilities with those of the spheres set in it, opposites removed.
        /// </summary>
        public Weapon.WeaponAbilities GetTotalAbilities()
        {
            Weapon.WeaponAbilities TotalAbilities = Abilities;
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                SynthesisSphere ActiveSphere = ActiveAttachment as SynthesisSphere;
                if (ActiveSphere != null)
                {
                    TotalAbilities |= ActiveSphere.Abilities;
                }
            }

            return Weapon.RemoveOpposites(TotalAbilities);
        }

        public bool HasAbility(Weapon.WeaponAbilities Ability)
        {
            return (GetTotalAbilities() & Ability) != 0;
        }

        /// <summary>
        /// The highest of the weapon's own five elements, the first one on a tie, or NoElement without any.
        /// </summary>
        private int GetHighestElement()
        {
            int BestElement = NoElement;
            int BestValue = 0;

            for (int E = 0; E < WeaponAttributes.ElementCount; ++E)
            {
                int ElementValue = Attributes.GetValue(E);
                if (ElementValue > BestValue)
                {
                    BestValue = ElementValue;
                    BestElement = E;
                }
            }

            return BestElement;
        }

        /// <summary>
        /// The next element the weapon has any of, Step places further (1 or -1), going through no element unless the weapon needs one.
        /// </summary>
        public void ChangeElement(int Step, bool NeedsElement)
        {
            int NewElement = Element;
            if (NewElement == NoElement)
            {
                NewElement = WeaponAttributes.ElementCount;
            }

            for (int E = 0; E <= WeaponAttributes.ElementCount; ++E)
            {
                NewElement = (NewElement + Step + WeaponAttributes.ElementCount + 1) % (WeaponAttributes.ElementCount + 1);
                if (NewElement == WeaponAttributes.ElementCount)
                {
                    if (!NeedsElement)
                    {
                        Element = NoElement;
                        return;
                    }
                }
                else if (GetTotalAttribute(NewElement) > 0)
                {
                    Element = NewElement;
                    return;
                }
            }
        }

        /// <summary>
        /// WeaponMenuCheckElemValue, each time an attachment is set or taken off: an element without a value left is dropped. A weapon that
        /// can't strike without element (PlayerCharacter.NeedsWeaponElement) takes its own highest instead, fire when it has none.
        /// </summary>
        public void CheckElement(bool NeedsElement)
        {
            if (Element != NoElement && GetTotalAttribute(Element) <= 0)
            {
                Element = NoElement;
            }

            if (Element == NoElement && NeedsElement)
            {
                Element = Math.Max(0, GetHighestElement());
            }
        }

        /// <summary>
        /// Damage of one weapon hit on a monster (hitvalue.cpp), without the game's random part: the damage the hit carries minus defense,
        /// raised by the element the weapon strikes with and the monster's weakness to it, raised by the weapon's value against the monster's family,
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

            if (Element != NoElement)
            {
                float BonusRate = EmotionEngineFloat.Add(EmotionEngineFloat.Multiply(0.005f, GetTotalMagic()),
                    EmotionEngineFloat.Multiply(0.004f, GetTotalAttribute(Element)));
                Damage = EmotionEngineFloat.Add(Damage, EmotionEngineFloat.Multiply(Damage, BonusRate));
                Damage = EmotionEngineFloat.Multiply(Damage, EmotionEngineFloat.Multiply(0.01f, ArrayElementRate[Element]));
            }

            float FamilyRate = EmotionEngineFloat.Multiply(0.015f, GetTotalAttribute(WeaponAttributes.ElementCount + (int)Target.Family));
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
        /// Wear of one hit (hitvalue.cpp): (1.5 - 0.01 x endurance) x amount + 0.1 x hardness. Durable halves the amount, Fragile doubles it;
        /// only the weapon's own flags count there, not those of its spheres.
        /// Returns true when the weapon breaks.
        /// </summary>
        public bool Wear(float Amount, int MonsterHardness)
        {
            if (IsBroken)
            {
                return false;
            }

            if ((Abilities & Weapon.WeaponAbilities.Durable) != 0)
            {
                Amount *= 0.5f;
            }

            if ((Abilities & Weapon.WeaponAbilities.Fragile) != 0)
            {
                Amount *= 2f;
            }

            WHP -= (1.5f - 0.01f * GetTotalEndurance()) * Amount + 0.1f * MonsterHardness;
            return WHP <= 0f;
        }

        /// <summary>
        /// The game's weapon level-up (weaponlevelup.cpp): the attachments are absorbed for good, then attack, endurance, speed and magic gain 1,
        /// the maximum WHP gains 1 to 3, the ABS empties and the level rises. The spheres leave their abilities to the weapon. Attack and magic stop at the weapon's maximums, the rest at 99.
        /// </summary>
        public void LevelUp(Random LevelRandom)
        {
            Abilities = GetTotalAbilities();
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
