using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Plays the one-shot effects the game starts, each once from its start, then lets it go. One loaded animation serves every
    // burst of its name: the bursts are drawn youngest first so the animation only moves forward within a frame.
    public static class WorldBursts
    {
        public const string StrikeSparks = "Strike Sparks";
        public const string FootstepDust = "Footstep Dust";
        public const string WaterSplash = "Water Splash";
        // Its +Y is along the barrel.
        public const string GunFlash = "Gun Flash";
        public const string GunSmoke = "Gun Smoke";

        // Bursts past the oldest leave when the list is full.
        const int MaximumBursts = 256;
        // Bursts farther than this from the eye are not drawn.
        const float DrawReach = 120f * PracticeMath.UnitsPerMeter;
        // The widest one, a cloud of gun smoke, stays within this of its center.
        const float LargestRadius = 1.5f * PracticeMath.UnitsPerMeter;

        static readonly List<WorldBurst> ListBursts = new List<WorldBurst>();
        static readonly List<WorldBurst> ListVisible = new List<WorldBurst>();
        static readonly Dictionary<string, WorldAnimation> DicAnimationByName = new Dictionary<string, WorldAnimation>(StringComparer.OrdinalIgnoreCase);
        // Names whose file is missing or has no length, so the game does not read them again each burst.
        static readonly HashSet<string> SetMissingAnimation = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static int Count
        {
            get
            {
                return ListBursts.Count;
            }
        }

        public static void Add(string AnimationName, Vector3 WorldPosition)
        {
            Add(AnimationName, WorldPosition, Matrix.Identity);
        }

        // Turn: how the effect is turned and how big it is, 1 for its own size.
        public static void Add(string AnimationName, Vector3 WorldPosition, Matrix Turn)
        {
            if (SetMissingAnimation.Contains(AnimationName))
            {
                return;
            }

            if (ListBursts.Count == MaximumBursts)
            {
                ListBursts.RemoveAt(0);
            }

            WorldBurst NewBurst = new WorldBurst(AnimationName, WorldPosition, Turn);
            NewBurst.Born = SkyDraw.CloudClock;
            ListBursts.Add(NewBurst);
        }

        public static void Clear()
        {
            ListBursts.Clear();
        }

        public static void Draw(GraphicsDevice Device, ContentManager Content, Matrix View, Matrix Projection)
        {
            float Now = SkyDraw.CloudClock;
            Vector3 Eye = Matrix.Invert(View).Translation;
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            ListVisible.Clear();
            for (int B = ListBursts.Count - 1; B >= 0; B--)
            {
                WorldBurst ActiveBurst = ListBursts[B];
                WorldAnimation Animation = GetAnimation(Content, ActiveBurst.AnimationName);
                if (Animation == null || Now - ActiveBurst.Born >= Animation.Duration)
                {
                    ListBursts.RemoveAt(B);
                    continue;
                }

                Vector3 Center = RenderCenter(ActiveBurst);
                if (Vector3.Distance(Center, Eye) > DrawReach || Sight.Contains(new BoundingSphere(Center, LargestRadius)) == ContainmentType.Disjoint)
                {
                    continue;
                }

                ListVisible.Add(ActiveBurst);
            }

            ListVisible.Sort(CompareBirth);
            // One animation unit is one world unit, 1/32 m.
            foreach (WorldBurst VisibleBurst in ListVisible)
            {
                WorldAnimation Animation = DicAnimationByName[VisibleBurst.AnimationName];
                Animation.AdvanceLoopTo(Math.Max(0f, Now - VisibleBurst.Born));
                Animation.Draw(Device, VisibleBurst.Turn * Matrix.CreateTranslation(RenderCenter(VisibleBurst)), View, Projection);
            }
        }

        // The youngest first: its animation time is the earliest.
        static int CompareBirth(WorldBurst First, WorldBurst Second)
        {
            return Second.Born.CompareTo(First.Born);
        }

        static WorldAnimation GetAnimation(ContentManager Content, string AnimationName)
        {
            WorldAnimation Animation;
            if (DicAnimationByName.TryGetValue(AnimationName, out Animation))
            {
                return Animation;
            }

            string FilePath = TavernEffects.GetAnimationFile(AnimationName);
            if (File.Exists(FilePath))
            {
                Animation = new WorldAnimation(FilePath, Content);
                if (Animation.Duration > 0d)
                {
                    DicAnimationByName.Add(AnimationName, Animation);
                    return Animation;
                }

                Animation.Unload();
            }

            SetMissingAnimation.Add(AnimationName);
            return null;
        }

        static Vector3 RenderCenter(WorldBurst Burst)
        {
            return ChunkOrigin.Near(Burst.WorldX, Burst.WorldZ) + new Vector3(0f, Burst.Height, 0f);
        }
    }
}
