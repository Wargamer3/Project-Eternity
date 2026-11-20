using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class PlayerCharacter
    {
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
        bool StartingCombatLoadoutApplied;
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
        public int LeapFeet;
        public int DyingValue;
        public int Wounded;
        public int Doomed;
        public bool Dead;
        public double DyingRecoveryRemaining;
        public double PersistentDamageRemaining;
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
        public bool KnockedOut;
        internal bool Incapacitated => Dead || KnockedOut || Dying || MaxHP > 0 && CurrentHP <= 0;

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

        void WriteCombatScores()
        {
            if (!PrintedArmor || AC <= 0)
            {
                if (WornArmor != null)
                {
                    ItemArmor = WornArmor.ItemBonus;
                    DexCap = WornArmor.DexCap;
                    ArmorProficiency = Training(this, WornArmor.Category);
                }
                else
                {
                    DexCap = -1;
                    ItemArmor = 0;
                    ArmorProficiency = Training(this, "Unarmored");
                }

                AC = PracticeMath.GearArmorClass(DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            }

            if (Ancestry == null || Ancestry.Speed == 0)
            {
                SpeedFeet = 25;
            }
            else
            {
                SpeedFeet = Ancestry.Speed;
            }
            Perception = Score(this, "Perception", WIS);
            Fortitude = Score(this, "Fortitude", CON);
            Reflex = Score(this, "Reflex", DEX);
            Will = Score(this, "Will", WIS);
            Athletics = Score(this, "Athletics", STR);
        }

        public PlayerCharacter PrepareForFight()
        {
            if (string.IsNullOrEmpty(Name))
            {
                Name = "Creature";
            }

            Side = SkirmishSide.Monster;
            PrintedArmor = false;
            Dictionary<string, ProficiencyLink> DicSelectedSource;

            if (Ancestry == null)
            {
                DicSelectedSource = null;
            }
            else
            {
                DicSelectedSource = Ancestry.DicProficiencyLevelByName;
            }

            TakeProficiencies(this, DicSelectedSource);
            Dictionary<string, ProficiencyLink> DicSelectedSource2;

            if (Background == null)
            {
                DicSelectedSource2 = null;
            }
            else
            {
                DicSelectedSource2 = Background.DicProficiencyLevelByName;
            }

            TakeProficiencies(this, DicSelectedSource2);
            Dictionary<string, ProficiencyLink> DicSelectedSource3;

            if (Class == null)
            {
                DicSelectedSource3 = null;
            }
            else
            {
                DicSelectedSource3 = Class.DicProficiencyLevelByName;
            }

            TakeProficiencies(this, DicSelectedSource3);
            Dictionary<string, ProficiencyLink> DicSelectedSource4;

            if (Heritage == null)
            {
                DicSelectedSource4 = null;
            }
            else
            {
                DicSelectedSource4 = Heritage.DicProficiencyLevelByName;
            }

            TakeProficiencies(this, DicSelectedSource4);
            int AncestryHP;
            if (Ancestry == null)
            {
                AncestryHP = 0;
            }
            else
            {
                AncestryHP = Ancestry.BaseHP;
            }
            int ClassHP;
            if (Class == null)
            {
                ClassHP = 0;
            }
            else
            {
                ClassHP = Class.BaseHP;
            }
            MaxHP = PracticeMath.LevelHitPoints(AncestryHP, ClassHP, CON, Level);
            CurrentHP = MaxHP;
            DyingValue = 0;
            Wounded = 0;
            Doomed = 0;
            Dead = false;
            DyingRecoveryRemaining = 0;
            PersistentDamageRemaining = 0;
            KnockedOut = false;
            if (Ancestry == null || Ancestry.Speed == 0)
            {
                SpeedFeet = 25;
            }
            else
            {
                SpeedFeet = Ancestry.Speed;
            }
            if (WornArmor != null)
            {
                ItemArmor = WornArmor.ItemBonus;
                DexCap = WornArmor.DexCap;
                ArmorProficiency = Training(this, WornArmor.Category);
            }
            else
            {
                ArmorProficiency = Training(this, "Unarmored");
            }

            AC = PracticeMath.GearArmorClass(DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            Perception = Score(this, "Perception", WIS);
            Fortitude = Score(this, "Fortitude", CON);
            Reflex = Score(this, "Reflex", DEX);
            Will = Score(this, "Will", WIS);
            Athletics = Score(this, "Athletics", STR);
            List<Trait> ListSelectedTraits;

            if (Ancestry == null)
            {
                ListSelectedTraits = null;
            }
            else
            {
                ListSelectedTraits = Ancestry.ListTraits;
            }

            TakeTraits(this, ListSelectedTraits);
            List<Trait> ListSelectedTraits2;

            if (Heritage == null)
            {
                ListSelectedTraits2 = null;
            }
            else
            {
                ListSelectedTraits2 = Heritage.ListTraits;
            }

            TakeTraits(this, ListSelectedTraits2);
            List<Trait> ListSelectedTraits3;

            if (Background == null)
            {
                ListSelectedTraits3 = null;
            }
            else
            {
                ListSelectedTraits3 = Background.ListTraits;
            }

            TakeTraits(this, ListSelectedTraits3);
            List<Trait> ListSelectedTraits4;

            if (Class == null)
            {
                ListSelectedTraits4 = null;
            }
            else
            {
                ListSelectedTraits4 = Class.ListTraits;
            }

            TakeTraits(this, ListSelectedTraits4);
            if (ArrayCapability != null)
            {
                for (int C = 0; C < ArrayCapability.Length; C++)
                {
                    CharacterCapability Capability = ArrayCapability[C];
                    if (Capability != null)
                    {
                        TakeTraits(this, Capability.ListTraits);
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

            return this;
        }

        static void TakeProficiencies(PlayerCharacter Hero, Dictionary<string, ProficiencyLink> Source)
        {
            if (Hero == null || Source == null)
            {
                return;
            }

            if (Hero.DicProficiencyLevelByName == null)
            {
                Hero.DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
            }

            foreach (KeyValuePair<string, ProficiencyLink> Pair in Source)
            {
                if (!Hero.DicProficiencyLevelByName.ContainsKey(Pair.Key))
                {
                    Hero.DicProficiencyLevelByName.Add(Pair.Key, Pair.Value);
                }
            }
        }


        static void TakeTraits(PlayerCharacter Body, List<Trait> Traits)
        {
            if (Body == null || Traits == null)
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

                bool Empty = Trait.ListEffect == null || Trait.ListEffect.Count == 0;
                if (Empty && string.IsNullOrEmpty(Body.CreatureTrait))
                {
                    Body.CreatureTrait = Trait.Name;
                    continue;
                }

                if (!Empty)
                {
                    Body.Feats.Add(Trait);
                }
            }
        }


        static int Training(PlayerCharacter Hero, string Name)
        {
            if (Hero == null || Hero.DicProficiencyLevelByName == null || string.IsNullOrEmpty(Name))
            {
                return 0;
            }

            ProficiencyLink Link;
            if (!Hero.DicProficiencyLevelByName.TryGetValue(Name, out Link) || Link == null || Link.ProficiencyRank == Proficiency.ProficiencyRanks.None)
            {
                return 0;
            }

            int Level;
            if (Hero.Level < 1)
            {
                Level = 1;
            }
            else
            {
                Level = Hero.Level;
            }
            return Level + PracticeMath.RankBonus(Link.ProficiencyRank);
        }


        static int Score(PlayerCharacter Hero, string Name, int Ability)
        {
            if (Hero == null || Hero.DicProficiencyLevelByName == null)
            {
                return Ability;
            }

            ProficiencyLink Link;
            if (!Hero.DicProficiencyLevelByName.TryGetValue(Name, out Link) || Link == null)
            {
                return Ability;
            }

            if (Link.ProficiencyRank == Proficiency.ProficiencyRanks.None)
            {
                return Ability;
            }

            return Ability + Hero.Level + PracticeMath.RankBonus(Link.ProficiencyRank);
        }

        public PlayerCharacter Copy()
        {
            PlayerCharacter Body = new PlayerCharacter(null, null, Vector3.Zero);
            Body.Name = Name;
            Body.Side = Side;
            Body.PrintedArmor = PrintedArmor;
            Body.AC = AC;
            Body.MaxHP = MaxHP;
            Body.CurrentHP = MaxHP;
            Body.SpeedFeet = SpeedFeet;
            Body.Perception = Perception;
            Body.Fortitude = Fortitude;
            Body.Reflex = Reflex;
            Body.Will = Will;
            Body.Athletics = Athletics;
            Body.CreatureTrait = CreatureTrait;
            Body.Level = Level;
            Body.STR = STR;
            Body.DEX = DEX;
            Body.CON = CON;
            Body.INT = INT;
            Body.WIS = WIS;
            Body.CHA = CHA;
            Body.DexCap = DexCap;
            Body.ItemArmor = ItemArmor;
            Body.ArmorProficiency = ArmorProficiency;
            Body.DicProficiencyLevelByName = DicProficiencyLevelByName;
            Body.Ancestry = Ancestry;
            Body.Class = Class;
            Body.Weapon = FightRoll.CopyWeapon(Weapon);
            Body.OtherWeapon = FightRoll.CopyWeapon(OtherWeapon);
            Body.Feats = Feats;
            for (int C = 0; C < Conditions.Count; C++)
            {
                ActiveCondition Source = Conditions[C];
                ActiveCondition Copy = new ActiveCondition();
                Copy.Name = Source.Name;
                Copy.Value = Source.Value;
                Copy.Floor = Source.Floor;
                Copy.Status = Source.Status;
                Copy.Circumstance = Source.Circumstance;
                Copy.CircumstanceValue = Source.CircumstanceValue;
                Copy.Actions = Source.Actions;
                Copy.FlatCheck = Source.FlatCheck;
                Copy.CastCheck = Source.CastCheck;
                Copy.Clock = Source.Clock;
                Copy.Rounds = Source.Rounds;
                Copy.Flag = Source.Flag;
                Copy.Speed = Source.Speed;
                Copy.LosesReaction = Source.LosesReaction;
                Copy.Help = Source.Help;
                Copy.Weight = Source.Weight;
                Copy.Source = Source.Source;
                Body.Conditions.Add(Copy);
            }

            for (int D = 0; D < Defenses.Count; D++)
            {
                TypedDefense Source = Defenses[D];
                Body.Defenses.Add(new TypedDefense { Type = Source.Type, Resistance = Source.Resistance, Weakness = Source.Weakness, Immune = Source.Immune });
            }

            Body.SpeedPenaltyFeet = SpeedPenaltyFeet;
            Body.SeesConcealed = SeesConcealed;
            return Body;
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
                MaxHP += 16;
                CurrentHP += 16;
                if (PrintedArmor)
                {
                    AC += 2;
                }

                STR += 5;
            }

            if (Rank >= 2)
            {
                ItemArmor += 3;
                MaxHP += 24;
                CurrentHP += 24;
                if (PrintedArmor)
                {
                    AC += 3;
                }

                STR += 3;

                if (Weapon != null)
                {
                    Weapon.Damage = "2d8";
                }
            }

            if (!PrintedArmor)
            {
                AC = PracticeMath.GearArmorClass(DEX, DexCap, ItemArmor, ArmorProficiency, 0);
            }
        }
    }
}
