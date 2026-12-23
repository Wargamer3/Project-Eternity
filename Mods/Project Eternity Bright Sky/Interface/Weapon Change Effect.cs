using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The effect played over the weapon page when a weapon is upgraded, repaired, broken into a SynthSphere or built up (CWeaponLevelUp): a model
    /// of commenu/effect around the weapon, which the page keeps showing in its row. The last two have two motions and the weapon changes between
    /// them. The screen loads the model and draws it.
    /// </summary>
    public class WeaponChangeEffect
    {
        public enum EffectKinds { None, Upgrade, Repair, StatusBreak, BuildUp }

        private const string UpgradePack = "commenu/effect/wlevelup.pak";
        private const string UpgradeMember = "wlevelup.mds";
        private const string RepairPack = "commenu/effect/w_recover.chr";
        private const string RepairMember = "w_recover.mds";
        private const string StatusBreakPack = "commenu/effect/s_break.pak";
        private const string StatusBreakMember = "s_break.mds";
        private const string BuildUpPack = "commenu/effect/buildup.chr";
        private const string BuildUpMember = "buildup.mds";
        private const float StatusBreakScale = 1.38f;
        private const float BuildUpScale = 2f;

        /// <summary>
        /// WEP_EFFECT_STATE_LEVELUP_ORBIT: the attachments close in on the weapon in 140 ticks, while the ring turns by the gap between two of
        /// them. From tick 100 they lose 4 of their 128 of opacity a tick.
        /// </summary>
        private const int OrbitTicks = 140;
        private const int OrbitFadeTick = 100;
        private const int OrbitFadePerTick = 4;
        private const float OrbitRadius = 128f;

        /// <summary>
        /// BtlWeaponDraw: a broken weapon loses 4 of its 128 of opacity a tick.
        /// </summary>
        private const float WeaponFadePerTick = 4f / 128f;

        /// <summary>
        /// The sphere shows from the effect's frame 134: its second motion starts at 90 and moves 0.4 a tick.
        /// </summary>
        private const int SphereTick = 110;

        private int Motion;
        private int Ticks;

        public EffectKinds Kind;
        public CharacterModel Model;

        /// <summary>
        /// The effect's model still has to be loaded.
        /// </summary>
        public bool IsWaiting;

        /// <summary>
        /// The last motion ended: the effect holds its last pose until Stop.
        /// </summary>
        public bool IsFinished;

        public WeaponChangeEffect()
        {
            Kind = EffectKinds.None;
        }

        public bool IsShown
        {
            get
            {
                return Kind != EffectKinds.None;
            }
        }

        public bool IsSphereShown
        {
            get
            {
                return Kind == EffectKinds.StatusBreak && Motion > 0 && (IsFinished || Ticks >= SphereTick);
            }
        }

        public bool IsOrbitShown
        {
            get
            {
                return Kind == EffectKinds.Upgrade && !IsFinished && Ticks < OrbitTicks;
            }
        }

        public string ModelPath
        {
            get
            {
                switch (Kind)
                {
                    case EffectKinds.Upgrade:
                        return BrightSkyContent.GetPackedModelPath(UpgradePack, UpgradeMember);

                    case EffectKinds.Repair:
                        return BrightSkyContent.GetPackedModelPath(RepairPack, RepairMember);

                    case EffectKinds.StatusBreak:
                        return BrightSkyContent.GetPackedModelPath(StatusBreakPack, StatusBreakMember);

                    default:
                        return BrightSkyContent.GetPackedModelPath(BuildUpPack, BuildUpMember);
                }
            }
        }

        public void Start(EffectKinds NewKind)
        {
            Kind = NewKind;
            Motion = 0;
            Ticks = 0;
            IsFinished = false;
            IsWaiting = true;
        }

        public void SetModel(CharacterModel Model)
        {
            this.Model = Model;
            IsWaiting = false;
        }

        public void Stop()
        {
            Kind = EffectKinds.None;
            Model = null;
            IsWaiting = false;
            IsFinished = false;
        }

        /// <summary>
        /// One tick. True on the one that ends the first motion, when the weapon changes; an upgrade's and a repair's is also the last. Without
        /// its model the effect is over at once.
        /// </summary>
        public bool Step()
        {
            if (IsFinished)
            {
                return false;
            }

            ++Ticks;
            if (Model != null && Ticks / DungeonPlayer.TicksPerSecond < Model.GetMotionDuration(Motion))
            {
                return false;
            }

            if (Motion > 0)
            {
                IsFinished = true;
                return false;
            }

            if (Kind == EffectKinds.Upgrade || Kind == EffectKinds.Repair)
            {
                IsFinished = true;
                return true;
            }

            Motion = 1;
            Ticks = 0;
            return true;
        }

        public void PoseModel()
        {
            Model.Pose(Motion, Ticks / DungeonPlayer.TicksPerSecond, false);
        }

        public Matrix GetWorld()
        {
            float Scale = 1f;
            if (Kind == EffectKinds.StatusBreak)
            {
                Scale = StatusBreakScale;
            }
            else if (Kind == EffectKinds.BuildUp)
            {
                Scale = BuildUpScale;
            }

            return Matrix.CreateScale(Scale) * Matrix.CreateTranslation(0f, 0f, 1f);
        }

        /// <summary>
        /// Where one of the upgraded weapon's Count attachments stands, from the weapon's middle.
        /// </summary>
        public Vector2 GetOrbitOffset(int Index, int Count)
        {
            float Share = Ticks / (float)OrbitTicks;
            float Angle = MathHelper.TwoPi / Count * (Share + Index);
            float Radius = OrbitRadius * (1f - Share);
            return new Vector2(Radius * (float)Math.Cos(Angle), Radius * (float)Math.Sin(Angle));
        }

        public int GetOrbitAlpha()
        {
            if (Ticks < OrbitFadeTick)
            {
                return BrightSkyInterface.FullIntensity;
            }

            return Math.Max(0, BrightSkyInterface.FullIntensity - (Ticks - OrbitFadeTick) * OrbitFadePerTick);
        }

        /// <summary>
        /// A broken weapon fades away through the first motion. The character's first weapon, which it leaves as new, comes back through the second.
        /// </summary>
        public float GetWeaponOpacity()
        {
            if (Kind != EffectKinds.StatusBreak)
            {
                return 1f;
            }

            if (Motion > 0)
            {
                return Math.Min(1f, Ticks / (float)BrightSkyInterface.FullIntensity);
            }

            return Math.Max(0f, 1f - WeaponFadePerTick * Ticks);
        }
    }
}
