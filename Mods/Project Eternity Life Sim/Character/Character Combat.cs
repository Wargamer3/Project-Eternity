using ProjectEternity.Core;
using System.Text;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;
using ProjectEternity.Core.Graphics.Importing;
using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{

    public sealed class CharacterCombat
    {
        private readonly PlayerCharacter Character;

        public SkirmishSide Side;
        public string CombatFactionId = "";
        public bool PrintedArmor = true;
        public int SpeedFeet = 25;
        public int Perception;
        public int Fortitude;
        public int Reflex;
        public int Will;
        public int Athletics;
        public int Initiative;
        public int ActionsLeft = 3;
        public int ReactionLeft = 1;
        public int ExtraReactionLeft;
        public string ExtraReaction = "";
        public bool FlourishUsed;
        public int StrikesThisTurn;
        public bool Attacked;
        public int CircumstanceArmor;
        public int ItemArmor;
        public int DexCap = -1;
        public int ArmorProficiency;
        public List<ActiveCondition> Conditions;
        public List<TypedDefense> Defenses;
        public bool OffGuardMelee;
        public PlayerCharacter OffGuardMeleeFrom;
        public bool RaisedShield;
        public int ShieldBonus = 2;
        public int ShieldHardness;
        public int BlockHardness;
        public bool ResistanceSet;
        public int Images;
        public int TempHP;
        public bool SeesConcealed;
        public bool HealHalved;
        public bool Loaded = true;
        public int ReachBonusFeet;
        public bool Swapped;
        public Weapon Weapon;
        public Weapon OtherWeapon;
        public bool HasShield;
        public WeaponVisual ShieldVisual;
        public int CastingAbility;
        public int SpellProficiency;
        public int[] Slots;
        public List<SpellCard> CombatSpellLoadout;
        public CharacterCombatLoadout StartingCombatLoadout;
        internal bool StartingCombatLoadoutApplied;
        public PlayerCharacter Prey;
        public int NextDamage;
        public string NextDamageGroup = "";
        public List<Trait> Feats;
        public List<DamagePacket> Persistent;
        public List<DamagePacket> BreakPackets;
        public PlayerCharacter Companion;
        public PlayerCharacter Owner;
        public int CompanionRank;
        public bool SkipTurn;
        public string CreatureTrait = "";
        public FormCard Form;
        public int HandsFree = 2;
        public bool FarShot;
        public int SpeedPenaltyFeet;
        public int LeapFeet;
        public int DyingValue;
        public int Wounded;
        public int Doomed;
        public bool Dead;
        public double DyingRecoveryRemaining;
        public double PersistentDamageRemaining;
        public bool KnockedOut;
        public bool HiddenFromBattle;
        public Armor WornArmor;
        public bool IsInCombat;
        public bool InPractice;
        public int AC;
        public int DC;
        public string DCType;

        public OverworldEncounter CombatEncounter { get; internal set; }

        public bool OffGuard
        {
            get
            {
                return HasFlag("Off-guard");
            }

            set
            {
                SetFlag("Off-guard", value);
            }
        }

        public PlayerCharacter OffGuardFrom
        {
            get
            {
                ActiveCondition Found = FindCondition("Off-guard");
                if (Found == null)
                {
                    return null;
                }
                else
                {
                    return Found.Source;
                }
            }
            set
            {
                if (value != null)
                {
                    SetFlag("Off-guard", true);
                }

                ActiveCondition Found = FindCondition("Off-guard");
                if (Found != null)
                {
                    Found.Source = value;
                    if (value != null)
                    {
                        Found.Clock = "Source";
                    }
                }
            }
        }

        public bool Prone
        {
            get
            {
                return HasFlag("Prone");
            }

            set
            {
                SetFlag("Prone", value);
            }
        }

        public bool Grabbed
        {
            get
            {
                return HasFlag("Grabbed");
            }

            set
            {
                SetFlag("Grabbed", value);
            }
        }

        public int Frightened
        {
            get
            {
                return ConditionValue("Frightened");
            }

            set
            {
                SetConditionValue("Frightened", value);
            }
        }

        public int FrightenedFloor
        {
            get
            {
                return ConditionFloor("Frightened");
            }

            set
            {
                SetConditionFloor("Frightened", value);
            }
        }

        public int Enfeebled
        {
            get
            {
                return ConditionValue("Enfeebled");
            }

            set
            {
                SetConditionValue("Enfeebled", value);
            }
        }

        public bool Muzzled
        {
            get
            {
                return HasFlag("Muzzled");
            }

            set
            {
                SetFlag("Muzzled", value);
            }
        }

        public bool Charmed
        {
            get
            {
                return HasFlag("Charmed");
            }

            set
            {
                SetFlag("Charmed", value);
            }
        }

        public string Commanded
        {
            get
            {
                if (HasFlag("Commanded"))
                {
                    return "Halt";
                }
                else
                {
                    return "";
                }
            }

            set
            {
                SetFlag("Commanded", !string.IsNullOrEmpty(value));
            }
        }

        public bool Concealed
        {
            get
            {
                return HasFlag("Concealed");
            }

            set
            {
                SetFlag("Concealed", value);
            }
        }

        public int ResistanceFire
        {
            get
            {
                return Resistance("Fire");
            }

            set
            {
                SetResistance("Fire", value);
            }
        }

        public bool Dying
        {
            get
            {
                return DyingValue > 0;
            }

            set
            {
                if (value)
                {
                    if (DyingValue == 0)
                    {
                        DyingValue = 1;
                    }
                }
                else
                {
                    DyingValue = 0;
                }
            }
        }

        internal bool Incapacitated => Dead || KnockedOut || Dying || Character.MaxHP > 0 && Character.CurrentHP <= 0;

        public List<Weapon> ListWeapon { get; internal set; }

        internal CharacterCombat(PlayerCharacter Character)
        {
            this.Character = Character;
            Conditions = new List<ActiveCondition>();
            Defenses = new List<TypedDefense>();
            Slots = new int[11];
            CombatSpellLoadout = new List<SpellCard>();
            Feats = new List<Trait>();
            Persistent = new List<DamagePacket>();
            BreakPackets = new List<DamagePacket>();
        }

        public void Equip(Weapon Weapon)
        {
            Character.Combat.Weapon = Weapon;
            OtherWeapon = null;
            if (ListWeapon == null)
            {
                ListWeapon = new List<Weapon>();
            }

            ListWeapon.Clear();
            if (Weapon != null)
            {
                ListWeapon.Add(Weapon);
            }
        }

        public void Hold(Weapon Weapon)
        {
            if (ListWeapon == null)
            {
                ListWeapon = new List<Weapon>();
            }

            if (Weapon != null)
            {
                ListWeapon.Add(Weapon);
                if (Character.Combat.Weapon == null)
                {
                    Character.Combat.Weapon = Weapon;
                }
                else if (OtherWeapon == null)
                {
                    OtherWeapon = Weapon;
                }
            }
        }

        public Weapon EquippedWeapon()
        {
            if (ListWeapon == null || ListWeapon.Count == 0)
            {
                return null;
            }

            return ListWeapon[0];
        }

        public WeaponVisual CarriedShieldVisual()
        {
            if (!HasShield)
            {
                return null;
            }

            Weapon HeldWeapon = CurrentWeapon();
            if (HeldWeapon == null || HeldWeapon.HandType != Weapon.HandTypes.OneHand || HeldWeapon.WeaponType != Weapon.WeaponTypes.Melee || HeldWeapon.Visual == null
                || string.IsNullOrWhiteSpace(HeldWeapon.Visual.ModelPath) || (HeldWeapon.Visual.BoneName != "RightHand"
                && !HeldWeapon.Visual.BoneName.EndsWith(":RightHand", StringComparison.Ordinal)))
            {
                return null;
            }

            if (ShieldVisual == null)
            {
                string GripPath = Path.Combine("Content", "Life Sim", "Assets", "Models", "Weapons", "Heater Shield.grip.json");
                ShieldVisual = WeaponVisual.FromJson(File.ReadAllText(GripPath));
            }

            if (string.IsNullOrWhiteSpace(ShieldVisual.ModelPath))
            {
                return null;
            }

            return ShieldVisual;
        }

        public Weapon CurrentWeapon()
        {
            if (Form != null && Form.Strike != null)
            {
                return Form.Strike;
            }

            return Weapon;
        }

        internal void WriteCombatScores()
        {
            if (!PrintedArmor || AC <= 0)
            {
                if (WornArmor != null)
                {
                    ItemArmor = WornArmor.ItemBonus;
                    DexCap = WornArmor.DexCap;
                    ArmorProficiency = Training(WornArmor.Category);
                }
                else
                {
                    DexCap = -1;
                    ItemArmor = 0;
                    ArmorProficiency = Training("Unarmored");
                }

                AC = PracticeMath.GearArmorClass(Character.DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            }

            if (Character.Ancestry == null || Character.Ancestry.Speed == 0)
            {
                SpeedFeet = 25;
            }
            else
            {
                SpeedFeet = Character.Ancestry.Speed;
            }
            Perception = Score("Perception", Character.WIS);
            Fortitude = Score("Fortitude", Character.CON);
            Reflex = Score("Reflex", Character.DEX);
            Will = Score("Will", Character.WIS);
            Athletics = Score("Athletics", Character.STR);
        }

        public PlayerCharacter PrepareForFight()
        {
            if (string.IsNullOrEmpty(Character.Name))
            {
                Character.Name = "Creature";
            }

            Side = SkirmishSide.Monster;
            PrintedArmor = false;
            Dictionary<string, ProficiencyLink> DicSelectedSource;

            if (Character.Ancestry == null)
            {
                DicSelectedSource = null;
            }
            else
            {
                DicSelectedSource = Character.Ancestry.DicProficiencyLevelByName;
            }

            TakeProficiencies(DicSelectedSource);
            Dictionary<string, ProficiencyLink> DicSelectedSource2;

            if (Character.Background == null)
            {
                DicSelectedSource2 = null;
            }
            else
            {
                DicSelectedSource2 = Character.Background.DicProficiencyLevelByName;
            }

            TakeProficiencies(DicSelectedSource2);
            Dictionary<string, ProficiencyLink> DicSelectedSource3;

            if (Character.Class == null)
            {
                DicSelectedSource3 = null;
            }
            else
            {
                DicSelectedSource3 = Character.Class.DicProficiencyLevelByName;
            }

            TakeProficiencies(DicSelectedSource3);
            Dictionary<string, ProficiencyLink> DicSelectedSource4;

            if (Character.Heritage == null)
            {
                DicSelectedSource4 = null;
            }
            else
            {
                DicSelectedSource4 = Character.Heritage.DicProficiencyLevelByName;
            }

            TakeProficiencies(DicSelectedSource4);
            int AncestryHP;
            if (Character.Ancestry == null)
            {
                AncestryHP = 0;
            }
            else
            {
                AncestryHP = Character.Ancestry.BaseHP;
            }
            int ClassHP;
            if (Character.Class == null)
            {
                ClassHP = 0;
            }
            else
            {
                ClassHP = Character.Class.BaseHP;
            }
            Character.MaxHP = PracticeMath.LevelHitPoints(AncestryHP, ClassHP, Character.CON, Character.Level);
            Character.CurrentHP = Character.MaxHP;
            DyingValue = 0;
            Wounded = 0;
            Doomed = 0;
            Dead = false;
            DyingRecoveryRemaining = 0;
            PersistentDamageRemaining = 0;
            KnockedOut = false;
            if (Character.Ancestry == null || Character.Ancestry.Speed == 0)
            {
                SpeedFeet = 25;
            }
            else
            {
                SpeedFeet = Character.Ancestry.Speed;
            }
            if (WornArmor != null)
            {
                ItemArmor = WornArmor.ItemBonus;
                DexCap = WornArmor.DexCap;
                ArmorProficiency = Training(WornArmor.Category);
            }
            else
            {
                ArmorProficiency = Training("Unarmored");
            }

            AC = PracticeMath.GearArmorClass(Character.DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            Perception = Score("Perception", Character.WIS);
            Fortitude = Score("Fortitude", Character.CON);
            Reflex = Score("Reflex", Character.DEX);
            Will = Score("Will", Character.WIS);
            Athletics = Score("Athletics", Character.STR);
            List<Trait> ListSelectedTraits;

            if (Character.Ancestry == null)
            {
                ListSelectedTraits = null;
            }
            else
            {
                ListSelectedTraits = Character.Ancestry.ListTraits;
            }

            TakeTraits(ListSelectedTraits);
            List<Trait> ListSelectedTraits2;

            if (Character.Heritage == null)
            {
                ListSelectedTraits2 = null;
            }
            else
            {
                ListSelectedTraits2 = Character.Heritage.ListTraits;
            }

            TakeTraits(ListSelectedTraits2);
            List<Trait> ListSelectedTraits3;

            if (Character.Background == null)
            {
                ListSelectedTraits3 = null;
            }
            else
            {
                ListSelectedTraits3 = Character.Background.ListTraits;
            }

            TakeTraits(ListSelectedTraits3);
            List<Trait> ListSelectedTraits4;

            if (Character.Class == null)
            {
                ListSelectedTraits4 = null;
            }
            else
            {
                ListSelectedTraits4 = Character.Class.ListTraits;
            }

            TakeTraits(ListSelectedTraits4);
            if (Character.ArrayCapability != null)
            {
                for (int C = 0; C < Character.ArrayCapability.Length; C++)
                {
                    CharacterCapability Capability = Character.ArrayCapability[C];
                    if (Capability != null)
                    {
                        TakeTraits(Capability.ListTraits);
                    }
                }
            }

            if (ListWeapon != null)
            {
                for (int W = 0; W < ListWeapon.Count; W++)
                {
                    Weapon Held = ListWeapon[W];
                    if (Held == null)
                    {
                        continue;
                    }

                    if (Weapon == null)
                    {
                        Weapon = Held;
                    }
                    else if (OtherWeapon == null)
                    {
                        OtherWeapon = Held;
                    }
                }
            }

            return Character;
        }

        private void TakeProficiencies(Dictionary<string, ProficiencyLink> DicSourceProficiency)
        {
            if (DicSourceProficiency == null)
            {
                return;
            }

            if (Character.DicProficiencyLevelByName == null)
            {
                Character.DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
            }

            foreach (KeyValuePair<string, ProficiencyLink> SourceProficiency in DicSourceProficiency)
            {
                if (!Character.DicProficiencyLevelByName.ContainsKey(SourceProficiency.Key))
                {
                    Character.DicProficiencyLevelByName.Add(SourceProficiency.Key, SourceProficiency.Value);
                }
            }
        }

        private void TakeTraits(List<Trait> ListSourceTrait)
        {
            if (ListSourceTrait == null)
            {
                return;
            }

            for (int T = 0; T < ListSourceTrait.Count; T++)
            {
                Trait SourceTrait = ListSourceTrait[T];
                if (SourceTrait == null)
                {
                    continue;
                }

                bool Empty = SourceTrait.ListEffect == null || SourceTrait.ListEffect.Count == 0;
                if (Empty && string.IsNullOrEmpty(CreatureTrait))
                {
                    CreatureTrait = SourceTrait.Name;
                    continue;
                }

                if (!Empty)
                {
                    Feats.Add(SourceTrait);
                }
            }
        }

        private int Training(string Name)
        {
            if (Character.DicProficiencyLevelByName == null || string.IsNullOrEmpty(Name))
            {
                return 0;
            }

            ProficiencyLink Link;
            if (!Character.DicProficiencyLevelByName.TryGetValue(Name, out Link) || Link == null || Link.ProficiencyRank == Proficiency.ProficiencyRanks.None)
            {
                return 0;
            }

            int Level;
            if (Character.Level < 1)
            {
                Level = 1;
            }
            else
            {
                Level = Character.Level;
            }
            return Level + PracticeMath.RankBonus(Link.ProficiencyRank);
        }

        private int Score(string Name, int Ability)
        {
            if (Character.DicProficiencyLevelByName == null)
            {
                return Ability;
            }

            ProficiencyLink Link;
            if (!Character.DicProficiencyLevelByName.TryGetValue(Name, out Link) || Link == null)
            {
                return Ability;
            }

            if (Link.ProficiencyRank == Proficiency.ProficiencyRanks.None)
            {
                return Ability;
            }

            return Ability + Character.Level + PracticeMath.RankBonus(Link.ProficiencyRank);
        }

        public ActiveCondition FindCondition(string Name)
        {
            for (int C = 0; C < Conditions.Count; C++)
            {
                if (Conditions[C].Name == Name)
                {
                    return Conditions[C];
                }
            }

            return null;
        }

        public void TakeCondition(RollCondition Incoming, PlayerCharacter Source)
        {
            if (Incoming == null)
            {
                return;
            }

            BattleCondition.Ensure(Incoming);
            if (Incoming.Scope == "Sight")
            {
                SeesConcealed = true;
                return;
            }

            ActiveCondition Have = FindCondition(Incoming.Name);
            if (Have == null)
            {
                Conditions.Add(ActiveCondition.From(Incoming, Source));
            }
            else
            {
                if (Incoming.Value > Have.Value)
                {
                    Have.Value = Incoming.Value;
                }

                if (Incoming.Floor > Have.Floor)
                {
                    Have.Floor = Incoming.Floor;
                }

                int Kept = Have.Value;
                int KeptFloor = Have.Floor;
                Have.Copy(Incoming, Source);
                Have.Value = Kept;
                Have.Floor = KeptFloor;
            }

            ActiveCondition Stored = FindCondition(Incoming.Name);
            if (Stored != null)
            {
                RaiseSpeed(Stored.Speed);
            }
        }

        public int StatusPenalty(string Roll)
        {
            int Worst = 0;
            for (int C = 0; C < Conditions.Count; C++)
            {
                ActiveCondition Condition = Conditions[C];
                if (BattleCondition.Listed(Condition.Status, Roll) && Condition.Value > Worst)
                {
                    Worst = Condition.Value;
                }
            }

            return Worst;
        }

        public int CircumstancePenalty(string Roll)
        {
            int Worst = 0;
            for (int C = 0; C < Conditions.Count; C++)
            {
                ActiveCondition Condition = Conditions[C];
                if (!BattleCondition.Listed(Condition.Circumstance, Roll))
                {
                    continue;
                }

                int Amount;
                if (Condition.CircumstanceValue > 0)
                {
                    Amount = Condition.CircumstanceValue;
                }
                else
                {
                    Amount = Condition.Value;
                }
                if (Amount > Worst)
                {
                    Worst = Amount;
                }
            }

            return Worst;
        }

        public int ActionLoss()
        {
            int Total = 0;
            for (int C = 0; C < Conditions.Count; C++)
            {
                Total += Conditions[C].Actions;
            }

            if (Total > 3)
            {
                return 3;
            }
            else
            {
                return Total;
            }
        }

        public bool LosesReaction()
        {
            for (int C = 0; C < Conditions.Count; C++)
            {
                if (Conditions[C].LosesReaction && Conditions[C].Value > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public int FlatCheckDC()
        {
            return HighestCheck(false);
        }

        public int CastCheckDC()
        {
            return HighestCheck(true);
        }

        int HighestCheck(bool Cast)
        {
            int Highest = 0;
            for (int C = 0; C < Conditions.Count; C++)
            {
                int Amount;
                if (Cast)
                {
                    Amount = Conditions[C].CastCheck;
                }
                else
                {
                    Amount = Conditions[C].FlatCheck;
                }
                if (Amount > Highest)
                {
                    Highest = Amount;
                }
            }

            return Highest;
        }

        public int Resistance(string Type)
        {
            TypedDefense Found = FindDefense(Type);
            if (Found == null)
            {
                return 0;
            }
            else
            {
                return Found.Resistance;
            }
        }

        public int Weakness(string Type)
        {
            TypedDefense Found = FindDefense(Type);
            if (Found == null)
            {
                return 0;
            }
            else
            {
                return Found.Weakness;
            }
        }

        public bool IsImmune(string Type)
        {
            TypedDefense Found = FindDefense(Type);
            return Found != null && Found.Immune;
        }

        public void SetResistance(string Type, int Amount)
        {
            Defense(Type).Resistance = Amount;
        }

        public void SetWeakness(string Type, int Amount)
        {
            Defense(Type).Weakness = Amount;
        }

        public void SetImmune(string Type, bool Immune)
        {
            Defense(Type).Immune = Immune;
        }

        public void RaiseResistance(string Type, int Amount)
        {
            TypedDefense Found = Defense(Type);
            if (Amount > Found.Resistance)
            {
                Found.Resistance = Amount;
            }
        }

        public void RaiseWeakness(string Type, int Amount)
        {
            TypedDefense Found = Defense(Type);
            if (Amount > Found.Weakness)
            {
                Found.Weakness = Amount;
            }
        }

        public void TickEndConditions()
        {
            bool SpeedChanged = false;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                if (Condition.Rounds > 0)
                {
                    Condition.Rounds--;
                    if (Condition.Rounds == 0)
                    {
                        if (Condition.Speed > 0)
                        {
                            SpeedChanged = true;
                        }

                        Conditions.RemoveAt(C);
                        continue;
                    }
                }

                if (Condition.Clock != "End")
                {
                    continue;
                }

                int Next = Condition.Value - 1;
                if (Next < Condition.Floor)
                {
                    Next = Condition.Floor;
                }

                if (Condition.Speed > 0)
                {
                    Condition.Speed = Next;
                    SpeedChanged = true;
                }

                if (Condition.Actions > 0)
                {
                    Condition.Actions = Next;
                }

                Condition.Value = Next;
                if (Next <= 0 && Condition.Floor <= 0)
                {
                    if (Condition.Speed > 0)
                    {
                        SpeedChanged = true;
                    }

                    Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                RefreshSpeed();
            }
        }

        public void ReleaseFrom(PlayerCharacter Source)
        {
            if (Source == null)
            {
                return;
            }

            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Conditions[C];
                if (Condition.Source == Source && Condition.Clock == "Source")
                {
                    Conditions.RemoveAt(C);
                }
            }
        }

        int ConditionValue(string Name)
        {
            ActiveCondition Found = FindCondition(Name);
            if (Found == null)
            {
                return 0;
            }
            else
            {
                return Found.Value;
            }
        }

        int ConditionFloor(string Name)
        {
            ActiveCondition Found = FindCondition(Name);
            if (Found == null)
            {
                return 0;
            }
            else
            {
                return Found.Floor;
            }
        }

        void SetConditionValue(string Name, int Value)
        {
            ActiveCondition Have = FindCondition(Name);
            if (Value <= 0 && (Have == null || Have.Floor <= 0))
            {
                RemoveCondition(Name);
                return;
            }

            if (Have == null)
            {
                RollCondition Made = new RollCondition();
                Made.Name = Name;
                if (Value < 1)
                {
                    Made.Value = 1;
                }
                else
                {
                    Made.Value = Value;
                }
                BattleCondition.Ensure(Made);
                Have = ActiveCondition.From(Made, null);
                Conditions.Add(Have);
            }

            Have.Value = Value;
        }

        void SetConditionFloor(string Name, int Floor)
        {
            ActiveCondition Have = FindCondition(Name);
            if (Have == null)
            {
                RollCondition Made = new RollCondition();
                Made.Name = Name;
                Made.Floor = Floor;
                BattleCondition.Ensure(Made);
                Have = ActiveCondition.From(Made, null);
                Have.Value = 0;
                Conditions.Add(Have);
            }

            Have.Floor = Floor;
        }

        bool HasFlag(string Name)
        {
            ActiveCondition Found = FindCondition(Name);
            return Found != null && Found.Flag == Name;
        }

        void SetFlag(string Name, bool On)
        {
            if (!On)
            {
                RemoveCondition(Name);
                return;
            }

            if (HasFlag(Name))
            {
                return;
            }

            RollCondition Made = new RollCondition();
            Made.Name = Name;
            BattleCondition.Ensure(Made);
            Conditions.Add(ActiveCondition.From(Made, null));
        }

        void RemoveCondition(string Name)
        {
            bool SpeedChanged = false;
            for (int C = Conditions.Count - 1; C >= 0; C--)
            {
                if (Conditions[C].Name == Name)
                {
                    if (Conditions[C].Speed > 0)
                    {
                        SpeedChanged = true;
                    }

                    Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                RefreshSpeed();
            }
        }

        void RaiseSpeed(int Amount)
        {
            if (Amount > SpeedPenaltyFeet)
            {
                SpeedPenaltyFeet = Amount;
            }
        }

        void RefreshSpeed()
        {
            int Worst = 0;
            for (int C = 0; C < Conditions.Count; C++)
            {
                if (Conditions[C].Speed > Worst)
                {
                    Worst = Conditions[C].Speed;
                }
            }

            SpeedPenaltyFeet = Worst;
        }

        TypedDefense FindDefense(string Type)
        {
            for (int D = 0; D < Defenses.Count; D++)
            {
                if (Defenses[D].Type == Type)
                {
                    return Defenses[D];
                }
            }

            return null;
        }

        TypedDefense Defense(string Type)
        {
            TypedDefense Found = FindDefense(Type);
            if (Found != null)
            {
                return Found;
            }

            Found = new TypedDefense();
            if (Type != null)
            {
                Found.Type = Type;
            }
            else
            {
                Found.Type = "";
            }
            Defenses.Add(Found);
            return Found;
        }

        public void SetCompanionRank(int Rank)
        {
            CompanionRank = Rank;
            if (Rank >= 1)
            {
                ItemArmor += 2;
                Character.MaxHP += 16;
                Character.CurrentHP += 16;
                if (PrintedArmor)
                {
                    AC += 2;
                }

                Character.STR += 5;
            }

            if (Rank >= 2)
            {
                ItemArmor += 3;
                Character.MaxHP += 24;
                Character.CurrentHP += 24;
                if (PrintedArmor)
                {
                    AC += 3;
                }

                Character.STR += 3;

                if (Weapon != null)
                {
                    Weapon.Damage = "2d8";
                }
            }

            if (!PrintedArmor)
            {
                AC = PracticeMath.GearArmorClass(Character.DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            }
        }

        public int GetInitiative(string ProficiencyType)
        {
            int FinalInitiative = 0;

            ProficiencyLink FoundProficiency;
            if (Character.DicProficiencyLevelByName.TryGetValue(ProficiencyType, out FoundProficiency))
            {
                FinalInitiative = FoundProficiency.GetValue();
            }

            return FinalInitiative;
        }
    }
}
