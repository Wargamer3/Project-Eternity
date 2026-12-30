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

        // The widest ones, as a spell that bursts, stay within this of their center.
        public const float LargestRadius = 2.5f * PracticeMath.UnitsPerMeter;

        // Bursts past the oldest leave when the list is full.
        const int MaximumBursts = 700;
        // Bursts farther than this from the eye are not drawn.
        const float DrawReach = 120f * PracticeMath.UnitsPerMeter;

        static readonly List<WorldBurst> ListBursts = new List<WorldBurst>();
        static readonly List<WorldBurst> ListVisible = new List<WorldBurst>();
        static readonly List<float> ListLightWorth = new List<float>();
        static readonly Dictionary<string, WorldAnimation> DicAnimationByName = new Dictionary<string, WorldAnimation>(StringComparer.OrdinalIgnoreCase);
        // What each animation of the dictionary above sounds like.
        static readonly Dictionary<string, List<SoundCue>> DicSoundCueByName = new Dictionary<string, List<SoundCue>>(StringComparer.OrdinalIgnoreCase);
        // How many files an effect with variants has: "Fist Swing", "Fist Swing 2", "Fist Swing 3".
        static readonly Dictionary<string, int> DicVariantCountByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // Not the dice of the rules.
        static readonly Random VariantDice = new Random();
        // Names whose file is missing or has no length, so the game does not read them again each burst.
        static readonly HashSet<string> SetMissingAnimation = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static int Count
        {
            get
            {
                return ListBursts.Count;
            }
        }

        // Loads the effects of anyone who walks while the world loads, so their first step waits for no file.
        public static void Warm(ContentManager Content)
        {
            GetAnimation(Content, FootstepDust);
            GetAnimation(Content, WaterSplash);
            GetAnimation(Content, StrikeSparks);
        }

        public static void Add(string AnimationName, Vector3 WorldPosition)
        {
            Add(AnimationName, WorldPosition, Matrix.Identity);
        }

        // Turn: how the effect is turned and how big it is, 1 for its own size.
        public static void Add(string AnimationName, Vector3 WorldPosition, Matrix Turn)
        {
            Add(new WorldBurst(AnimationName, WorldPosition, Turn));
        }

        // For a burst its maker moves while it plays.
        public static void Add(WorldBurst NewBurst)
        {
            Add(NewBurst, 0f);
        }

        // DelaySeconds: how long before it plays.
        public static void Add(WorldBurst NewBurst, float DelaySeconds)
        {
            if (SetMissingAnimation.Contains(NewBurst.AnimationName))
            {
                return;
            }

            if (ListBursts.Count == MaximumBursts)
            {
                ListBursts.RemoveAt(0);
            }

            NewBurst.Born = SkyDraw.CloudClock + DelaySeconds;
            ListBursts.Add(NewBurst);
        }

        // Ends a burst before the end of its animation.
        public static void Remove(WorldBurst EndedBurst)
        {
            ListBursts.Remove(EndedBurst);
            WorldSounds.FadeOut(EndedBurst);
        }

        // One of the files of an effect that has several, at random.
        public static string GetVariantName(string AnimationName)
        {
            int VariantCount;
            if (!DicVariantCountByName.TryGetValue(AnimationName, out VariantCount))
            {
                VariantCount = 1;
                while (File.Exists(TavernEffects.GetAnimationFile(AnimationName + " " + (VariantCount + 1))))
                {
                    VariantCount++;
                }

                DicVariantCountByName.Add(AnimationName, VariantCount);
            }

            int Variant = VariantDice.Next(VariantCount) + 1;
            if (Variant == 1)
            {
                return AnimationName;
            }

            return AnimationName + " " + Variant;
        }

        // True when the effect has a file.
        public static bool HasAnimation(string AnimationName)
        {
            if (DicAnimationByName.ContainsKey(AnimationName))
            {
                return true;
            }

            if (SetMissingAnimation.Contains(AnimationName))
            {
                return false;
            }

            if (File.Exists(TavernEffects.GetAnimationFile(AnimationName)))
            {
                return true;
            }

            SetMissingAnimation.Add(AnimationName);
            return false;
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
            WorldSounds.Hear(View);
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

                if (Now < ActiveBurst.Born)
                {
                    continue;
                }

                StartSounds(ActiveBurst, Now - ActiveBurst.Born);
                Vector3 Center = RenderCenter(ActiveBurst);
                if (Vector3.Distance(Center, Eye) > DrawReach || Sight.Contains(new BoundingSphere(Center, ActiveBurst.Radius)) == ContainmentType.Disjoint)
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

        // The lights of the effects that play now, the strongest from the eye first, in render space: their place and how far they reach, and their color.
        public static void CollectLights(ContentManager Content, List<Vector4> ListPlace, List<Vector3> ListColor, Vector3 Eye, int MostLights)
        {
            ListPlace.Clear();
            ListColor.Clear();
            ListLightWorth.Clear();
            float Now = SkyDraw.CloudClock;
            foreach (WorldBurst ActiveBurst in ListBursts)
            {
                float Seconds = Now - ActiveBurst.Born;
                if (ActiveBurst.Light == null || Seconds < 0f)
                {
                    continue;
                }

                WorldAnimation Animation = GetAnimation(Content, ActiveBurst.AnimationName);
                if (Animation == null || Seconds >= Animation.Duration)
                {
                    continue;
                }

                Vector3 Color = ActiveBurst.Light.GetColor(Seconds, Convert.ToSingle(Animation.Duration));
                Vector3 Place = RenderCenter(ActiveBurst) + ActiveBurst.Light.GetOffset();
                float Worth = (Color.X + Color.Y + Color.Z) * ActiveBurst.Light.Radius / (Vector3.Distance(Place, Eye) + ActiveBurst.Light.Radius);
                if (Worth <= .01f)
                {
                    continue;
                }

                int Rank = ListLightWorth.Count;
                while (Rank > 0 && Worth > ListLightWorth[Rank - 1])
                {
                    Rank--;
                }

                ListLightWorth.Insert(Rank, Worth);
                ListPlace.Insert(Rank, new Vector4(Place, ActiveBurst.Light.Radius));
                ListColor.Insert(Rank, Color);
                if (ListPlace.Count > MostLights)
                {
                    ListLightWorth.RemoveAt(MostLights);
                    ListPlace.RemoveAt(MostLights);
                    ListColor.RemoveAt(MostLights);
                }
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
                    // Several bursts share it: WorldSounds plays its sounds for each of them.
                    Animation.PlaySounds = false;
                    DicAnimationByName.Add(AnimationName, Animation);
                    DicSoundCueByName.Add(AnimationName, ReadSoundCues(Animation));
                    return Animation;
                }

                Animation.Unload();
            }

            SetMissingAnimation.Add(AnimationName);
            return null;
        }

        static List<SoundCue> ReadSoundCues(WorldAnimation Animation)
        {
            List<SoundCue> ListSoundCue = new List<SoundCue>();
            foreach (List<Timeline> ListTrack in Animation.ListAnimationLayer.EngineLayer.DicTimelineEvent.Values)
            {
                foreach (Timeline Track in ListTrack)
                {
                    if (Track is SFXTimeline)
                    {
                        AddSoundCues((SFXTimeline)Track, ListSoundCue);
                    }
                }
            }

            return ListSoundCue;
        }

        static void AddSoundCues(SFXTimeline SoundTrack, List<SoundCue> ListSoundCue)
        {
            foreach (KeyValuePair<int, AnimationObjectKeyFrame> ActiveKeyFrame in SoundTrack.DicAnimationKeyFrame)
            {
                SFX Sound = new SFXTimeline.SFXKeyFrame(ActiveKeyFrame.Value).SFX;
                if (!string.IsNullOrEmpty(Sound.SFXPath))
                {
                    ListSoundCue.Add(new SoundCue(ActiveKeyFrame.Key, Sound.SFXPath, Sound.Volume, Sound.Loop));
                }
            }
        }

        // The sounds the effect reached since the last frame. It is heard whether it is in view or not.
        static void StartSounds(WorldBurst ActiveBurst, float Seconds)
        {
            int Frame = Convert.ToInt32(Math.Floor(Seconds * Timeline.FramesPerSeconds));
            foreach (SoundCue Cue in DicSoundCueByName[ActiveBurst.AnimationName])
            {
                if (Cue.Frame >= ActiveBurst.NextSoundFrame && Cue.Frame <= Frame)
                {
                    WorldSounds.Start(ActiveBurst, Cue);
                }
            }

            ActiveBurst.NextSoundFrame = Math.Max(ActiveBurst.NextSoundFrame, Frame + 1);
        }

        static Vector3 RenderCenter(WorldBurst Burst)
        {
            return ChunkOrigin.Near(Burst.WorldX, Burst.WorldZ) + new Vector3(0f, Burst.Height, 0f);
        }
    }
}
