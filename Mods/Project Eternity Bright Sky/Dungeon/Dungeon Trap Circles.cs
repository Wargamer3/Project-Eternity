using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The trap circles of a random floor (CDungeonMap's trap_circle). buildEventData puts them after the boxes and before the Atla: three
    /// times, a draw under 21 of 100 picks a place where a box could stand, kept only when it is 20 from every box and circle, and the circle
    /// takes one of the ten kinds at random. Toan coming within 5 of a waiting circle sets it off (DistTrapCircle, Run_TrapCircle) and it
    /// swells then shrinks away over 46 ticks (StepTrapCircle: pi / 30 added up in single floats reaches three halves of pi on the 46th).
    /// DrawTrapCircle draws trap01.chr at each circle within 160 times the map's draw distance scale (4) of Toan, stretched by its timer; its
    /// motion steps every tick (motionDrive) and its texture animations once a frame while a circle is drawn (TextureAnime(71)).
    /// </summary>
    public class DungeonTrapCircles
    {
        public const string ModelName = "trap01";
        public const int MaximumCount = 3;
        public const int PlaceChance = 21;
        public const float Spacing = 20f;
        public const float TriggerDistance = 5f;

        /// <summary>
        /// The timer of a circle set off gains pi / 30 a tick until three halves of pi: the circle is 1 + sin tall and 1 + sin / 2 wide.
        /// </summary>
        public const float TimerStep = 0.10471976f;
        public const float TimerEnd = MathHelper.Pi * 1.5f;

        /// <summary>
        /// trap01's info.cfg: KEY 1, 20, 0.1, played over and over.
        /// </summary>
        public static readonly MonsterMotion CircleMotion = new MonsterMotion(1, 20, 0.1f);

        /// <summary>
        /// AllBin2 makes every monster angry for 300 ticks.
        /// </summary>
        public const int AngerTicks = 300;

        /// <summary>
        /// Run_TrapCircle's sounds: 0xE1 for the kinds that help, 0xE2 for those that harm.
        /// </summary>
        public const int BlessingSound = 0xE1;
        public const int CurseSound = 0xE2;

        /// <summary>
        /// SetSystemMes(kind + 0x12C, 0x96): the system message of the kind shows 150 ticks.
        /// </summary>
        public const int MessageTicks = 0x96;

        /// <summary>
        /// The wallet is a u16: money raised past it stops there.
        /// </summary>
        public const int MaximumMoney = 0xFFFF;

        /// <summary>
        /// TRAP_CIRCLE_MONEY_UP adds the money times 1.2 (cut to a whole number) plus 10; TRAP_CIRCLE_MONEY_DOWN takes a fifth away.
        /// </summary>
        public const float MoneyUpRate = 1.2f;
        public const int MoneyUpBonus = 10;
        public const float MoneyDownRate = 0.2f;

        private const int KindCount = 10;
        private const float DrawDistance = 640f;

        public readonly List<DungeonTrapCircle> ListCircle;

        private readonly List<MonsterTextureStroke> ListStroke;
        private CharacterModel Model;
        private DungeonMonsterTextures Textures;
        private MonsterTextureAnimator Animator;
        private float MotionFrame;

        public DungeonTrapCircles()
        {
            ListCircle = new List<DungeonTrapCircle>();
            ListStroke = new List<MonsterTextureStroke>();
            Model = null;
            Textures = null;
            Animator = new MonsterTextureAnimator(new List<MonsterTextureGroup>());
            MotionFrame = CircleMotion.Start;
        }

        /// <summary>
        /// The pack the circle's model and pictures come from, the effect pack of the dungeon (dun/pack/maindat.pac).
        /// </summary>
        public static string PicturePackPath
        {
            get
            {
                return DungeonBoxScene.EffectPackPath + "__" + ModelName;
            }
        }

        /// <summary>
        /// The model the circles draw with, the textures its animations paint (or null) and the dungeon's TEX_ANIME groups of the circle.
        /// </summary>
        public void SetModel(CharacterModel Model, DungeonMonsterTextures Textures, List<MonsterTextureGroup> ListTextureGroup)
        {
            if (this.Textures != null && this.Textures != Textures)
            {
                this.Textures.Dispose();
            }

            this.Model = Model;
            this.Textures = Textures;
            Animator = new MonsterTextureAnimator(ListTextureGroup);
        }

        public void Clear()
        {
            ListCircle.Clear();
        }

        /// <summary>
        /// The circles of the floor the tram arrives at, in place of these.
        /// </summary>
        public void SetCircles(List<DungeonTrapCircle> ListNewCircle)
        {
            ListCircle.Clear();
            ListCircle.AddRange(ListNewCircle);
        }

        /// <summary>
        /// buildEventData's circles: three draws, each kept under 21 of 100 when its place is 20 from every box and every circle.
        /// </summary>
        public void Place(DungeonFloor Floor, List<Vector3> ListBoxPosition, Random PlacementRandom)
        {
            if (Floor.ListPutRect.Count == 0)
            {
                return;
            }

            for (int C = 0; C < MaximumCount; ++C)
            {
                if ((int)(100f * (float)PlacementRandom.NextDouble()) >= PlaceChance)
                {
                    continue;
                }

                Vector3 CirclePosition = Floor.GetPutPosition(PlacementRandom);
                if (!DungeonFloor.IsNearBox(ListBoxPosition, CirclePosition) && !IsNearCircle(CirclePosition))
                {
                    Add(CirclePosition, DrawKind(PlacementRandom));
                }
            }
        }

        /// <summary>
        /// SetupTrapCircle: a circle of that kind in the first free slot; false when all three are taken.
        /// </summary>
        public bool Add(Vector3 Position, DungeonTrapCircle.TrapCircleKinds Kind)
        {
            if (ListCircle.Count >= MaximumCount)
            {
                return false;
            }

            ListCircle.Add(new DungeonTrapCircle(Position, Kind));
            return true;
        }

        /// <summary>
        /// SetupTrapCircle's kind: (int) (10 x rand), the last kind when it comes out at 10.
        /// </summary>
        public static DungeonTrapCircle.TrapCircleKinds DrawKind(Random KindRandom)
        {
            int Kind = (int)(KindCount * (float)KindRandom.NextDouble());
            if (Kind >= KindCount)
            {
                Kind = KindCount - 1;
            }

            return (DungeonTrapCircle.TrapCircleKinds)Kind;
        }

        /// <summary>
        /// CheckTrapCircle: whether a place is nearer than 20 to a circle not yet gone.
        /// </summary>
        public bool IsNearCircle(Vector3 Position)
        {
            foreach (DungeonTrapCircle ActiveCircle in ListCircle)
            {
                if (ActiveCircle.State != DungeonTrapCircle.CircleStates.Gone && Vector3.Distance(ActiveCircle.Position, Position) < Spacing)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The places of the circles not yet gone, for what is put after them (the Atla, the monsters).
        /// </summary>
        public void AddPositions(List<Vector3> ListPosition)
        {
            foreach (DungeonTrapCircle ActiveCircle in ListCircle)
            {
                if (ActiveCircle.State != DungeonTrapCircle.CircleStates.Gone)
                {
                    ListPosition.Add(ActiveCircle.Position);
                }
            }
        }

        /// <summary>
        /// DistTrapCircle: the first waiting circle within 5 of Toan, set off, or null.
        /// </summary>
        public DungeonTrapCircle Trigger(Vector3 PlayerPosition)
        {
            foreach (DungeonTrapCircle ActiveCircle in ListCircle)
            {
                if (ActiveCircle.State == DungeonTrapCircle.CircleStates.Waiting && Vector3.Distance(ActiveCircle.Position, PlayerPosition) <= TriggerDistance)
                {
                    ActiveCircle.State = DungeonTrapCircle.CircleStates.Fading;
                    return ActiveCircle;
                }
            }

            return null;
        }

        /// <summary>
        /// StepTrapCircle and Trap_Circle.Step: the circles set off grow their timer until they go, and the circle's motion moves on.
        /// </summary>
        public void Step()
        {
            foreach (DungeonTrapCircle ActiveCircle in ListCircle)
            {
                if (ActiveCircle.State == DungeonTrapCircle.CircleStates.Fading)
                {
                    ActiveCircle.Timer += TimerStep;
                    if (ActiveCircle.Timer >= TimerEnd)
                    {
                        ActiveCircle.State = DungeonTrapCircle.CircleStates.Gone;
                    }
                }
            }

            MotionFrame += CircleMotion.Speed;
            if (MotionFrame >= CircleMotion.End)
            {
                MotionFrame -= CircleMotion.End - CircleMotion.Start;
            }
        }

        /// <summary>
        /// DrawTrapCircle's TextureAnime(71): the circle's texture animations step once while any circle near Toan is drawn.
        /// </summary>
        public void StepTextures(Vector3 PlayerPosition)
        {
            if (!IsAnyDrawn(PlayerPosition))
            {
                return;
            }

            Animator.Step(ListStroke);
            if (Textures != null)
            {
                Textures.Paint(ListStroke);
            }
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 PlayerPosition)
        {
            if (Model == null || !IsAnyDrawn(PlayerPosition))
            {
                return;
            }

            Model.Pose(0, CircleMotion.GetSeconds(MotionFrame), true);
            if (Textures != null && Textures.DicTexture.Count > 0)
            {
                Model.SetMaterialTextures(Textures.DicTexture);
            }

            foreach (DungeonTrapCircle ActiveCircle in ListCircle)
            {
                if (IsDrawn(ActiveCircle, PlayerPosition))
                {
                    Model.Draw(g, gameTime, ModelEffect, View, Projection, GetWorld(ActiveCircle), 1f);
                }
            }

            Model.SetMaterialTextures(null);
        }

        /// <summary>
        /// The circle stretched by its timer: 1 + sin tall and 1 + sin / 2 wide, at its place.
        /// </summary>
        public static Matrix GetWorld(DungeonTrapCircle ActiveCircle)
        {
            float Sine = (float)Math.Sin(ActiveCircle.Timer);
            float Tall = 1f + Sine;
            float Wide = 1f + Sine / 2f;
            return Matrix.CreateScale(Wide, Tall, Wide) * Matrix.CreateTranslation(ActiveCircle.Position);
        }

        /// <summary>
        /// Run_TrapCircle: what the circle does to the party, its money, the weapon in hand or the monsters, and the kind its message tells.
        /// A character holding their default weapon (broken or not) is always given stamina. The weapon kinds leave a default weapon as it is
        /// (WeaponDataChangeByRGate), which only the stamina rule above lets through.
        /// </summary>
        public static DungeonTrapCircle.TrapCircleKinds Run(DungeonTrapCircle Circle, DungeonPlayer Player, bool IsHoldingDefaultWeapon,
            List<DungeonMonster> ListMonster, Random EffectRandom)
        {
            DungeonTrapCircle.TrapCircleKinds Kind = Circle.Kind;
            if (IsHoldingDefaultWeapon)
            {
                Kind = DungeonTrapCircle.TrapCircleKinds.Stamina;
            }

            OwnedWeapon Weapon = Player.Weapon;
            int Sound = BlessingSound;
            switch (Kind)
            {
                case DungeonTrapCircle.TrapCircleKinds.Stamina:
                    Player.SetAilment(DungeonPlayer.Ailments.Stamina);
                    break;

                case DungeonTrapCircle.TrapCircleKinds.MoneyUp:
                    Player.Money = GetRaisedMoney(Player.Money);
                    break;

                case DungeonTrapCircle.TrapCircleKinds.AbsFull:
                    Weapon.FillAbs();
                    break;

                case DungeonTrapCircle.TrapCircleKinds.WhpUp:
                    Weapon.RaiseMaximumWHP(EffectRandom);
                    break;

                case DungeonTrapCircle.TrapCircleKinds.WhpCure:
                    Weapon.RestoreWHP();
                    break;

                case DungeonTrapCircle.TrapCircleKinds.AllMonsterStamina:
                    foreach (DungeonMonster ActiveMonster in ListMonster)
                    {
                        ActiveMonster.MakeAngry(AngerTicks);
                    }

                    Sound = CurseSound;
                    break;

                case DungeonTrapCircle.TrapCircleKinds.MoneyDown:
                    Player.Money = GetLoweredMoney(Player.Money);
                    Sound = CurseSound;
                    break;

                case DungeonTrapCircle.TrapCircleKinds.StatDown:
                    Weapon.LowerStats(EffectRandom);
                    Sound = CurseSound;
                    break;

                case DungeonTrapCircle.TrapCircleKinds.WhpDown:
                    Weapon.LowerMaximumWHP(EffectRandom);
                    Sound = CurseSound;
                    break;

                default:
                    Weapon.QuarterWHP();
                    Sound = CurseSound;
                    break;
            }

            Player.Sounds.Play(Sound);
            return Kind;
        }

        /// <summary>
        /// TRAP_CIRCLE_MONEY_UP: the money plus (int) (money x 1.2) + 10, 0xFFFF at most.
        /// </summary>
        public static int GetRaisedMoney(int Money)
        {
            int Added = (int)(Money * MoneyUpRate) + MoneyUpBonus;
            if (Money + Added >= MaximumMoney)
            {
                return MaximumMoney;
            }

            return Money + Added;
        }

        /// <summary>
        /// TRAP_CIRCLE_MONEY_DOWN: (int) (money - 0.2 x money), 0 at least.
        /// </summary>
        public static int GetLoweredMoney(int Money)
        {
            return Math.Max((int)(Money - MoneyDownRate * Money), 0);
        }

        /// <summary>
        /// System messages 300 to 309 of system_a, one per kind.
        /// </summary>
        public static string GetMessage(DungeonTrapCircle.TrapCircleKinds Kind)
        {
            switch (Kind)
            {
                case DungeonTrapCircle.TrapCircleKinds.Stamina:
                    return "Pumped with energy.";

                case DungeonTrapCircle.TrapCircleKinds.MoneyUp:
                    return "Funds increased a little.";

                case DungeonTrapCircle.TrapCircleKinds.AbsFull:
                    return "Abs of the equipped\nweapon became full.";

                case DungeonTrapCircle.TrapCircleKinds.WhpUp:
                    return "Max WHp of the equipped\nweapon increased.";

                case DungeonTrapCircle.TrapCircleKinds.WhpCure:
                    return "WHp of the equipped\nweapon recovered.";

                case DungeonTrapCircle.TrapCircleKinds.AllMonsterStamina:
                    return "Monster is pumped with energy.";

                case DungeonTrapCircle.TrapCircleKinds.MoneyDown:
                    return "Funds decreased a little.";

                case DungeonTrapCircle.TrapCircleKinds.StatDown:
                    return "Status of the equipped\nweapon changed.";

                case DungeonTrapCircle.TrapCircleKinds.WhpDown:
                    return "Max WHp of the equipped\nweapon decreased.";

                default:
                    return "WHp of the equipped\nweapon decreased.";
            }
        }

        private bool IsAnyDrawn(Vector3 PlayerPosition)
        {
            foreach (DungeonTrapCircle ActiveCircle in ListCircle)
            {
                if (IsDrawn(ActiveCircle, PlayerPosition))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsDrawn(DungeonTrapCircle ActiveCircle, Vector3 PlayerPosition)
        {
            return ActiveCircle.State != DungeonTrapCircle.CircleStates.Gone && Vector3.Distance(ActiveCircle.Position, PlayerPosition) <= DrawDistance;
        }
    }
}
