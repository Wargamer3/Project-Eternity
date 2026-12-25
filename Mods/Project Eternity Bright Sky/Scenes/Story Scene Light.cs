using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opacity keys of a scene that change its light: "Hour 18.5" makes it half past six in the evening in the map, "Light 2" takes the map's set of lights of
    /// that number, "Back 10 50 100" gives what is behind everything that colour, "Max.Light 64 64 64" gives Max a light of his own, 128 full, and
    /// "Max.Light map" the map's again. "Monsters" shows those of the floor at 100, and hides them at 0;
    /// "Point p06_d03b01|fire" lights a lamp or a fire of a part of the map at 100, and puts it out at 0;
    /// "Motion p01_s01|train_door open" gives something that moves by itself in the map the motion of that name;
    /// "Hit 10 20 -5" is the sparks of a blow at that place. What the scene leaves stays, as with the scripts.
    /// </summary>
    public class StorySceneLight
    {
        public const string OwnLightName = "Light ";
        private const string HourName = "Hour ";
        private const string LightSetName = "Light ";
        private const string BackName = "Back ";
        private const string MonstersName = "Monsters";
        private const string PointName = "Point ";
        private const string MotionName = "Motion ";
        private const string HitName = "Hit ";
        private const string MapLightName = "map";
        private const int NoFrame = -1;

        private readonly IStorySceneWorld World;
        private readonly List<SceneOpacity> ListMapCue;

        /// <summary>
        /// The frame the keys were followed up to.
        /// </summary>
        private int ReachedFrame;

        public StorySceneLight(IStorySceneWorld World)
        {
            this.World = World;
            ListMapCue = new List<SceneOpacity>();
            ReachedFrame = NoFrame;
        }

        public void Restart()
        {
            ReachedFrame = NoFrame;
        }

        public void ReadCues(CinematicScene PlayedRoute)
        {
            ListMapCue.Clear();
            foreach (SceneOpacity ActiveCue in PlayedRoute.ListOpacity)
            {
                if (ActiveCue.ObjectName.StartsWith(HourName, StringComparison.Ordinal) || ActiveCue.ObjectName.StartsWith(LightSetName, StringComparison.Ordinal)
                    || ActiveCue.ObjectName.StartsWith(BackName, StringComparison.Ordinal) || ActiveCue.ObjectName == MonstersName
                    || ActiveCue.ObjectName.StartsWith(PointName, StringComparison.Ordinal) || ActiveCue.ObjectName.StartsWith(MotionName, StringComparison.Ordinal)
                    || ActiveCue.ObjectName.StartsWith(HitName, StringComparison.Ordinal))
                {
                    ListMapCue.Add(ActiveCue);
                }
            }
        }

        /// <summary>
        /// Follows the keys of the map up to a frame.
        /// </summary>
        public void StepTo(int Frame)
        {
            foreach (SceneOpacity ActiveCue in ListMapCue)
            {
                if (ActiveCue.Frame <= ReachedFrame || ActiveCue.Frame > Frame)
                {
                    continue;
                }

                if (ActiveCue.ObjectName == MonstersName)
                {
                    World.ShowMonsters(ActiveCue.Percent > 0);
                    continue;
                }

                if (ActiveCue.ObjectName.StartsWith(PointName, StringComparison.Ordinal))
                {
                    string[] ArrayName = ActiveCue.ObjectName.Substring(PointName.Length).Split(StoryScenePart.PieceSeparator);
                    if (ArrayName.Length == 2)
                    {
                        World.ShowMapPoint(ArrayName[0], ArrayName[1], ActiveCue.Percent > 0);
                    }

                    continue;
                }

                if (ActiveCue.ObjectName.StartsWith(HitName, StringComparison.Ordinal))
                {
                    Vector3 HitPosition;
                    if (StorySceneWaves.ReadNumbers(ActiveCue.ObjectName.Substring(HitName.Length), out HitPosition))
                    {
                        World.AddEventHit(HitPosition);
                    }

                    continue;
                }

                if (ActiveCue.ObjectName.StartsWith(MotionName, StringComparison.Ordinal))
                {
                    string[] ArrayName = ActiveCue.ObjectName.Substring(MotionName.Length).Split(StoryScenePart.PieceSeparator);
                    int NameEnd = ArrayName[ArrayName.Length - 1].IndexOf(' ');
                    if (ArrayName.Length == 2 && NameEnd > 0)
                    {
                        World.SetPieceMotion(ArrayName[0], ArrayName[1].Substring(0, NameEnd), ArrayName[1].Substring(NameEnd + 1));
                    }

                    continue;
                }

                float Number;
                string NumberText = ActiveCue.ObjectName.Substring(ActiveCue.ObjectName.IndexOf(' ') + 1);
                if (ActiveCue.ObjectName.StartsWith(BackName, StringComparison.Ordinal))
                {
                    Vector3 BackColor;
                    if (StorySceneWaves.ReadNumbers(NumberText, out BackColor))
                    {
                        World.SetEventBackColor(new Color(BackColor / byte.MaxValue));
                    }

                    continue;
                }

                if (!float.TryParse(NumberText, NumberStyles.Float, CultureInfo.InvariantCulture, out Number))
                {
                    continue;
                }

                if (ActiveCue.ObjectName.StartsWith(HourName, StringComparison.Ordinal))
                {
                    World.SetEventHour(Number);
                }
                else
                {
                    World.SetEventLight((int)Number);
                }
            }

            ReachedFrame = Math.Max(ReachedFrame, Frame);
        }

        /// <summary>
        /// Lights a character as a key's name after its "Light " says.
        /// </summary>
        public static void LightCharacter(StoryEventCharacter Character, string LightText)
        {
            Vector3 LightColor;
            if (LightText != MapLightName && StorySceneWaves.ReadNumbers(LightText, out LightColor))
            {
                Character.SetLight(false, LightColor);
                return;
            }

            Character.SetLight(true, new Vector3(CharacterModel.FullIntensity));
        }
    }
}
