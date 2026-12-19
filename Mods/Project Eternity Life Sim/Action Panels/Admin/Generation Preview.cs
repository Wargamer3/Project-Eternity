using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The World tab's generation settings and the preview of the seed they would generate. The preview builds the land and water
    // in memory a few milliseconds per frame, then marks the villages and region borders again whenever a setting changes.
    sealed class GenerationPreview
    {
        public enum Options { Towns, SmallestTier, LargestTier, TownGap, WaterClearance, LotWidth, Setback, TavernScale, AbandonedScale, DemonicScale, AbandonedRegion, DemonicRegion }

        public readonly GenerationSettings Settings;
        // The seed a new map is previewed and generated with.
        public int Seed;
        WorldGenerator Job;
        int JobSeed;
        WorldGenerator.WorldSize JobSize;

        public GenerationPreview()
        {
            Settings = new GenerationSettings();
            Seed = PickSeed();
        }

        static int PickSeed()
        {
            return Random.Shared.Next(1, int.MaxValue);
        }

        // Keeps a preview of this seed and size and builds it for a few milliseconds.
        public void Step(int PreviewSeed, WorldGenerator.WorldSize Size)
        {
            if (Job == null || JobSeed != PreviewSeed || JobSize.Chunks != Size.Chunks || JobSize.ChunkSize != Size.ChunkSize || JobSize.Spacing != Size.Spacing)
            {
                Release();
                Job = WorldGenerator.BeginPreview(PreviewSeed, Size, Settings);
                JobSeed = PreviewSeed;
                JobSize = Size;
            }

            Stopwatch Clock = Stopwatch.StartNew();
            while (!Job.IsPreviewReady() && Clock.ElapsedMilliseconds < 8)
            {
                Job.Step();
            }
        }

        public void Release()
        {
            if (Job != null)
            {
                Job.ReleasePreview();
                Job = null;
            }
        }

        public Texture2D GetTexture(GraphicsDevice Device)
        {
            if (Job == null)
            {
                return null;
            }
            return Job.Preview(Device);
        }

        public string GetStatus()
        {
            if (Job == null)
            {
                return "";
            }
            if (Job.IsPreviewReady())
            {
                return Job.PreviewSummary;
            }
            return "Previewing seed " + JobSeed + ": " + Job.Status;
        }

        public void Activate(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.GenerationOption:
                    ChangeOption(Enum.GetValues<Options>()[Button.Value / 2], GetStep(Button.Value));
                    break;

                case EditorControls.GenerationWeight:
                    VillageTheme Theme;
                    string Work;
                    GetWorkRow(Button.Value / 2, out Theme, out Work);
                    Settings.ChangeWorkWeight(Theme, Work, GetStep(Button.Value));
                    break;

                case EditorControls.NewSeed:
                    Seed = PickSeed();
                    break;
            }
            if (Job != null)
            {
                Job.ChangeSettings(Settings);
            }
        }

        // Even values lower a setting and odd values raise it.
        static int GetStep(int Value)
        {
            if (Value % 2 == 1)
            {
                return 1;
            }
            return -1;
        }

        void ChangeOption(Options Option, int Step)
        {
            switch (Option)
            {
                case Options.Towns:
                    Settings.ChangeTownCount(Step);
                    break;

                case Options.SmallestTier:
                    Settings.ChangeSmallestTier(Step);
                    break;

                case Options.LargestTier:
                    Settings.ChangeLargestTier(Step);
                    break;

                case Options.TownGap:
                    Settings.ChangeTownGap(Step);
                    break;

                case Options.WaterClearance:
                    Settings.ChangeWaterClearance(Step);
                    break;

                case Options.LotWidth:
                    Settings.ChangeLotWidth(Step);
                    break;

                case Options.Setback:
                    Settings.ChangeSetback(Step);
                    break;

                case Options.TavernScale:
                    Settings.ChangeRegionScale(VillageTheme.Tavern, Step);
                    break;

                case Options.AbandonedScale:
                    Settings.ChangeRegionScale(VillageTheme.Abandoned, Step);
                    break;

                case Options.DemonicScale:
                    Settings.ChangeRegionScale(VillageTheme.Demonic, Step);
                    break;

                case Options.AbandonedRegion:
                    Settings.ToggleRegion(VillageTheme.Abandoned);
                    break;

                default:
                    Settings.ToggleRegion(VillageTheme.Demonic);
                    break;
            }
        }

        public string GetOptionLabel(Options Option)
        {
            switch (Option)
            {
                case Options.Towns:
                    return Settings.GetTownCountLabel();

                case Options.SmallestTier:
                    return "Small: " + GenerationSettings.GetTierLabel(Settings.SmallestTier);

                case Options.LargestTier:
                    return "Large: " + GenerationSettings.GetTierLabel(Settings.LargestTier);

                case Options.TownGap:
                    return Settings.GetTownGapLabel();

                case Options.WaterClearance:
                    return Settings.GetWaterClearanceLabel();

                case Options.LotWidth:
                    return Settings.GetLotWidthLabel();

                case Options.Setback:
                    return Settings.GetSetbackLabel();

                case Options.TavernScale:
                    return Settings.GetRegionLabel(VillageTheme.Tavern);

                case Options.AbandonedScale:
                case Options.AbandonedRegion:
                    return Settings.GetRegionLabel(VillageTheme.Abandoned);

                default:
                    return Settings.GetRegionLabel(VillageTheme.Demonic);
            }
        }

        // The building rows list the Tavern, Abandoned and Demonic buildings in turn.
        public static List<VillageTheme> GetThemeOrder()
        {
            List<VillageTheme> ListThemes = new List<VillageTheme>();
            ListThemes.Add(VillageTheme.Tavern);
            ListThemes.Add(VillageTheme.Abandoned);
            ListThemes.Add(VillageTheme.Demonic);
            return ListThemes;
        }

        public static void GetWorkRow(int Row, out VillageTheme Theme, out string Work)
        {
            Theme = VillageTheme.Tavern;
            Work = "";
            int Index = Row;
            foreach (VillageTheme RowTheme in GetThemeOrder())
            {
                List<string> ListWorks = GenerationSettings.GetThemeWorks(RowTheme, true);
                if (Index < ListWorks.Count)
                {
                    Theme = RowTheme;
                    Work = ListWorks[Index];
                    return;
                }
                Index -= ListWorks.Count;
            }
        }
    }
}
