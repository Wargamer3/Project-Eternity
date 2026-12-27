using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a story event character's pack says (its info.cfg, and the TEX_ANIME text of its pictures): its model, its motions, their sounds and the
    /// faces it can make. Several packs can add up, as an event's motions do to the costume that wears them (_LOAD_MOTION).
    /// </summary>
    public class StoryEventPack
    {
        /// <summary>
        /// A pack counts key frames a 30 Hz tick; MonsterMotion keeps them a 60 Hz tick.
        /// </summary>
        private const float SpeedRatio = 0.5f;

        /// <summary>
        /// The place of a pack without motions, after all the others.
        /// </summary>
        private const int NoMotionPlace = int.MaxValue;

        public readonly List<MonsterMotion> ListMotion;
        public readonly List<string> ListMotionName;
        public readonly List<ActionSoundCue> ListSoundCue;
        public readonly List<MonsterTextureGroup> ListTextureGroup;
        public readonly List<string> ListTextureGroupName;

        /// <summary>
        /// The folders of Textures the faces' pictures are in.
        /// </summary>
        public readonly List<string> ListPictureFolder;

        public string ModelName;
        public string ShadowModelName;

        /// <summary>
        /// BODY_SIZE's height, and the frame its lock-on would aim at (OBJECT_NAME2 of the first group), empty without one.
        /// </summary>
        public float BodyHeight;
        public string TargetNodeName;

        /// <summary>
        /// SCALE: a model whose root turns loses the scale of its own file, and the pack gives it back (e438_shigu.chr).
        /// </summary>
        public Vector3 Scale;

        private readonly Encoding ShiftJis;

        public StoryEventPack()
        {
            ListMotion = new List<MonsterMotion>();
            ListMotionName = new List<string>();
            ListSoundCue = new List<ActionSoundCue>();
            ListTextureGroup = new List<MonsterTextureGroup>();
            ListTextureGroupName = new List<string>();
            ListPictureFolder = new List<string>();
            ModelName = string.Empty;
            ShadowModelName = string.Empty;
            BodyHeight = 0f;
            TargetNodeName = string.Empty;
            Scale = Vector3.One;
            ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(932);
        }

        /// <summary>
        /// The motions of a party member's own pack, which come first in the model of its event costume. The ones past MotionCount keep their places
        /// without their names: the event's pack has motions of the same names, which are the ones the game finds.
        /// </summary>
        public void AddCharacter(PlayerCharacter Character, int MotionCount)
        {
            for (int M = 0; M < Character.ListMotion.Count; ++M)
            {
                ListMotion.Add(Character.ListMotion[M]);
                if (M < MotionCount)
                {
                    ListMotionName.Add(Character.ListMotionName[M]);
                }
                else
                {
                    ListMotionName.Add(string.Empty);
                }
            }

            ListSoundCue.AddRange(Character.ListSoundCue);
            ShadowModelName = Character.ShadowModelName;
        }

        /// <summary>
        /// The place of a pack's motions (MOTION in its info.cfg): the game looks for a motion from the lowest place up, and a pack takes the place of the
        /// one that had the same.
        /// </summary>
        public static int ReadMotionPlace(string PackPath)
        {
            string ConfigPath = BrightSky2Content.DataPath + Path.ChangeExtension(PackPath, BrightSky2Content.RoomEventExtension);
            if (File.Exists(ConfigPath))
            {
                foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(LatinText.Encoding.GetString(File.ReadAllBytes(ConfigPath))))
                {
                    if (ActiveStatement.Tag == "MOTION")
                    {
                        return ActiveStatement.GetInteger(0);
                    }
                }
            }

            return NoMotionPlace;
        }

        /// <summary>
        /// Whether the game's disc has a pack: the scripts name a few it lacks (e352_monica.chr), which the game passes over.
        /// </summary>
        public static bool IsOnDisc(string PackPath)
        {
            return File.Exists(BrightSky2Content.DataPath + Path.ChangeExtension(PackPath, BrightSky2Content.RoomEventExtension));
        }

        /// <summary>
        /// Reads a pack by its path in the game ("event/e100/e108/e108_steve.chr"). A pack without faces has no TEX_ANIME file.
        /// </summary>
        public void Read(string PackPath, List<string> ListLoadError)
        {
            string BasePath = PackPath.Substring(0, PackPath.Length - Path.GetExtension(PackPath).Length);
            string ConfigPath = BrightSky2Content.DataPath + BasePath + BrightSky2Content.RoomEventExtension;
            if (!File.Exists(ConfigPath))
            {
                ListLoadError.Add("Missing " + ConfigPath);
                return;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(ConfigPath))))
            {
                switch (ActiveStatement.Tag)
                {
                    case "MODEL":
                        ModelName = ActiveStatement.GetText(0);
                        break;

                    case "SHADOW_MODEL":
                        ShadowModelName = ActiveStatement.GetText(0);
                        break;

                    case "BODY_SIZE":
                        BodyHeight = ActiveStatement.GetNumber(0);
                        break;

                    case "OBJECT_NAME2":
                        if (ActiveStatement.GetInteger(0) == ActionEntryObject.GroupTarget && TargetNodeName == string.Empty)
                        {
                            TargetNodeName = ActiveStatement.GetText(1);
                        }

                        break;

                    case "SCALE":
                        Scale = new Vector3(ActiveStatement.GetNumber(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2));
                        break;

                    case "KEY":
                        ListMotionName.Add(ActiveStatement.GetText(0));
                        ListMotion.Add(new MonsterMotion(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2), ActiveStatement.GetNumber(3) * SpeedRatio));
                        break;

                    case "SE":
                        AddSoundCue(ActiveStatement, 0f, 0);
                        break;

                    case "SELP":
                        AddSoundCue(ActiveStatement, ActiveStatement.GetNumber(4), ActiveStatement.GetInteger(5));
                        break;
                }
            }

            ReadTextureAnimations(BasePath);
        }

        private void AddSoundCue(GridMapStatement ActiveStatement, float EndRatio, int LoopTicks)
        {
            string MotionName = ActiveStatement.GetText(0);
            int Motion = ListMotionName.LastIndexOf(MotionName);
            if (Motion < 0 || Motion != ListMotionName.IndexOf(MotionName))
            {
                return;
            }

            float Frame = GetCueFrame(ListMotion[Motion], ActiveStatement.GetNumber(3));
            if (Frame > 0f)
            {
                ListSoundCue.Add(new ActionSoundCue(MotionName, (ActionSoundCue.SoundKinds)ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2),
                    Frame, GetCueFrame(ListMotion[Motion], EndRatio), LoopTicks));
            }
        }

        /// <summary>
        /// A sound's key frame: one as it is, or a part of the motion up to 1.
        /// </summary>
        private static float GetCueFrame(MonsterMotion Keys, float Value)
        {
            if (Value > 1f)
            {
                return Value;
            }

            return Keys.Start + Value * (Keys.End - Keys.Start);
        }

        /// <summary>
        /// The TEX_ANIME groups of a pack, the ones its first line turns on playing from the start.
        /// </summary>
        public void ReadTextureAnimations(string BasePath)
        {
            string AnimationPath = BrightSky2Content.DataPath + BasePath + BrightSky2Content.TextureAnimationEnd;
            if (!File.Exists(AnimationPath))
            {
                return;
            }

            ListPictureFolder.Add(BasePath);
            MonsterTextureGroup ActiveGroup = null;
            MonsterTextureFrame ActiveFrame = null;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(AnimationPath))))
            {
                switch (ActiveStatement.Tag)
                {
                    case "TEX_ANIME":
                        ActiveGroup = new MonsterTextureGroup(ListTextureGroup.Count);
                        ActiveGroup.IsEnabled = ActiveStatement.GetInteger(1) != 0;
                        ListTextureGroup.Add(ActiveGroup);
                        ListTextureGroupName.Add(ActiveStatement.GetText(0));
                        break;

                    case "TEX_ANIME_DATA":
                        ActiveFrame = new MonsterTextureFrame();
                        ActiveGroup.ListFrame.Add(ActiveFrame);
                        break;

                    case "SRC_TEX":
                        ActiveFrame.SourceName = ActiveStatement.GetText(0);
                        ActiveFrame.SourceX = ActiveStatement.GetInteger(1);
                        ActiveFrame.SourceY = ActiveStatement.GetInteger(2);
                        ActiveFrame.Width = ActiveStatement.GetInteger(3);
                        ActiveFrame.Height = ActiveStatement.GetInteger(4);
                        break;

                    case "DEST_TEX":
                        ActiveFrame.DestinationName = ActiveStatement.GetText(0);
                        ActiveFrame.DestinationX = ActiveStatement.GetInteger(1);
                        ActiveFrame.DestinationY = ActiveStatement.GetInteger(2);
                        break;

                    case "WAIT":
                        ActiveFrame.Duration = ActiveStatement.GetInteger(0);
                        if (ActiveStatement.GetInteger(1) != 0)
                        {
                            ActiveFrame.Duration = MonsterTextureFrame.HoldDuration;
                        }

                        break;

                    case "TEX_ANIME_END":
                        HoldLastFrame(ActiveGroup);
                        break;
                }
            }
        }

        /// <summary>
        /// A group whose last record waits no tick shows all the records that wait none together, again each tick: held, they stay so.
        /// </summary>
        private static void HoldLastFrame(MonsterTextureGroup ActiveGroup)
        {
            if (ActiveGroup.ListFrame.Count == 0)
            {
                return;
            }

            MonsterTextureFrame LastFrame = ActiveGroup.ListFrame[ActiveGroup.ListFrame.Count - 1];
            if (LastFrame.Duration == 0)
            {
                LastFrame.Duration = MonsterTextureFrame.HoldDuration;
            }
        }
    }
}
