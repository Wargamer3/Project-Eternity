using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{


    public sealed class SpellPresentation
    {

        private const int LegacyCardVersion = 0x31505353;
        private const int CardVersion = 0x32505353;
        private const int CardMotionVersion = 0x33505353;

        private static readonly Lazy<Dictionary<string, SpellPresentation>> DicTerrainChange;
        public enum TargetMotions { Hit, Depart }

        static SpellPresentation()
        {
            DicTerrainChange = new Lazy<Dictionary<string, SpellPresentation>>(LoadTerrainChanges);
        }


        [Browsable(false)]
        public string Visual { get; set; }
        [Description("Animation clip name inside the visual effect.")]
        public string Animation { get; set; } = "";
        [Description("Card-name audio path, relative to Content.")]
        public string Announcement { get; set; } = "";
        [Description("Effect audio path, relative to Content.")]
        public string Sound { get; set; } = "";
        public double SoundFrame { get; set; }
        [Description("Effect frame at which the creature's hit animation starts; -1 disables hit reaction.")]
        public double HitFrame { get; set; } = 20;
        [Description("Motion applied to the creature at the target frame.")]
        public TargetMotions TargetMotion { get; set; }
        public double FramesPerSecond { get; set; } = 60;
        public float Scale { get; set; } = 0.2f;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Animation) || !FloatingPoint.IsFinite(FramesPerSecond) || FramesPerSecond <= 0 || !FloatingPoint.IsFinite(SoundFrame) || SoundFrame < 0
                || !FloatingPoint.IsFinite(HitFrame) || HitFrame < -1 || !FloatingPoint.IsFinite(Scale) || Scale <= 0 || !Enum.IsDefined(typeof(TargetMotions), TargetMotion))
            {
                throw new InvalidDataException("Invalid spell presentation timing, scale or animation.");
            }

            AssetPath(Visual);
            if (!string.IsNullOrEmpty(Announcement))
            {
                AssetPath(Announcement);
            }

            AssetPath(Sound);
            if (!string.Equals(Path.GetExtension(Visual), ".glb", StringComparison.OrdinalIgnoreCase) && !string.Equals(Path.GetExtension(Visual), ".pefx", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Spell presentation requires a GLB or PEFX activation animation.");
            }
        }

        public SpellPresentation Copy()
        {
            return (SpellPresentation)MemberwiseClone();
        }

        public SpellPresentation ResolveAssets()
        {
            Validate();
            SpellPresentation Definition = Copy();
            Definition.Visual = ResolveAsset(Definition.Visual);
            if (!string.IsNullOrEmpty(Definition.Announcement))
            {
                Definition.Announcement = ResolveAsset(Definition.Announcement);
            }

            Definition.Sound = ResolveAsset(Definition.Sound);
            return Definition;
        }

        private static string AssetPath(string RelativePath)
        {
            if (string.IsNullOrWhiteSpace(RelativePath) || Path.IsPathRooted(RelativePath))
            {
                throw new InvalidDataException("Spell presentation assets must be relative to Content.");
            }

            string ContentRoot = Path.GetFullPath(ProjectEternity.Core.ContentPaths.GetReadPath("Content")) + Path.DirectorySeparatorChar;
            string FullPath = Path.GetFullPath(Path.Combine(ContentRoot, RelativePath));
            if (!FullPath.StartsWith(ContentRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Spell presentation asset is outside Content: " + RelativePath);
            }

            return FullPath;
        }

        private static string ResolveAsset(string RelativePath)
        {
            string FullPath = AssetPath(RelativePath);
            if (!File.Exists(FullPath))
            {
                throw new FileNotFoundException("Spell presentation asset is missing.", FullPath);
            }

            return FullPath;
        }

        public static SpellPresentation ReadCardData(BinaryReader BR, string Visual)
        {
            int Version = BR.ReadInt32();
            if (Version != LegacyCardVersion && Version != CardVersion && Version != CardMotionVersion)
            {
                throw new InvalidDataException("Unsupported card presentation version.");
            }

            if (!BR.ReadBoolean())
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(Visual))
            {
                throw new InvalidDataException("A card presentation requires a skill and a visual.");
            }

            return Read(BR, Visual, Version != LegacyCardVersion, Version == CardMotionVersion);
        }

        public static void WriteCardData(BinaryWriter BW, SpellPresentation Presentation)
        {
            Presentation?.Validate();
            bool HasTargetMotion = Presentation != null && Presentation.TargetMotion != TargetMotions.Hit;
            BW.Write(HasTargetMotion ? CardMotionVersion : CardVersion);
            BW.Write(Presentation != null);
            Presentation?.Write(BW, HasTargetMotion);
        }

        public static SpellPresentation Read(BinaryReader BR, string Visual, bool HasHitFrame = true, bool HasTargetMotion = false)
        {
            SpellPresentation Definition = new SpellPresentation
            {
                Visual = Visual,
                Animation = BR.ReadString(),
                Announcement = BR.ReadString(),
                Sound = BR.ReadString(),
                SoundFrame = BR.ReadDouble(),
                FramesPerSecond = BR.ReadDouble(),
                Scale = BR.ReadSingle()
            };
            if (HasHitFrame)
            {
                Definition.HitFrame = BR.ReadDouble();
            }

            if (HasTargetMotion)
            {
                Definition.TargetMotion = (TargetMotions)BR.ReadByte();
            }

            Definition.Validate();
            return Definition;
        }

        public void Write(BinaryWriter BW, bool HasTargetMotion = false)
        {
            Validate();
            BW.Write(Animation);
            BW.Write(Announcement);
            BW.Write(Sound);
            BW.Write(SoundFrame);
            BW.Write(FramesPerSecond);
            BW.Write(Scale);
            BW.Write(HitFrame);
            if (HasTargetMotion)
            {
                BW.Write((byte)TargetMotion);
            }
        }

        private static Dictionary<string, SpellPresentation> LoadTerrainChanges()
        {
            string Path = System.IO.Path.Combine("Content", "Sorcerer Street", "Terrain Change Effects.json");
            Dictionary<string, SpellPresentation> DicEffect = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, SpellPresentation>>(File.ReadAllText(Path));
            if (DicEffect == null)
            {
                throw new InvalidDataException("The terrain change effect catalog is empty.");
            }
            return DicEffect;
        }

        public static SpellPresentation ForTerrainType(SpellPresentation Presentation, string Type)
        {
            if (!DicTerrainChange.Value.TryGetValue(Type, out SpellPresentation Effect))
            {
                throw new InvalidOperationException("No land-change presentation is configured for " + Type + ".");
            }

            SpellPresentation Copy = Presentation.Copy();
            Copy.Visual = Effect.Visual.Replace('/', Path.DirectorySeparatorChar);
            Copy.Animation = Effect.Animation;
            Copy.Sound = Effect.Sound.Replace('/', Path.DirectorySeparatorChar);
            return Copy;
        }

        public static void PreloadTerrainChanges(SorcererStreetMap Map)
        {
            foreach (SpellPresentation Effect in DicTerrainChange.Value.Values)
            {
                Map.GetSpellVisual(new SpellPresentation { Visual = Path.Combine("Content", Effect.Visual) });
            }
        }

    }

    public sealed class SpellPresentationSequence
    {
        private readonly double Duration;
        private readonly double SoundTime;
        private bool SoundStarted;

        public bool VisualStarted;
        public bool PlaySound;
        public bool IsComplete;
        public double Seconds;

        public SpellPresentationSequence(double Duration, double SoundTime)
        {
            if (!FloatingPoint.IsFinite(Duration) || Duration <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Duration));
            }
            if (!FloatingPoint.IsFinite(SoundTime) || SoundTime < 0 || SoundTime > Duration)
            {
                throw new ArgumentOutOfRangeException(nameof(SoundTime));
            }
            this.Duration = Duration;
            this.SoundTime = SoundTime;
        }

        public void Update(double ElapsedSeconds, bool AnnouncementPlaying)
        {
            if (!FloatingPoint.IsFinite(ElapsedSeconds) || ElapsedSeconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ElapsedSeconds));
            }
            PlaySound = false;
            if (IsComplete)
            {
                return;
            }
            if (!VisualStarted)
            {
                if (AnnouncementPlaying)
                {
                    return;
                }
                VisualStarted = true;
            }
            else
            {
                Seconds = Math.Min(Seconds + ElapsedSeconds, Duration);
            }
            if (!SoundStarted && Seconds >= SoundTime)
            {
                SoundStarted = true;
                PlaySound = true;
            }
            IsComplete = Seconds >= Duration;
        }
    }
}
