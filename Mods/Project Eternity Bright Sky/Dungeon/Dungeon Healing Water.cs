using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Healing water and healing zones (HealingWater, CheckHealZone and CheckHealingWater in shot_freefuncs.cpp). While the controlled character
    /// stands in a part's healing zone, or below the surface of the nearest water within 160 of its cell (PT_WATER), every 10 ticks its HP and
    /// water fill up (AddNowLife and AddDrink of 255), and short of full HP the sparkles rise with sound 440, then a blue flash the next tick.
    /// Meeting the water from more than 0.5 above its surface splashes (water_sp.chr, sound 547); while in it, a ring spreads every 20 ticks
    /// (StepWaterLing). Being in the water (BtActStatus.in_water) keeps the character from attacking and guarding: OK only says it heals.
    /// </summary>
    public class DungeonHealingWater
    {
        public const int HealTicks = 10;
        public const int HealAmount = 255;
        public const float HealFlashTicks = 60f;
        public const int RippleCount = 6;
        public const int RippleWaitTicks = 20;
        public const float RippleStartRadius = 2f;
        public const float RippleGrowth = 0.2f;
        public const int RippleLife = 45;
        private const float WaterSearchDistance = 160f;
        private const float SplashRise = 0.5f;
        private const float CellHalf = 80f;

        /// <summary>
        /// System message 0x47, shown 90 ticks when OK is pressed in the water.
        /// </summary>
        public const string WaterMessage = "Recover health and\nthirst here.";
        public const int WaterMessageTicks = 90;

        /// <summary>
        /// water_sp.chr's motion: KEY 1, 15 at 0.3 a tick; the splash ends half a key before the end.
        /// </summary>
        public static readonly MonsterMotion SplashMotion = new MonsterMotion(1, 15, 0.3f);
        private const float SplashEndMargin = 0.5f;

        /// <summary>
        /// BtActStatus.in_water: the character stands in a healing zone or in water.
        /// </summary>
        public bool IsInWater;

        /// <summary>
        /// CheckWaterInfo.in_water: the character was in water (not a zone) when last checked.
        /// </summary>
        private bool IsTouchingWater;

        /// <summary>
        /// Where the character meets the water's surface, and where it last stood out of the water.
        /// </summary>
        public Vector3 SurfacePosition;
        private Vector3 DryPosition;

        /// <summary>
        /// healingSpeed: ticks before the next fill; it is only counted down in the water and stays between floors.
        /// </summary>
        public int HealTicksLeft;
        private bool IsFlashPending;
        public bool IsSplashing;
        public float SplashFrame;
        public Vector3 SplashPosition;
        private int RippleWait;
        public readonly DungeonWaterRipple[] ArrayRipple;
        public readonly DungeonHealEffect HealEffect;

        public DungeonHealingWater()
        {
            ArrayRipple = new DungeonWaterRipple[RippleCount];
            for (int R = 0; R < RippleCount; ++R)
            {
                ArrayRipple[R] = new DungeonWaterRipple();
            }

            HealEffect = new DungeonHealEffect();
            HealTicksLeft = 0;
            Reset();
        }

        /// <summary>
        /// As a floor starts: out of the water, with no splash, ring or sparkle left.
        /// </summary>
        public void Reset()
        {
            IsInWater = false;
            IsTouchingWater = false;
            IsFlashPending = false;
            IsSplashing = false;
            SplashFrame = SplashMotion.Start;
            SurfacePosition = Vector3.Zero;
            DryPosition = Vector3.Zero;
            SplashPosition = Vector3.Zero;
            RippleWait = 0;
            HealEffect.IsActive = false;
            foreach (DungeonWaterRipple ActiveRipple in ArrayRipple)
            {
                ActiveRipple.Life = 0;
            }
        }

        /// <summary>
        /// HealingWater, once a tick after the character moved.
        /// </summary>
        public void UpdateHealing(DungeonPlayer Player, DungeonFloor Floor)
        {
            UpdateHealing(Player, Floor.GetHealZone(GetZoneColumn(Player.Position), GetZoneRow(Player.Position)), Floor.ListWaterPosition, Floor.ListWaterArea);
        }

        /// <summary>
        /// HealingWater with the healing zone of the cell under the character (null for none) and the floor's water.
        /// </summary>
        public void UpdateHealing(DungeonPlayer Player, DungeonHealZone Zone, List<Vector3> ListWaterPosition, List<DungeonWaterArea> ListWaterArea)
        {
            if (!IsInHealZone(Player.Position, Zone) && !IsInHealingWater(Player, ListWaterPosition, ListWaterArea))
            {
                return;
            }

            // AddNowLife and AddDrink only set where HP and water go: CUserStatus::Step brings them there after this tick's check.
            int HPBeforeFill = Player.HP;
            if (HealTicksLeft <= 0)
            {
                Player.Water = Math.Min(Player.MaximumWater, Player.Water + HealAmount);
                Player.Heal(HealAmount);
                HealTicksLeft = HealTicks;
            }
            else
            {
                --HealTicksLeft;
            }

            if (!HealEffect.IsActive)
            {
                if (HPBeforeFill != Player.MaximumHP)
                {
                    HealEffect.Start();
                    Player.Sounds.Play(DungeonSoundNumbers.CharacterRecover);
                    IsFlashPending = true;
                }
            }
            else if (IsFlashPending)
            {
                Player.StartFlash(HealFlashTicks, DungeonPlayer.RecoveryFlashColor);
                IsFlashPending = false;
            }
        }

        /// <summary>
        /// The splash's motion, the rings (StepWaterLing) and the sparkles (CHealEffect::Step), once a tick.
        /// </summary>
        public void Update()
        {
            if (IsSplashing)
            {
                SplashFrame += SplashMotion.Speed;
                if (SplashFrame >= SplashMotion.End - SplashEndMargin)
                {
                    IsSplashing = false;
                }
            }

            if (IsTouchingWater)
            {
                ++RippleWait;
                if (RippleWait >= RippleWaitTicks)
                {
                    RippleWait = 0;
                    foreach (DungeonWaterRipple ActiveRipple in ArrayRipple)
                    {
                        if (ActiveRipple.Life == 0)
                        {
                            ActiveRipple.Center = SurfacePosition;
                            ActiveRipple.Radius = RippleStartRadius;
                            ActiveRipple.Life = RippleLife;
                            break;
                        }
                    }
                }
            }

            foreach (DungeonWaterRipple ActiveRipple in ArrayRipple)
            {
                if (ActiveRipple.Life > 0)
                {
                    ActiveRipple.Radius += RippleGrowth;
                    --ActiveRipple.Life;
                }
            }

            HealEffect.Update();
        }

        /// <summary>
        /// CheckHealZone: the zone of the part under the character, by the cell it stands in, holds it if it is inside the box and below its
        /// height. It clears in_water first.
        /// </summary>
        private bool IsInHealZone(Vector3 Position, DungeonHealZone Zone)
        {
            IsInWater = false;
            if (Zone == null)
            {
                return false;
            }

            Vector3 Center = Zone.Position + DungeonFloorLayout.GetCellCenter(GetZoneColumn(Position), GetZoneRow(Position));
            if (Position.X >= Center.X - Zone.Width / 2f && Position.X <= Center.X + Zone.Width / 2f && Position.Z >= Center.Z - Zone.Depth / 2f
                && Position.Z < Center.Z + Zone.Depth / 2f && Position.Y < Center.Y)
            {
                IsInWater = true;
                return true;
            }

            return false;
        }

        /// <summary>
        /// CheckHealingWater: the nearest water whose cell centre at the water's height lies within 160 holds the character when it stands inside
        /// the rectangle and below the surface. Meeting it from more than 0.5 above splashes, unless a splash still plays.
        /// </summary>
        private bool IsInHealingWater(DungeonPlayer Player, List<Vector3> ListWaterPosition, List<DungeonWaterArea> ListWaterArea)
        {
            Vector3 Position = Player.Position;
            float NearestDistance = WaterSearchDistance;
            int Nearest = -1;
            for (int W = 0; W < ListWaterPosition.Count; ++W)
            {
                float Distance = Vector3.Distance(Position, ListWaterPosition[W]);
                if (Distance < NearestDistance)
                {
                    Nearest = W;
                    NearestDistance = Distance;
                }
            }

            if (Nearest >= 0)
            {
                Vector3 WaterPosition = ListWaterPosition[Nearest];
                DungeonWaterArea Area = ListWaterArea[Nearest];
                if (Position.X >= WaterPosition.X + Area.MinimumX && Position.X < WaterPosition.X + Area.MaximumX && Position.Z >= WaterPosition.Z + Area.MinimumZ
                    && Position.Z < WaterPosition.Z + Area.MaximumZ && Position.Y < WaterPosition.Y)
                {
                    SurfacePosition = new Vector3(Position.X, WaterPosition.Y, Position.Z);
                    IsInWater = true;
                    if (!IsSplashing && !IsTouchingWater && DryPosition.Y - SurfacePosition.Y > SplashRise)
                    {
                        IsSplashing = true;
                        SplashFrame = SplashMotion.Start;
                        SplashPosition = SurfacePosition;
                        Player.Sounds.Play(DungeonSoundNumbers.WaterSplash);
                    }

                    IsTouchingWater = true;
                    return true;
                }
            }

            DryPosition = Position;
            IsTouchingWater = false;
            return false;
        }

        /// <summary>
        /// CheckHealZone's cell: the one whose centre is nearest on each axis, (80 + x) / 160 and (80 + z) / 160 cut to whole numbers.
        /// </summary>
        public static int GetZoneColumn(Vector3 Position)
        {
            return (int)((CellHalf + Position.X) / DungeonFloorLayout.CellSize);
        }

        public static int GetZoneRow(Vector3 Position)
        {
            return (int)((CellHalf + Position.Z) / DungeonFloorLayout.CellSize);
        }

        /// <summary>
        /// The ripple's brightness: 2.84 x its life over 128, full when it starts.
        /// </summary>
        public static float GetRippleBrightness(DungeonWaterRipple Ripple)
        {
            return Ripple.Life / (float)RippleLife;
        }

        public List<DungeonWaterRipple> GetLiveRipples()
        {
            List<DungeonWaterRipple> ListLiveRipple = new List<DungeonWaterRipple>();
            foreach (DungeonWaterRipple ActiveRipple in ArrayRipple)
            {
                if (ActiveRipple.Life > 0)
                {
                    ListLiveRipple.Add(ActiveRipple);
                }
            }

            return ListLiveRipple;
        }
    }
}
