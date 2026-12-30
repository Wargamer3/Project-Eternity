using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The options the player changed in the menu of Life Sim, kept for the next times. Those never changed follow their defaults.
    /// </summary>
    public static class SavedOptions
    {
        private const int Format = 1;
        private const string ProfileFolder = "User data/Profiles/Life Sim";
        private const string ProfileFile = "Options.bin";

        private static readonly Dictionary<LifeSimOptionMenu.Settings, int> DicValueBySetting = new Dictionary<LifeSimOptionMenu.Settings, int>();

        private static string GetProfilePath()
        {
            return ContentPaths.GetUserPath(ProfileFolder + "/" + ProfileFile);
        }

        // The size of the window and the speed of time are only for the game under way.
        private static bool IsKept(LifeSimOptionMenu.Settings Setting)
        {
            return Setting != LifeSimOptionMenu.Settings.Fullscreen && Setting != LifeSimOptionMenu.Settings.FastTime;
        }

        public static void Load()
        {
            string PathName = GetProfilePath();
            if (!File.Exists(PathName))
            {
                return;
            }

            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream, Encoding.UTF8))
                {
                    int FileFormat = BR.ReadInt32();
                    if (FileFormat != Format)
                    {
                        return;
                    }

                    int Count = BR.ReadInt32();
                    for (int S = 0; S < Count; S++)
                    {
                        string SettingName = BR.ReadString();
                        int Value = BR.ReadInt32();
                        // An option that is gone since is left out.
                        if (Enum.IsDefined(typeof(LifeSimOptionMenu.Settings), SettingName))
                        {
                            LifeSimOptionMenu.Settings Setting = Enum.Parse<LifeSimOptionMenu.Settings>(SettingName);
                            DicValueBySetting[Setting] = Value;
                            SetValue(Setting, Value);
                        }
                    }
                }
            }
        }

        // Keeps the value an option has now.
        public static void Keep(LifeSimOptionMenu.Settings ChangedSetting)
        {
            if (!IsKept(ChangedSetting))
            {
                return;
            }

            DicValueBySetting[ChangedSetting] = GetValue(ChangedSetting);
            Directory.CreateDirectory(ContentPaths.GetUserPath(ProfileFolder));
            using (FileStream Stream = new FileStream(GetProfilePath(), FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream, Encoding.UTF8))
                {
                    BW.Write(Format);
                    BW.Write(DicValueBySetting.Count);
                    foreach (KeyValuePair<LifeSimOptionMenu.Settings, int> SavedValue in DicValueBySetting)
                    {
                        BW.Write(SavedValue.Key.ToString());
                        BW.Write(SavedValue.Value);
                    }
                }
            }
        }

        private static int GetValue(LifeSimOptionMenu.Settings Setting)
        {
            switch (Setting)
            {
                case LifeSimOptionMenu.Settings.Msaa:
                    return Convert.ToInt32(PictureOptions.Msaa);

                case LifeSimOptionMenu.Settings.Shadows:
                    return PictureOptions.Shadows;

                case LifeSimOptionMenu.Settings.SoftShade:
                    return Convert.ToInt32(PictureOptions.Shade);

                case LifeSimOptionMenu.Settings.LightShafts:
                    return Convert.ToInt32(PictureOptions.Shafts);

                case LifeSimOptionMenu.Settings.TreeShadows:
                    return PictureOptions.TreeShadows;

                case LifeSimOptionMenu.Settings.Grass:
                    return PictureOptions.Grass;

                case LifeSimOptionMenu.Settings.TreeDetail:
                    return PictureOptions.Trees;

                case LifeSimOptionMenu.Settings.TreeLodDistance:
                    return PictureOptions.TreeLod;

                case LifeSimOptionMenu.Settings.TreeTriangles:
                    return PictureOptions.TreeTriangles;

                case LifeSimOptionMenu.Settings.Lamps:
                    return Convert.ToInt32(PictureOptions.Lamps);

                case LifeSimOptionMenu.Settings.LampLight:
                    return Convert.ToInt32(PictureOptions.BakedLight);

                case LifeSimOptionMenu.Settings.ViewDistance:
                    return PictureOptions.Distance;

                case LifeSimOptionMenu.Settings.VoxelGi:
                    return Convert.ToInt32(PictureOptions.Voxel);

                case LifeSimOptionMenu.Settings.EffectVolume:
                    return SoundOptions.EffectPercent;

                case LifeSimOptionMenu.Settings.FootstepVolume:
                    return SoundOptions.FootstepPercent;

                case LifeSimOptionMenu.Settings.AmbienceVolume:
                    return SoundOptions.AmbiencePercent;

                default:
                    return 0;
            }
        }

        private static void SetValue(LifeSimOptionMenu.Settings Setting, int Value)
        {
            switch (Setting)
            {
                case LifeSimOptionMenu.Settings.Msaa:
                    PictureOptions.Msaa = Value != 0;
                    break;

                case LifeSimOptionMenu.Settings.Shadows:
                    PictureOptions.Shadows = Value;
                    break;

                case LifeSimOptionMenu.Settings.SoftShade:
                    PictureOptions.Shade = Value != 0;
                    break;

                case LifeSimOptionMenu.Settings.LightShafts:
                    PictureOptions.Shafts = Value != 0;
                    break;

                case LifeSimOptionMenu.Settings.TreeShadows:
                    PictureOptions.TreeShadows = Value;
                    break;

                case LifeSimOptionMenu.Settings.Grass:
                    PictureOptions.Grass = Value;
                    break;

                case LifeSimOptionMenu.Settings.TreeDetail:
                    PictureOptions.Trees = Value;
                    break;

                case LifeSimOptionMenu.Settings.TreeLodDistance:
                    PictureOptions.TreeLod = Value;
                    break;

                case LifeSimOptionMenu.Settings.TreeTriangles:
                    PictureOptions.TreeTriangles = Value;
                    break;

                case LifeSimOptionMenu.Settings.Lamps:
                    PictureOptions.Lamps = Value != 0;
                    break;

                case LifeSimOptionMenu.Settings.LampLight:
                    PictureOptions.BakedLight = Value != 0;
                    break;

                case LifeSimOptionMenu.Settings.ViewDistance:
                    PictureOptions.Distance = Value;
                    break;

                case LifeSimOptionMenu.Settings.VoxelGi:
                    PictureOptions.Voxel = Value != 0;
                    break;

                case LifeSimOptionMenu.Settings.EffectVolume:
                    SoundOptions.EffectPercent = Value;
                    break;

                case LifeSimOptionMenu.Settings.FootstepVolume:
                    SoundOptions.FootstepPercent = Value;
                    break;

                case LifeSimOptionMenu.Settings.AmbienceVolume:
                    SoundOptions.AmbiencePercent = Value;
                    break;
            }
        }
    }
}
