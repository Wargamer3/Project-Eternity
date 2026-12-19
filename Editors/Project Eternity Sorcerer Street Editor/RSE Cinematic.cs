using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public sealed class RseCinematic
    {
        private enum Sections { None, SceneInformation, ObjectList, MotionList, EffectList, OverlayImageList, Setup, KeyData, CameraData, Light }

        private const float MetersPerInch = 0.0254f;
        private static readonly string[] ArrayNativeObjectNamePart = new string[]
        {
            "DUMMY_PARTICLE_GENERATOR", "DUMMY_PARTICLE", ".RSM", "DUMMY_CHARA_", "Camera", "DUMMY_POINT_LIGHT", "DUMMY_EFFECT_GENERATOR"
        };
        public readonly CinematicScene Scene;
        public readonly Dictionary<int, string> DicObjectName;
        public readonly Dictionary<int, string> DicObjectSourceName;
        public readonly List<RseCinematicCommand> ListResourceCommand;
        public readonly Dictionary<string, string> DicLightPreset;
        public readonly Dictionary<int, string> DicMotionName;
        public readonly Dictionary<int, string> DicEffectName;
        public readonly Dictionary<int, string> DicOverlayImageName;
        public int SceneNumber { get; private set; }

        public RseCinematic(string ScenePath)
        {
            Scene = new CinematicScene();
            DicObjectName = new Dictionary<int, string>();
            DicObjectSourceName = new Dictionary<int, string>();
            ListResourceCommand = new List<RseCinematicCommand>();
            DicLightPreset = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            DicMotionName = new Dictionary<int, string>();
            DicEffectName = new Dictionary<int, string>();
            DicOverlayImageName = new Dictionary<int, string>();
            Sections Section = Sections.None;
            int Frame = 0;
            int CameraObject = 0;
            foreach (string SourceLine in File.ReadLines(ScenePath))
            {
                string Line = SourceLine.Trim();
                if (Line.Length == 0 || Line[0] == '#')
                {
                    continue;
                }

                if (Line[0] == '[')
                {
                    Section = ReadSection(Line);
                    if (Section == Sections.Setup)
                    {
                        Frame = 0;
                    }
                    continue;
                }

                int Separator = Line.IndexOf('=');
                if (Separator < 0 || Section == Sections.None)
                {
                    continue;
                }

                string Command = Line.Substring(0, Separator).Trim();
                string Data = Line.Substring(Separator + 1).Trim();
                switch (Section)
                {
                    case Sections.SceneInformation:
                        if (Command == "TotalFrame")
                        {
                            Scene.FrameCount = ReadInt(Data);
                        }
                        else if (Command == "SceneNo")
                        {
                            SceneNumber = ReadInt(Data);
                        }
                        break;

                    case Sections.ObjectList:
                        if (!IsNativeObjectName(Data))
                        {
                            break;
                        }

                        int ObjectId = ReadInt(Command);
                        DicObjectSourceName.Add(ObjectId, Data);
                        if (Data == "DUMMY_EFFECT_GENERATOR")
                        {
                            Data += "_" + ObjectId.ToString(CultureInfo.InvariantCulture);
                        }
                        else if (DicObjectName.ContainsValue(Data))
                        {
                            Data += " #" + ObjectId.ToString(CultureInfo.InvariantCulture);
                        }

                        DicObjectName.Add(ObjectId, Data);
                        break;

                    case Sections.EffectList:
                        if (Data.Length != 0)
                        {
                            DicEffectName.Add(ReadInt(Command), Data);
                        }
                        break;

                    case Sections.MotionList:
                        if (Data.Length != 0 && File.Exists(Path.Combine(Path.GetDirectoryName(ScenePath), Data)))
                        {
                            DicMotionName.Add(ReadInt(Command), Path.GetFileNameWithoutExtension(Data));
                        }
                        break;

                    case Sections.OverlayImageList:
                        DicOverlayImageName.Add(ReadInt(Command), Path.GetFileNameWithoutExtension(Data));
                        break;

                    case Sections.Setup:
                    case Sections.KeyData:
                        if (Command == "TIME")
                        {
                            Frame = ReadInt(Data);
                        }
                        else
                        {
                            ReadTimelineCommand(Command, Data, Frame);
                        }
                        break;

                    case Sections.Light:
                        DicLightPreset.Add(Command, Data);
                        break;

                    case Sections.CameraData:
                        if (Command == "OBJNO")
                        {
                            CameraObject = ReadInt(Data);
                        }
                        else
                        {
                            ReadCameraKey(Command, Data, CameraObject);
                        }
                        break;
                }
            }
        }

        private static Sections ReadSection(string Header)
        {
            switch (Header)
            {
                case "[SceneInformation]":
                    return Sections.SceneInformation;

                case "[ObjectList]":
                    return Sections.ObjectList;

                case "[EffectList]":
                    return Sections.EffectList;

                case "[MotionList]":
                    return Sections.MotionList;

                case "[RST]":
                    return Sections.OverlayImageList;

                case "[Setup]":
                    return Sections.Setup;

                case "[KeyData]":
                    return Sections.KeyData;

                case "[Light]":
                    return Sections.Light;

                case "[CameraData]":
                    return Sections.CameraData;

                default:
                    return Sections.None;
            }
        }

        private void ReadCameraKey(string Command, string Data, int ObjectId)
        {
            string[] ArrayValue = Data.Split(',');
            string CameraName = DicObjectName[ObjectId];
            int Frame = ReadInt(ArrayValue[0]);
            if (Frame > Scene.FrameCount)
            {
                return;
            }

            if (Command == "KEY2")
            {
                float VerticalView = 2 * MathF.Atan(MathF.Tan(ReadFloat(ArrayValue[1]) / 2) * 9 / 16);
                Scene.ListCameraLens.Add(new SceneCameraLens { Frame = Frame, CameraName = CameraName, FieldOfView = MathHelper.ToDegrees(VerticalView) });
                Scene.ListCameraPosition.Add(new SceneCameraPositionKey { Frame = Frame, ObjectName = CameraName, Coordinates = ReadPosition(ArrayValue, 2, MetersPerInch) });
            }
            else if (Command == "KEY" && CameraName.EndsWith("_Target", StringComparison.OrdinalIgnoreCase))
            {
                CameraName = CameraName.Substring(0, CameraName.Length - "_Target".Length);
                Scene.ListCameraTarget.Add(new SceneCameraTargetKey { Frame = Frame, ObjectName = CameraName, Coordinates = ReadPosition(ArrayValue, 1, MetersPerInch) });
            }
        }

        private void ReadTimelineCommand(string Command, string Data, int Frame)
        {
            string[] ArrayValue = Data.Split(',');
            switch (Command)
            {
                case "CAMERA":
                    string CameraName = "Camera" + ReadInt(Data).ToString("D2", CultureInfo.InvariantCulture);
                    Scene.ListCameraCut.Add(new SceneCameraCut { Frame = Frame, CameraName = CameraName });
                    break;

                case "POS3":
                    if (!DicObjectName.TryGetValue(ReadInt(ArrayValue[0]), out string ObjectName))
                    {
                        break;
                    }
                    if (!ObjectName.StartsWith("Camera", StringComparison.OrdinalIgnoreCase))
                    {
                        Scene.ListPosition.Add(new ScenePositionKey { Frame = Frame, ObjectName = ObjectName, Coordinates = ReadPosition(ArrayValue, 1, 1f) });
                    }
                    break;

                case "SCL3":
                    if (DicObjectName.TryGetValue(ReadInt(ArrayValue[0]), out string ScaleObjectName))
                    {
                        Scene.ListScale.Add(new SceneScaleKey { Frame = Frame, ObjectName = ScaleObjectName, Coordinates = ReadScale(ArrayValue, 1) });
                    }
                    break;

                case "PROC":
                    if (ReadInt(ArrayValue[0]) == 100)
                    {
                        SceneFade.FadeStyles Fade = SceneFade.FadeStyles.FromBlack;
                        switch (ReadInt(ArrayValue[1]))
                        {
                            case 1:
                                Fade = SceneFade.FadeStyles.ToBlack;
                                break;

                            case 2:
                                Fade = SceneFade.FadeStyles.FromWhite;
                                break;

                            case 3:
                                Fade = SceneFade.FadeStyles.ToWhite;
                                break;
                        }

                        Scene.ListFade.Add(new SceneFade { Frame = Frame, Duration = Convert.ToInt32(ReadFloat(ArrayValue[2])), Fade = Fade });
                    }
                    else
                    {
                        ListResourceCommand.Add(new RseCinematicCommand(Frame, Command, ArrayValue));
                    }
                    break;

                case "XTIME":
                    break;

                default:
                    ListResourceCommand.Add(new RseCinematicCommand(Frame, Command, ArrayValue));
                    break;
            }
        }

        private static bool IsNativeObjectName(string ObjectName)
        {
            foreach (string NativeObjectNamePart in ArrayNativeObjectNamePart)
            {
                if (ObjectName.Contains(NativeObjectNamePart, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string ReadPosition(string[] ArrayValue, int Start, float Scale)
        {
            float X = ReadFloat(ArrayValue[Start]) * Scale;
            float Y = ReadFloat(ArrayValue[Start + 1]) * Scale;
            float Z = -ReadFloat(ArrayValue[Start + 2]) * Scale;
            return FormattableString.Invariant($"{X}, {Y}, {Z}");
        }

        private static string ReadScale(string[] ArrayValue, int Start)
        {
            float X = ReadFloat(ArrayValue[Start]);
            float Y = ReadFloat(ArrayValue[Start + 1]);
            float Z = ReadFloat(ArrayValue[Start + 2]);
            return FormattableString.Invariant($"{X * MetersPerInch}, {Y * MetersPerInch}, {Z * MetersPerInch}");
        }

        private static int ReadInt(string Text)
        {
            return int.Parse(Text, CultureInfo.InvariantCulture);
        }

        private static float ReadFloat(string Text)
        {
            return float.Parse(Text, CultureInfo.InvariantCulture);
        }
    }

    public sealed class RseCinematicCommand
    {
        public readonly int Frame;
        public readonly string Name;
        public readonly string[] ArrayValue;

        public RseCinematicCommand(int Frame, string Name, string[] ArrayValue)
        {
            this.Frame = Frame;
            this.Name = Name;
            this.ArrayValue = ArrayValue;
        }
    }
}
