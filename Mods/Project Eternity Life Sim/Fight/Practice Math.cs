using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class PracticeMath
    {
        private const int UsualSpeedFeet = 25;
        // The penalty of a ranged attack for each range increment beyond the first.
        public const int IncrementPenalty = 2;
        public const float FeetToMeters = 0.3048f;
        public const float UnitsPerMeter = 32f;

        // The groups of the weapons made to be shot or thrown.
        private static readonly List<Weapon.WeaponGroups> ListRangedGroup = new List<Weapon.WeaponGroups>()
        {
            Weapon.WeaponGroups.Bow,
            Weapon.WeaponGroups.Crossbow,
            Weapon.WeaponGroups.Firearm,
            Weapon.WeaponGroups.Sling,
            Weapon.WeaponGroups.Dart,
            Weapon.WeaponGroups.Bomb,
        };

        public static int MapPenalty(int StrikesThisTurn)
        {
            if (StrikesThisTurn <= 0)
            {
                return 0;
            }

            if (StrikesThisTurn == 1)
            {
                return 5;
            }

            return 10;
        }

        public static int RankBonus(Proficiency.ProficiencyRanks Rank)
        {
            return LifeSimCharacterParams.Rules.GetRankBonus(Rank);
        }

        // The Speed its people gives a creature, before what changes it.
        public static int GetOwnLandSpeedFeet(PlayerCharacter Who)
        {
            if (Who.Ancestry != null && Who.Ancestry.Speed > 0)
            {
                return Who.Ancestry.Speed;
            }

            return UsualSpeedFeet;
        }

        // What a creature moves in water: its swim Speed or, without one, what a success to Swim gives, 10 feet and 5 more for each 20 feet of its land Speed. That check isn't
        // rolled. A creature of the bestiary moves at its printed Speed wherever it lives.
        private static int GetSwimSpeedFeet(PlayerCharacter Who, int LandSpeedFeet)
        {
            CharacterCombat Combat = Who.Combat;
            if (Combat.SwimSpeedFeet > 0)
            {
                return Combat.SwimSpeedFeet + Combat.SwimSpeedBonusFeet;
            }

            if (Who.Class == null)
            {
                return LandSpeedFeet;
            }

            return 10 + LandSpeedFeet / 20 * 5 + Combat.SwimCheckBonusFeet;
        }

        public static int LandSpeedFeet(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return 25;
            }

            int Speed = 25;
            int PenaltyFeet = Who.Combat.SpeedPenaltyFeet + Who.Combat.GetStanceSpeedPenaltyFeet();
            if (Who.BattleForm.HasForm())
            {
                Speed = Who.BattleForm.GetLandSpeedFeet();
            }
            else
            {
                Speed = GetOwnLandSpeedFeet(Who);
                if (Who.Combat.FinnedLandSpeedFeet > 0)
                {
                    Speed = Who.Combat.FinnedLandSpeedFeet;
                }
                else
                {
                    Speed += Who.Combat.GetRunningSpeedFeet();
                }

                Speed += Who.AutomaticBonuses.GetSpeedBonusFeet();
                if (EncounterWater.IsInWater(Who))
                {
                    Speed = GetSwimSpeedFeet(Who, Speed);
                }

                // The armor and the shield never slow it under 5 feet.
                PenaltyFeet += System.Math.Min(Who.Combat.GetGearSpeedPenaltyFeet(), System.Math.Max(0, Speed - 5));
            }

            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Who);
            if (Move != null && Move.Rules.IgnoresSpeedPenalties)
            {
                PenaltyFeet = 0;
            }

            int BonusFeet = Who.ActiveSpells.GetStatusSpeedBonusFeet() + Who.ActiveSpells.GetBonus("Circumstance", "Speed");
            int EasedPenaltyFeet = System.Math.Max(0, PenaltyFeet - Who.Combat.SpeedPenaltyReliefFeet);
            int FreeSpeed = System.Math.Max(0, Speed + BonusFeet - EasedPenaltyFeet);
            int EffectiveSpeed = Who.Inventory.AdjustSpeedForEncumbrance(FreeSpeed);
            // What eases its penalties eases a single one: that of its load when nothing else slows it.
            if (PenaltyFeet == 0)
            {
                EffectiveSpeed = System.Math.Min(FreeSpeed, EffectiveSpeed + Who.Combat.SpeedPenaltyReliefFeet);
            }

            return Who.Combat.GetFlightLandSpeed(EffectiveSpeed);
        }

        public static float StrideMeters(PlayerCharacter Who)
        {
            return LandSpeedFeet(Who) * FeetToMeters;
        }

        public static float StrideUnits(PlayerCharacter Who)
        {
            return StrideMeters(Who) * UnitsPerMeter;
        }

        public static bool StrideFits(float PathMeters, float BudgetMeters)
        {
            return PathMeters <= BudgetMeters + 0.001f;
        }

        public static float PathLength(IList<AutomatedAction> Steps)
        {
            float Total = 0f;
            if (Steps == null)
            {
                return Total;
            }

            for (int S = 0; S < Steps.Count; S++)
            {
                FollowPath Path = Steps[S] as FollowPath;
                if (Path == null || Path.Segments == null)
                {
                    continue;
                }

                for (int I = 0; I < Path.Segments.Count; I++)
                {
                    Total += LengthOf(Path.Segments[I].Polyline);
                }
            }

            return Total;
        }

        public static float LengthOf(IList<Vector3> Polyline)
        {
            float Total = 0f;
            if (Polyline == null)
            {
                return Total;
            }

            for (int P = 1; P < Polyline.Count; P++)
            {
                Total += Vector3.Distance(Polyline[P - 1], Polyline[P]);
            }

            return Total;
        }

        public static int AttackBonus(PlayerCharacter Who, Weapon Weapon)
        {
            return AttackBonus(Who, Weapon, AbilityModifier(Who, Weapon));
        }

        public static int AttackBonus(PlayerCharacter Who, Weapon Weapon, int Ability)
        {
            if (Who != null && Who.Combat.FreedWeapon != null)
            {
                return Who.Combat.FreedWeapon.Rules.AttackModifier;
            }

            if (Weapon != null && Weapon.HasPrintedAttackBonus)
            {
                return Weapon.PrintedAttackBonus;
            }
            if (Who == null)
            {
                return Ability;
            }

            Proficiency.ProficiencyRanks Rank = GetWeaponProficiencyRank(Who, Weapon);
            if (Rank == Proficiency.ProficiencyRanks.None && Who.Combat.AddsLevelWhenUntrained)
            {
                return Ability + Who.Level + Who.AutomaticBonuses.AttackBonus + Who.ActiveSpells.GetMythicBonus(RollNames.Attack, Who.Level);
            }

            if (Rank == Proficiency.ProficiencyRanks.None)
            {
                return Ability + Who.AutomaticBonuses.AttackBonus + Who.ActiveSpells.GetMythicBonus(RollNames.Attack, 0);
            }

            int TrainedBonus = Who.Level + RankBonus(Rank);
            return Ability + TrainedBonus + Who.AutomaticBonuses.AttackBonus + Who.ActiveSpells.GetMythicBonus(RollNames.Attack, TrainedBonus);
        }

        // The best modifier of the character for an attack at range, without a weapon: with the ranged weapons it is the most proficient with, or with the spells it casts.
        public static int GetBestRangedAttackBonus(PlayerCharacter Who)
        {
            int BestBonus = Who.Combat.GetBestSpellAttackModifier();
            foreach (Weapon.WeaponGroups RangedGroup in ListRangedGroup)
            {
                foreach (Weapon.WeaponCategories Category in System.Enum.GetValues<Weapon.WeaponCategories>())
                {
                    Weapon RangedWeapon = new Weapon();
                    RangedWeapon.WeaponType = Weapon.WeaponTypes.Range;
                    RangedWeapon.WeaponGroup = RangedGroup;
                    RangedWeapon.WeaponCategory = Category;
                    BestBonus = System.Math.Max(BestBonus, AttackBonus(Who, RangedWeapon));
                }
            }

            return BestBonus;
        }

        public static int AbilityModifier(PlayerCharacter Who, Weapon Weapon)
        {
            if (Who == null)
            {
                return 0;
            }

            if (Weapon != null && Weapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                return Who.DEX;
            }

            return Who.STR;
        }

        public static StrikeDegree Degree(int Natural, int Bonus, int Penalty, int ArmorClass)
        {
            int Delta = Natural + Bonus - Penalty - ArmorClass;
            StrikeDegree Result;
            if (Delta >= 10)
            {
                Result = StrikeDegree.CriticalSuccess;
            }
            else if (Delta >= 0)
            {
                Result = StrikeDegree.Success;
            }
            else if (Delta <= -10)
            {
                Result = StrikeDegree.CriticalFailure;
            }
            else
            {
                Result = StrikeDegree.Failure;
            }

            if (Natural == 20)
            {
                return Improve(Result);
            }

            if (Natural == 1)
            {
                return Worsen(Result);
            }

            return Result;
        }

        public static float WeaponReach(Weapon Weapon)
        {
            float Meters = 2f;
            if (Weapon != null && Weapon.FarRange > 0f)
            {
                Meters = Weapon.FarRange;
            }

            return Meters * UnitsPerMeter;
        }

        public static float DistanceToEdge(Vector3 Who, FurnitureItem Box)
        {
            if (Box == null)
            {
                return float.MaxValue;
            }

            float Along;
            float Across;
            Box.MapToLocal(Who.X, Who.Y, out Along, out Across);
            float HalfW = Box.Width * 0.5f;
            float HalfL = Box.Length * 0.5f;
            float DX = 0f;
            if (Along > HalfW)
            {
                DX = Along - HalfW;
            }
            else if (Along < -HalfW)
            {
                DX = Along + HalfW;
            }

            float DY = 0f;
            if (Across > HalfL)
            {
                DY = Across - HalfL;
            }
            else if (Across < -HalfL)
            {
                DY = Across + HalfL;
            }

            return (float)System.Math.Sqrt(DX * DX + DY * DY);
        }

        public static bool InReach(PlayerCharacter Who, FurnitureItem Dummy, Weapon Weapon)
        {
            if (Who == null)
            {
                return false;
            }

            return DistanceToEdge(ChunkOrigin.ChunkToPiece(Who, Dummy, Who.Position), Dummy) <= WeaponReach(Weapon);
        }

        public static bool Busy(PlayerCharacter Who)
        {
            if (Who == null || Who.Orders.ListAIObjective == null)
            {
                return false;
            }

            for (int A = 0; A < Who.Orders.ListAIObjective.Count; A++)
            {
                AIObjective Order = Who.Orders.ListAIObjective[A];
                if (Order != null && Order.ListRemainingStep != null && Order.ListRemainingStep.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static DamageExpression ParseDamage(string Text)
        {
            DamageExpression Made;
            Made.Count = 1;
            Made.Faces = 4;
            Made.Bonus = 0;
            if (string.IsNullOrEmpty(Text))
            {
                return Made;
            }

            string Body = Text.Replace(" ", "");
            if (Body.Length == 0)
            {
                return Made;
            }

            int SignAt = Body.IndexOf('+');
            if (SignAt < 0)
            {
                SignAt = Body.IndexOf('-');
            }

            if (SignAt > 0)
            {
                int Bonus;
                if (int.TryParse(Body.Substring(SignAt + 1), out Bonus))
                {
                    if (Body[SignAt] == '-')
                    {
                        Made.Bonus = -Bonus;
                    }
                    else
                    {
                        Made.Bonus = Bonus;
                    }
                }

                Body = Body.Substring(0, SignAt);
            }

            int Dice = Body.IndexOf('d');
            if (Dice < 0)
            {
                int Flat;
                if (int.TryParse(Body, out Flat) && Flat > 0)
                {
                    Made.Count = 0;
                    Made.Faces = 0;
                    Made.Bonus += Flat;
                }

                return Made;
            }

            if (Dice > 0)
            {
                int Count;
                if (int.TryParse(Body.Substring(0, Dice), out Count) && Count > 0)
                {
                    Made.Count = Count;
                }
            }

            int Faces;
            if (int.TryParse(Body.Substring(Dice + 1), out Faces) && Faces > 0)
            {
                Made.Faces = Faces;
            }

            return Made;
        }

        public static int Damage(string Text, int Ability, bool AddAbility, bool Critical, int[] Rolls)
        {
            DamageExpression Dice = ParseDamage(Text);
            int Total = Dice.Bonus;
            for (int E = 0; E < Dice.Count; E++)
            {
                int Face;
                if (Rolls != null && E < Rolls.Length)
                {
                    Face = Rolls[E];
                }
                else if (Dice.Faces < 1)
                {
                    Face = 0;
                }
                else
                {
                    Face = RandomHelper.Next(Dice.Faces) + 1;
                }

                if (Dice.Faces > 0)
                {
                    if (Face < 1)
                    {
                        Face = 1;
                    }
                    else if (Face > Dice.Faces)
                    {
                        Face = Dice.Faces;
                    }
                }

                Total += Face;
            }

            if (AddAbility)
            {
                Total += Ability;
            }

            if (Critical)
            {
                Total *= 2;
            }

            if (Total < 0)
            {
                return 0;
            }

            return Total;
        }

        public static StrikeRoll Prepare(PlayerCharacter Who, Weapon Weapon, int StrikesAlreadyMade, int StrikesWithThisWeapon, bool MissedWithThisWeapon, float Distance)
        {
            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = Who;
            Roll.Weapon = Weapon;
            if (Weapon != null)
            {
                Weapon.EnsureTraits();
                Roll.DamageType = Weapon.DamageType;
            }

            Roll.StrikesAlreadyMade = StrikesAlreadyMade;
            Roll.StrikesWithThisWeapon = StrikesWithThisWeapon;
            Roll.MissedWithThisWeapon = MissedWithThisWeapon;
            Roll.Distance = Distance;
            Roll.UntypedPenalty = MapPenalty(StrikesAlreadyMade);
            bool Melee = Weapon == null || Weapon.WeaponType != Weapon.WeaponTypes.Range;
            int Strength;
            if (Who == null)
            {
                Strength = 0;
            }
            else
            {
                Strength = Who.STR;
            }
            int Dexterity;
            if (Who == null)
            {
                Dexterity = 0;
            }
            else
            {
                Dexterity = Who.DEX;
            }
            if (Melee)
            {
                Roll.AttackAbility = Strength;
            }
            else
            {
                Roll.AttackAbility = Dexterity;
            }

            // Printed bestiary damage already holds the ability. The strength of the arm adds to a weapon thrown.
            if (Weapon == null || (Melee && !Weapon.HasPrintedAttackBonus) || Weapon.CanBeThrown())
            {
                Roll.DamageAbility = Strength;
            }
            else
            {
                Roll.DamageAbility = 0;
            }
            string SelectedText;

            if (Weapon == null)
            {
                SelectedText = null;
            }
            else
            {
                SelectedText = Weapon.Damage;
            }

            DamageExpression Dice = ParseDamage(SelectedText);
            Roll.DiceCount = Dice.Count;
            Roll.WeaponDiceCount = Dice.Count;
            Roll.DiceFaces = Dice.Faces;
            Roll.FlatBonus = Dice.Bonus;
            if (Who != null)
            {
                Roll.RaiseWeaponDice(Who.AutomaticBonuses.WeaponDiceCount);
            }

            return Roll;
        }

        public static void AlterAttack(StrikeRoll Roll)
        {
            EachEffect(Roll, true);
            if (Roll != null)
            {
                if (Roll.Who != null)
                {
                    FightRoll.RunTraits(Roll.Who.Class.ListTraits, Roll);
                }
                Roll.ApplyLethalCircumstancePenalty();
            }
        }

        public static void AlterDamage(StrikeRoll Roll)
        {
            EachEffect(Roll, false);
        }

        // The die that many sizes larger, up to a d12, the largest a weapon has.
        public static int GetLargerDieFaces(int Faces, int Steps)
        {
            if (Faces < 4)
            {
                return Faces;
            }

            if (Steps < 0)
            {
                return System.Math.Max(4, Faces + Steps * 2);
            }

            return System.Math.Max(Faces, System.Math.Min(12, Faces + Steps * 2));
        }

        public static int ResolveDamage(StrikeRoll Roll, int[] Rolls, int[] ExtraRolls)
        {
            if (Roll == null)
            {
                return 0;
            }

            int Total = Roll.FlatBonus + Roll.DamageAbility + Roll.ExtraDamage + Roll.WeaponSpecializationDamage + Roll.CircumstanceDamageBonus + Roll.StatusDamageBonus;
            List<int> ListFace = new List<int>();
            Roll.WeaponDiceDamage = 0;
            ListFace.AddRange(RollWeaponDice(Roll, Rolls));
            for (int I = 0; I < Roll.DiceCount; I++)
            {
                Total += ListFace[I];
                if (I < Roll.WeaponDiceCount)
                {
                    Roll.WeaponDiceDamage += ListFace[I];
                }
            }
            Roll.ListDamageDetail.Add("  Weapon: " + Roll.DiceCount + "d" + Roll.DiceFaces + " " + FightRoll.FormatFaces(ListFace) + " + " + Roll.FlatBonus + " flat + " + Roll.DamageAbility + " ability + "
                + Roll.ExtraDamage + " extra + " + Roll.WeaponSpecializationDamage + " specialization + " + Roll.CircumstanceDamageBonus + " circumstance + " + Roll.StatusDamageBonus + " status");

            Roll.PrecisionDamage = 0;
            foreach (AddedPrecisionDice DealtDice in Roll.GetPrecisionDice())
            {
                ListFace.Clear();
                for (int P = 0; P < DealtDice.DiceCount; P++)
                {
                    ListFace.Add(System.Math.Max(Roll.MinimumPrecisionFace, RollDie(Roll, DealtDice.DiceFaces, P, null)));
                    Total += ListFace[P];
                    Roll.PrecisionDamage += ListFace[P];
                }

                Roll.ListDamageDetail.Add("  Precision: " + DealtDice.DiceCount + "d" + DealtDice.DiceFaces + " " + FightRoll.FormatFaces(ListFace));
            }

            if (Roll.DoublesDamage())
            {
                Total *= 2;
                Roll.PrecisionDamage *= 2;
                Roll.ListDamageDetail.Add("  Critical: doubled = " + Total);
            }

            if (Roll.ExtraDiceCount > 0)
            {
                ListFace.Clear();
                int ExtraDiceCount = Roll.ExtraDiceCount * Roll.ExtraDiceMultiplier;
                for (int I = 0; I < ExtraDiceCount; I++)
                {
                    ListFace.Add(RollDie(Roll, Roll.ExtraFaces, I, ExtraRolls));
                    Total += ListFace[I];
                }
                Roll.ListDamageDetail.Add("  Extra: " + ExtraDiceCount + "d" + Roll.ExtraFaces + " " + FightRoll.FormatFaces(ListFace));
            }
            if (Roll.Critical && Roll.AdditionalCriticalDieFaces > 0)
            {
                int CriticalFace = RollDie(Roll, Roll.AdditionalCriticalDieFaces, Roll.ExtraDiceCount, ExtraRolls);
                Total += CriticalFace;
                Roll.ListDamageDetail.Add("  Critical die: 1d" + Roll.AdditionalCriticalDieFaces + " [" + CriticalFace + "]");
            }
            if (Roll.Critical && Roll.CriticalDamage > 0)
            {
                Total += Roll.CriticalDamage;
                Roll.ListDamageDetail.Add("  Critical hit: " + Roll.CriticalDamage + " more");
            }

            // Penalties can't take the damage of a hit below 1. An attack that deals none by itself, such as a net or glue, still deals none.
            if (Total < 1 && Roll.DiceCount * Roll.DiceFaces + Roll.FlatBonus > 0)
            {
                return 1;
            }

            if (Total < 0)
            {
                return 0;
            }

            return Total;
        }

        public static string Equation(int Natural, int Bonus, int Penalty, int CircumstanceBonus, int CircumstancePenalty)
        {
            string Text = "d20 " + Natural + " + " + Bonus;
            if (CircumstanceBonus != 0)
            {
                Text += " + " + CircumstanceBonus;
            }

            Text += " - " + Penalty;
            if (CircumstancePenalty != 0)
            {
                Text += " - " + CircumstancePenalty;
            }

            int Total = Natural + Bonus + CircumstanceBonus - Penalty - CircumstancePenalty;
            return Text + " = " + Total;
        }

        public static string Describe(int Natural, int Bonus, int Penalty, int ArmorClass, StrikeDegree Degree, int Damage, int RemainingHP)
        {
            return Describe(Natural, Bonus, Penalty, ArmorClass, Degree, Damage, RemainingHP, 0, 0);
        }

        public static string Describe(int Natural, int Bonus, int Penalty, int ArmorClass, StrikeDegree Degree, int Damage, int RemainingHP, int CircumstanceBonus, int CircumstancePenalty)
        {
            return Describe(Natural, Bonus, Penalty, ArmorClass, Degree, Damage, RemainingHP, CircumstanceBonus, CircumstancePenalty, null);
        }

        public static string Describe(int Natural, int Bonus, int Penalty, int ArmorClass, StrikeDegree Degree, int Damage, int RemainingHP, int CircumstanceBonus, int CircumstancePenalty,
            string DamageType)
        {
            string Kind = "damage";
            if (!string.IsNullOrEmpty(DamageType))
            {
                Kind = DamageType + " damage";
            }

            string EquationText = Equation(Natural, Bonus, Penalty, CircumstanceBonus, CircumstancePenalty);
            return EquationText + " vs AC " + ArmorClass + ". " + DegreeName(Degree) + ". " + Damage + " " + Kind + ". Dummy " + RemainingHP + " HP.";
        }

        public static int LevelHitPoints(int Ancestry, int ClassHitPoints, int Constitution, int Level)
        {
            if (Level < 1)
            {
                Level = 1;
            }

            return Ancestry + Level * (ClassHitPoints + Constitution);
        }

        public static int GearArmorClass(int Dexterity, int DexCap, int ItemBonus, int ProficiencyBonus, int Circumstance)
        {
            int Dex = Dexterity;
            if (DexCap >= 0 && Dex > DexCap)
            {
                Dex = DexCap;
            }

            int Total = 10 + Dex + ItemBonus + ProficiencyBonus + Circumstance;
            if (Total < 0)
            {
                return 0;
            }

            return Total;
        }

        public static float ToUnits(float Feet)
        {
            return Feet * FeetToMeters * UnitsPerMeter;
        }

        // LastUnpenalizedIncrement: the range increment up to which the attack takes no penalty, the first for most attacks.
        public static int RangeCircumstancePenalty(float DistanceUnits, float IncrementFeet, bool FarShot, int LastUnpenalizedIncrement)
        {
            return RangeCircumstancePenalty(DistanceUnits, IncrementFeet, FarShot, LastUnpenalizedIncrement, IncrementPenalty);
        }

        // PenaltyPerIncrement: the penalty for each increment beyond the first.
        public static int RangeCircumstancePenalty(float DistanceUnits, float IncrementFeet, bool FarShot, int LastUnpenalizedIncrement, int PenaltyPerIncrement)
        {
            if (IncrementFeet <= 0f || DistanceUnits <= 0f)
            {
                return 0;
            }

            float Increment = RangeIncrementUnits(IncrementFeet, FarShot);

            if (Increment <= 0f || DistanceUnits <= Increment)
            {
                return 0;
            }

            int Bands = (int)((DistanceUnits - 0.001f) / Increment);
            if (Bands < LastUnpenalizedIncrement)
            {
                return 0;
            }

            return Bands * PenaltyPerIncrement;
        }

        public static float RangeIncrementUnits(float IncrementFeet, bool FarShot)
        {
            float RangeMultiplier;

            if (FarShot)
            {
                RangeMultiplier = 2f;
            }
            else
            {
                RangeMultiplier = 1f;
            }

            return ToUnits(IncrementFeet) * (RangeMultiplier);
        }

        public static float MaximumRangeUnits(float IncrementFeet, bool FarShot)
        {
            return RangeIncrementUnits(IncrementFeet, FarShot) * 6f;
        }

        public static int CantripRank(int Level)
        {
            if (Level < 1)
            {
                return 1;
            }

            return (Level + 1) / 2;
        }

        public static int ArmorClass(PlayerCharacter Who, int Circumstance)
        {
            int Dexterity;
            if (Who == null)
            {
                Dexterity = 0;
            }
            else
            {
                Dexterity = Who.DEX;
            }
            int Total = 10 + Dexterity + Circumstance;
            if (Total < 0)
            {
                return 0;
            }

            return Total;
        }

        public static string Incoming(int Natural, int Bonus, int ArmorClass, StrikeDegree Degree, int Damage, string DamageType)
        {
            string Kind = "damage";
            if (!string.IsNullOrEmpty(DamageType))
            {
                Kind = DamageType + " damage";
            }

            string EquationText = Equation(Natural, Bonus, 0, 0, 0);
            return EquationText + " vs AC " + ArmorClass + ". " + DegreeName(Degree) + ". " + Damage + " " + Kind + ". You take 0.";
        }

        static string DegreeName(StrikeDegree Degree)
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

        // The types of damage the fighter can choose for a Strike with the weapon instead of its usual one.
        public static List<string> GetVersatileTypes(PlayerCharacter Fighter, Weapon Weapon)
        {
            List<string> ListVersatileType = new List<string>();
            if (Weapon == null)
            {
                return ListVersatileType;
            }

            Weapon.EnsureTraits();
            StrikeRoll Roll = Prepare(Fighter, Weapon, 0, 0, false, 0f);
            AlterAttack(Roll);
            foreach (string VersatileType in Roll.ListVersatileType)
            {
                if (VersatileType != Weapon.DamageType && !ListVersatileType.Contains(VersatileType))
                {
                    ListVersatileType.Add(VersatileType);
                }
            }

            return ListVersatileType;
        }

        static void EachEffect(StrikeRoll Roll, bool Attack)
        {
            if (Roll == null || Roll.Weapon == null || Roll.Weapon.ListTraits == null)
            {
                return;
            }

            if (Attack)
            {
                FightRoll.RunTraits(Roll.Weapon.ListTraits, Roll);
            }
            else
            {
                FightRoll.RunDamage(Roll.Weapon.ListTraits, Roll);
            }
        }

        // The dice of the weapon. A spell can have them rolled twice, and one of the two rolls kept.
        private static List<int> RollWeaponDice(StrikeRoll Roll, int[] Rolls)
        {
            List<int> ListFace = new List<int>();
            int Total = 0;
            for (int I = 0; I < Roll.DiceCount; I++)
            {
                ListFace.Add(RollDie(Roll, Roll.DiceFaces, I, Rolls));
                Total += ListFace[I];
            }

            SpellDamageLuck Luck = Roll.GetDamageLuck();
            if (Luck == SpellDamageLuck.None || Roll.DealsMaximumDamage)
            {
                return ListFace;
            }

            List<int> ListSecondFace = new List<int>();
            int SecondTotal = 0;
            for (int I = 0; I < Roll.DiceCount; I++)
            {
                ListSecondFace.Add(RollDie(Roll, Roll.DiceFaces, I, null));
                SecondTotal += ListSecondFace[I];
            }

            if ((Luck == SpellDamageLuck.Better) == (SecondTotal > Total))
            {
                return ListSecondFace;
            }

            return ListFace;
        }

        private static int RollDie(StrikeRoll Roll, int Faces, int Index, int[] Rolls)
        {
            if (Roll.DealsMaximumDamage)
            {
                return System.Math.Max(0, Faces);
            }

            bool IsGiven = Rolls != null && Index < Rolls.Length;
            if (Roll.SharedDice != null && Faces > 0 && !IsGiven)
            {
                return Roll.SharedDice.Roll(Faces);
            }

            return FaceOf(Faces, Index, Rolls);
        }

        static int FaceOf(int Faces, int Index, int[] Rolls)
        {
            int Face;
            if (Rolls != null && Index < Rolls.Length)
            {
                Face = Rolls[Index];
            }
            else if (Faces < 1)
            {
                Face = 0;
            }
            else
            {
                Face = RandomHelper.Next(Faces) + 1;
            }

            if (Faces > 0)
            {
                if (Face < 1)
                {
                    Face = 1;
                }
                else if (Face > Faces)
                {
                    Face = Faces;
                }
            }

            return Face;
        }

        public static StrikeDegree Improve(StrikeDegree Degree)
        {
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                return Degree;
            }

            return (StrikeDegree)((int)Degree + 1);
        }

        public static StrikeDegree Worsen(StrikeDegree Degree)
        {
            if (Degree == StrikeDegree.CriticalFailure)
            {
                return Degree;
            }

            return (StrikeDegree)((int)Degree - 1);
        }

        public static Proficiency.ProficiencyRanks GetWeaponProficiencyRank(PlayerCharacter Who, Weapon Weapon)
        {
            Proficiency.ProficiencyRanks Best = Proficiency.ProficiencyRanks.None;
            if (Who == null || Who.DicProficiencyLevelByName == null || Weapon == null)
            {
                return Best;
            }

            Proficiency.ProficiencyRanks TrainingRank = Who.Combat.GetWeaponTrainingRank(Weapon);
            // The proficiency in a whole weapon group is one rank lower for its advanced weapons, unless a training has the character use them as martial ones.
            bool IsFamiliar = Who.Combat.IsFamiliarWith(Weapon);
            bool IsLowerInGroup = Weapon.WeaponCategory == Weapon.WeaponCategories.Advanced && TrainingRank == Proficiency.ProficiencyRanks.None && !IsFamiliar;
            foreach (KeyValuePair<string, ProficiencyLink> WeaponProficiencyEntry in Who.DicProficiencyLevelByName)
            {
                if (WeaponProficiencyEntry.Value == null || !AppliesToWeapon(WeaponProficiencyEntry.Key, WeaponProficiencyEntry.Value, Weapon))
                {
                    continue;
                }

                Proficiency.ProficiencyRanks Rank = WeaponProficiencyEntry.Value.ProficiencyRank;
                if (IsLowerInGroup && Rank > Proficiency.ProficiencyRanks.None && NamesMatch(WeaponProficiencyEntry.Key, GetGroupName(Weapon)))
                {
                    Rank--;
                }

                if (Rank > Best)
                {
                    Best = Rank;
                }
            }

            if (TrainingRank > Best)
            {
                Best = TrainingRank;
            }

            if (Weapon.WeaponCategory == Weapon.WeaponCategories.Martial && Who.Combat.HasFlag(ConditionRules.MartialAsSimpleFlag))
            {
                Proficiency.ProficiencyRanks SimpleRank = GetCategoryProficiencyRank(Who, Weapon.WeaponCategories.Simple.ToString());
                if (SimpleRank > Best)
                {
                    Best = SimpleRank;
                }
            }

            if (IsFamiliar)
            {
                Proficiency.ProficiencyRanks FamiliarRank = GetFamiliarRank(Who, Weapon);
                if (FamiliarRank > Best)
                {
                    Best = FamiliarRank;
                }
            }

            if (Who.UnarmedAttacks.UsesBestProficiency(Weapon))
            {
                foreach (Weapon.WeaponCategories Category in System.Enum.GetValues<Weapon.WeaponCategories>())
                {
                    Proficiency.ProficiencyRanks CategoryRank = GetCategoryProficiencyRank(Who, Category.ToString());
                    if (CategoryRank > Best)
                    {
                        Best = CategoryRank;
                    }
                }
            }

            return Best;
        }

        // Its proficiency with a weapon it uses as one of a simpler category: a martial one as a simple weapon, an advanced one as a martial weapon.
        private static Proficiency.ProficiencyRanks GetFamiliarRank(PlayerCharacter Who, Weapon FamiliarWeapon)
        {
            if (FamiliarWeapon.WeaponCategory == Weapon.WeaponCategories.Advanced && !Who.Combat.UsesAsSimple(FamiliarWeapon))
            {
                return GetCategoryProficiencyRank(Who, Weapon.WeaponCategories.Martial.ToString());
            }

            return GetCategoryProficiencyRank(Who, Weapon.WeaponCategories.Simple.ToString());
        }

        // The rank of the creature with the weapons it is best with, whichever they are.
        public static Proficiency.ProficiencyRanks GetBestWeaponRank(PlayerCharacter Who)
        {
            Proficiency.ProficiencyRanks Best = Proficiency.ProficiencyRanks.None;
            foreach (ProficiencyLink KnownProficiency in Who.DicProficiencyLevelByName.Values)
            {
                if (KnownProficiency.LinkedProficiency.Category == Proficiency.ProficiencyCategories.Weapon && KnownProficiency.ProficiencyRank > Best)
                {
                    Best = KnownProficiency.ProficiencyRank;
                }
            }

            return Best;
        }

        // The creature's proficiency in a whole category of weapons, as simple ones.
        private static Proficiency.ProficiencyRanks GetCategoryProficiencyRank(PlayerCharacter Who, string Category)
        {
            Proficiency.ProficiencyRanks Best = Proficiency.ProficiencyRanks.None;
            foreach (KeyValuePair<string, ProficiencyLink> WeaponProficiencyEntry in Who.DicProficiencyLevelByName)
            {
                ProficiencyLink Link = WeaponProficiencyEntry.Value;
                bool NamesCategory = NamesMatch(WeaponProficiencyEntry.Key, Category) || (Link != null && Link.LinkedProficiency != null && NamesMatch(Link.LinkedProficiency.Name, Category));
                if (NamesCategory && Link != null && Link.ProficiencyRank > Best)
                {
                    Best = Link.ProficiencyRank;
                }
            }

            return Best;
        }

        static bool AppliesToWeapon(string Path, ProficiencyLink Link, Weapon Weapon)
        {
            string Group = GetGroupName(Weapon);
            string Category = Weapon.WeaponCategory.ToString();
            // A proficiency such as Martial Firearm covers the weapons of one category within one group.
            string CategoryGroup = Category + " " + Group;
            if (NamesMatch(Path, Weapon.Name) || NamesMatch(Path, Group) || NamesMatch(Path, Category) || NamesMatch(Path, CategoryGroup))
            {
                return true;
            }

            if (Link == null || Link.LinkedProficiency == null)
            {
                return false;
            }

            string ProficiencyName = Link.LinkedProficiency.Name;
            return NamesMatch(ProficiencyName, Weapon.Name) || NamesMatch(ProficiencyName, Group) || NamesMatch(ProficiencyName, Category) || NamesMatch(ProficiencyName, CategoryGroup);
        }

        private static string GetGroupName(Weapon Weapon)
        {
            if (!string.IsNullOrEmpty(Weapon.GroupName))
            {
                return Weapon.GroupName;
            }

            return Weapon.WeaponGroup.ToString();
        }

        static bool NamesMatch(string Have, string Want)
        {
            if (string.IsNullOrEmpty(Have) || string.IsNullOrEmpty(Want))
            {
                return false;
            }

            if (string.Equals(Have, Want, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string File = Have.Replace('\\', '/');
            int Slash = File.LastIndexOf('/');
            string Tail;
            if (Slash >= 0)
            {
                Tail = File.Substring(Slash + 1);
            }
            else
            {
                Tail = File;
            }
            return string.Equals(Tail, Want, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
