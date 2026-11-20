using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SalamanderField
    {
        public const int Count = 3;
        public const int Level = 7;
        public const int HitPoints = 125;
        public const int ArmorClass = 26;
        public const int FireImmunity = 1000;

        // The glb stands about 0.68 units tall. Neighbours on this map are about 35 units tall.
        public const float BodyScale = 60f;
        public const string ModelFile = "Salamander.glb";

        // The old cluster started 52 units out. Sight is 64, so the encounter opened on the frame they appeared.
        static readonly float[] OffsetX;
        static readonly float[] OffsetY;

        static SalamanderField()
        {
            OffsetX = new float[]
            {
                150f,
                180f,
                136f
            };
            OffsetY = new float[]
            {
                64f,
                100f,
                114f
            };
        }


        public static void Place(NavMapGameManager Manager)
        {
            if (Manager == null || Manager.RootMapContainer == null || Already(Manager))
            {
                return;
            }

            float OriginX;
            float OriginY;
            MapInfo Home;
            Start(Manager, out OriginX, out OriginY, out Home);
            if (Home == null)
            {
                return;
            }

            for (int O = 0; O < Count; O++)
            {
                LifeSimLoadScreen.Report("Placing the field", O + 1, Count);
                Drop(Manager, Home, O + 1, OriginX + OffsetX[O], OriginY + OffsetY[O], OriginX, OriginY);
            }
        }

        public static PlayerCharacter Make(int Index)
        {
            PlayerCharacter Who = new PlayerCharacter(null, null, Vector3.Zero);
            if (Index <= 1)
            {
                Who.Name = "Salamander";
            }
            else
            {
                Who.Name = "Salamander " + Index;
            }
            Who.Level = Level;
            Who.Ancestry = Ancestry();
            Who.Class = Class();
            Weapon Ranseur = Strike("+1 Ranseur", "2d10+3", "Piercing", "Ranseur", Weapon.HandTypes.TwoHands);
            Weapon Tail = Strike("Tail", "1d8+3", "Bludgeoning", "Tail", Weapon.HandTypes.OneHand);
            Who.Combat.Equip(Ranseur);
            Who.Combat.Hold(Tail);
            Finish(Who);
            return Who;
        }

        public static void Finish(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return;
            }

            Who.Level = Level;
            Who.STR = 4;
            Who.DEX = 3;
            Who.CON = 4;
            Who.INT = 2;
            Who.WIS = 2;
            Who.CHA = 1;
            Who.Combat.PrepareForFight();
            Who.Combat.PrintedArmor = true;
            Who.Combat.AC = ArmorClass;
            Who.Combat.ResistanceFire = FireImmunity;
            Who.Combat.Side = SkirmishSide.Monster;
            Who.Combat.CreatureTrait = "Fire";
            Who.AI.AIControlled = false;
            if (Who.Orders.ListAIObjective != null)
            {
                Who.Orders.ReleaseFurnitureReservations();
                Who.Orders.ListAIObjective.Clear();
            }

            if (Who.Orders.ListCurrentAIObjectiveStep != null)
            {
                Who.Orders.ListCurrentAIObjectiveStep.Clear();
            }
        }

        static void Drop(NavMapGameManager Manager, MapInfo Home, int Index, float X, float Y, float FaceX, float FaceY)
        {
            LifeSimLoadScreen.Report("Building salamander " + Index);
            PlayerCharacter Who = Make(Index);
            if (Who.SharedMapContex != null)
            {
                Who.SharedMapContex.RootMapContainer = Manager;
                Who.SharedMapContex.CurrentMapInfo = Home;
            }

            LifeSimLoadScreen.Report("Standing salamander " + Index);
            float Feet;
            if (Home.Heights != null)
            {
                Feet = HeightField.Stand(Home, X, Y);
            }
            else
            {
                Feet = 8f;
            }
            Vector3 At = new Vector3(X, Y, Feet);
            LifeSimMap Map;
            if (Home.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Home.MapMapContainer.ActiveMap as LifeSimMap;
            }
            if (Map != null)
            {
                Map.SpawnCharacter(Who, 0, At);
            }
            else
            {
                Who.Movement.SetPosition(At);
                Who.Movement.Body.CanJump = true;
                Who.AI.SeedBelief();
                Who.Init();
                Home.Adopt(Who);
            }

            // Init rebuilds ability scores from empty boosts, so the printed block is applied after that.
            Finish(Who);
            LifeSimLoadScreen.Report("Dressing salamander " + Index);
            Wear(Who);
            Who.RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, (float)Math.Atan2(FaceX - X, FaceY - Y));
        }

        static void Start(NavMapGameManager Manager, out float X, out float Y, out MapInfo Home)
        {
            X = 0f;
            Y = 0f;
            Home = Manager.RootMapContainer;
            if (Manager.ListLocalPlayer == null)
            {
                return;
            }

            for (int L = 0; L < Manager.ListLocalPlayer.Count; L++)
            {
                PlayerOverseer Player = Manager.ListLocalPlayer[L];
                WorldCursor Cursor;
                if (Player == null)
                {
                    Cursor = null;
                }
                else
                {
                    Cursor = Player.Cursor;
                }
                if (Cursor == null)
                {
                    continue;
                }

                X = Cursor.LocalPosition.X;
                Y = Cursor.LocalPosition.Z;
                if (Cursor.CurrentMapInfo != null)
                {
                    Home = Cursor.CurrentMapInfo;
                }

                return;
            }
        }

        static bool Already(NavMapGameManager Manager)
        {
            if (Manager.RootMapContainer.People == null)
            {
                return false;
            }

            for (int P = 0; P < Manager.RootMapContainer.People.Count; P++)
            {
                PlayerCharacter Who = Manager.RootMapContainer.People[P];
                if (Who != null && Who.Name != null && Who.Name.StartsWith("Salamander", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        static CharacterAncestry Ancestry()
        {
            CharacterAncestry Body = new CharacterAncestry();
            Body.Name = "Salamander";
            Body.BaseHP = 41;
            Body.Speed = 20;
            Body.Size = CharacterAncestry.CharacterSizes.Medium;
            Trait Fire = new Trait();
            Fire.Name = "Fire";
            Body.ListTraits.Add(Fire);
            return Body;
        }

        static CharacterClass Class()
        {
            CharacterClass Body = new CharacterClass();
            Body.Name = "Salamander";
            Body.BaseHP = 8;
            Body.DicProficiencyLevelByName.Add("Ranseur", Rank("Ranseur", Proficiency.ProficiencyRanks.Master));
            Body.DicProficiencyLevelByName.Add("Tail", Rank("Tail", Proficiency.ProficiencyRanks.Master));
            Body.DicProficiencyLevelByName.Add("Perception", Rank("Perception", Proficiency.ProficiencyRanks.Master));
            Body.DicProficiencyLevelByName.Add("Fortitude", Rank("Fortitude", Proficiency.ProficiencyRanks.Expert));
            Body.DicProficiencyLevelByName.Add("Reflex", Rank("Reflex", Proficiency.ProficiencyRanks.Master));
            Body.DicProficiencyLevelByName.Add("Will", Rank("Will", Proficiency.ProficiencyRanks.Expert));
            Body.DicProficiencyLevelByName.Add("Athletics", Rank("Athletics", Proficiency.ProficiencyRanks.Master));
            return Body;
        }

        static ProficiencyLink Rank(string Name, Proficiency.ProficiencyRanks Level)
        {
            Proficiency Body = new Proficiency();
            Body.Name = Name;
            ProficiencyLink Link = new ProficiencyLink(Name);
            Link.LinkedProficiency = Body;
            Link.ProficiencyRank = Level;
            return Link;
        }

        static Weapon Strike(string Name, string Damage, string Type, string Group, Weapon.HandTypes Hands)
        {
            Weapon Body = new Weapon();
            Body.Name = Name;
            Body.Damage = Damage;
            Body.DamageType = Type;
            Body.WeaponType = Weapon.WeaponTypes.Melee;
            Body.HandType = Hands;
            Body.GroupName = Group;
            Body.FarRange = 10f * PracticeMath.FeetToMeters;
            Body.NearRange = Body.FarRange;
            Body.ListTraits = new List<Trait>();
            return Body;
        }

        static void Wear(PlayerCharacter Who)
        {
            if (Who == null || Who.Animation.BodyModel != null || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            string Glb = Path.Combine("Content", "Life Sim", "Characters", "Models", "Monsters", ModelFile);
            if (!File.Exists(Glb))
            {
                return;
            }

            try
            {
                Who.Animation.WearBody(GameScreen.GraphicsDevice, Glb);
                Who.Animation.BodyScale = BodyScale;
                Who.Model3DPath = Glb;
            }
            catch (Exception)
            {
            }
        }
    }
}
