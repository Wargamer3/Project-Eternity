using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public static class RseLighting
    {
        public static void Load(CinematicScene Scene, string ArchivePath, string GroupName, bool LoadFog)
        {
            using ZipArchive Archive = ZipFile.OpenRead(ArchivePath);
            using StreamReader Reader = new StreamReader(Archive.Entries[0].Open());
            Dictionary<string, float> DicSetting = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            string Section = "";
            string Line = Reader.ReadLine();
            while (Line != null)
            {
                string Setting = Line.Trim();
                if (Setting.StartsWith("[", StringComparison.Ordinal))
                {
                    Section = Setting.Trim('[', ']');
                }
                else if (Setting.Length != 0 && Setting[0] != ';')
                {
                    int Separator = Setting.IndexOf('=');
                    Match SettingNumber = Regex.Match(Setting.Substring(Separator + 1), @"^[\t ]*[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?");
                    if (Separator > 0 && SettingNumber.Success && float.TryParse(SettingNumber.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float Value))
                    {
                        DicSetting.Add(Section + "." + Setting.Substring(0, Separator).Trim(), Value);
                    }
                }

                Line = Reader.ReadLine();
            }

            Scene.ListLight.Add(new SceneLight
            {
                LightingGroup = GroupName,
                Ambient = Color(DicSetting, "AMBIENTLIGHT"),
                Color = Color(DicSetting, "DIRECTIONALLIGHT1"),
                Direction = Direction(DicSetting, "DIRECTIONALLIGHT1"),
                FillColor = Color(DicSetting, "DIRECTIONALLIGHT2"),
                FillDirection = Direction(DicSetting, "DIRECTIONALLIGHT2")
            });
            for (int P = 1; P <= ScenePointLight.SlotCount; P++)
            {
                string PointSection = "POINTLIGHT" + P.ToString(CultureInfo.InvariantCulture);
                if (DicSetting.TryGetValue(PointSection + ".RADIUS", out float Radius) && Radius > 0)
                {
                    Scene.ListPointLight.Add(new ScenePointLight
                    {
                        LightingGroup = GroupName,
                        Slot = P,
                        Position = Position(DicSetting, PointSection),
                        Color = Color(DicSetting, PointSection),
                        Radius = Radius
                    });
                }
            }

            if (LoadFog)
            {
                Scene.Fog.Enabled = true;
                Scene.Fog.StartDistance = DicSetting["FOG.START"];
                Scene.Fog.EndDistance = DicSetting["FOG.END"];
                Scene.Fog.Color = Color(DicSetting, "FOG");
            }
        }

        private static string Color(Dictionary<string, float> DicSetting, string Section)
        {
            return FormattableString.Invariant($"{DicSetting[Section + ".COLR"]}, {DicSetting[Section + ".COLG"]}, {DicSetting[Section + ".COLB"]}");
        }

        private static string Direction(Dictionary<string, float> DicSetting, string Section)
        {
            Vector3 LightDirection = SorcererStreetModelLighting.GetLightDirection(DicSetting[Section + ".POSX"], DicSetting[Section + ".POSY"], DicSetting[Section + ".POSZ"]);
            return FormattableString.Invariant($"{LightDirection.X}, {LightDirection.Y}, {LightDirection.Z}");
        }

        private static string Position(Dictionary<string, float> DicSetting, string Section)
        {
            return FormattableString.Invariant($"{DicSetting[Section + ".POSX"]}, {DicSetting[Section + ".POSY"]}, {-DicSetting[Section + ".POSZ"]}");
        }
    }
}
