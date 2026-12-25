using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Writes the lights of a scene: what a new one starts with, whom it can light, and the directions the ball gives.
    /// </summary>
    public static class SceneLightEdit
    {
        private const string StageCharactersGroup = "Characters";

        /// <summary>
        /// The group a new light is for: the characters of the game world when the scene borrows some.
        /// </summary>
        public static string GetUsualGroup(CinematicScene Scene)
        {
            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                if (WorldModel.WorldName.Length > 0)
                {
                    return SceneLight.WorldCharactersGroup;
                }
            }

            return StageCharactersGroup;
        }

        /// <summary>
        /// The groups a light can be for, the characters of a game world first: all of them, or one by its name in the scene.
        /// </summary>
        public static List<string> GetGroupNames(CinematicScene Scene)
        {
            List<string> ListGroupName = new List<string>();
            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                if (WorldModel.WorldName.Length > 0)
                {
                    ListGroupName.Add(WorldModel.Name);
                }
            }

            if (ListGroupName.Count > 0)
            {
                ListGroupName.Insert(0, SceneLight.WorldCharactersGroup);
                ListGroupName.Add(SceneLight.WorldGroup);
            }

            SortedSet<string> SetStageGroupName = new SortedSet<string>(StringComparer.Ordinal);
            SetStageGroupName.Add(StageCharactersGroup);
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                SetStageGroupName.Add(StageModel.LightingGroup);
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneAnimation AnimationCue in SceneTimeline.ListAnimation)
                {
                    SetStageGroupName.Add(AnimationCue.LightingGroup);
                }
            }

            SetStageGroupName.Remove(string.Empty);
            SetStageGroupName.ExceptWith(ListGroupName);
            ListGroupName.AddRange(SetStageGroupName);
            return ListGroupName;
        }

        /// <summary>
        /// Starts a light with the one its group has there already: nothing changes on screen until it is moved. The first light of the characters of a game world suits a face seen by the
        /// camera instead.
        /// </summary>
        public static void TakeLight(CinematicPreview Preview, SceneLight NewLight, string LightingGroup)
        {
            SceneLight ShownLight = Preview.GetShownLight(LightingGroup, SceneLight.Hours.Always);
            if (ShownLight != null)
            {
                NewLight.TakeLight(ShownLight);
            }
            else if (LightingGroup == SceneLight.WorldCharactersGroup)
            {
                TakeReadyLight(NewLight, SceneReadyLight.GetAll(LightingGroup)[0], Preview.GetLightView(LightingGroup));
            }
        }

        /// <summary>
        /// Gives a light the colors and the directions of a ready-made one, as the camera sees them.
        /// </summary>
        public static void TakeReadyLight(SceneLight Light, SceneReadyLight ReadyLight, Matrix LightView)
        {
            Light.Enabled = true;
            Light.Ambient = WriteColor(ReadyLight.Ambient);
            Light.Color = WriteColor(ReadyLight.Color);
            Light.FillColor = WriteColor(ReadyLight.SecondColor);
            Light.Direction = WriteDirection(ReadyLight.Direction, LightView);
            Light.FillDirection = WriteDirection(ReadyLight.SecondDirection, LightView);
        }

        /// <summary>
        /// Starts a light of the night with a moon, for the scenery or for people.
        /// </summary>
        public static void TakeNightLight(SceneLight NightLight, Matrix LightView)
        {
            string NightName = "Night";
            if (NightLight.LightingGroup == SceneLight.WorldGroup)
            {
                NightName = "Moonlight";
            }

            foreach (SceneReadyLight ReadyLight in SceneReadyLight.GetAll(NightLight.LightingGroup))
            {
                if (ReadyLight.Name == NightName)
                {
                    TakeReadyLight(NightLight, ReadyLight, LightView);
                }
            }
        }

        /// <summary>
        /// Puts a new point light in the first free slot of its group, in view: above what the camera looks at, on its left and a little in front.
        /// </summary>
        public static void PlacePointLight(CinematicPreview Preview, ScenePointLight NewLight, string LightingGroup)
        {
            for (int S = ScenePointLight.SlotCount; S >= 1; S--)
            {
                ScenePointLight ShownLight = Preview.GetShownPointLight(LightingGroup, S);
                if (ShownLight == null || ShownLight.Radius <= 0)
                {
                    NewLight.Slot = S;
                }
            }

            SceneCameraPose CameraPose = Preview.CameraPose;
            float Distance = Vector3.Distance(CameraPose.Position, CameraPose.Target);
            Vector3 ViewOffset = new Vector3(-0.3f, 0.25f, 0.3f) * Distance;
            Vector3 Offset = Vector3.TransformNormal(ViewOffset, Matrix.Invert(Preview.GetLightView(SceneLight.WorldCharactersGroup)));
            NewLight.Position = SceneCoordinates.Write(CameraPose.Target + Offset);
            NewLight.Radius = Convert.ToSingle(Math.Round(Distance * 1.2f, 2));
            NewLight.Color = "0.35, 0.28, 0.2";
        }

        /// <summary>
        /// Makes the lights of one part of the day count at every hour, and the others for nobody, until ReleaseHour. Returns those that changed.
        /// </summary>
        public static List<SceneEvent> HoldHour(CinematicScene Scene, SceneLight.Hours Hour, out List<SceneLight.Hours> ListOwnHour, out List<string> ListOwnGroup)
        {
            List<SceneEvent> ListTimedLight = new List<SceneEvent>();
            ListOwnHour = new List<SceneLight.Hours>();
            ListOwnGroup = new List<string>();
            if (Hour == SceneLight.Hours.Always)
            {
                return ListTimedLight;
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneLight Light in SceneTimeline.ListLight)
                {
                    if (Light.Hour == SceneLight.Hours.Always)
                    {
                        continue;
                    }

                    ListTimedLight.Add(Light);
                    ListOwnHour.Add(Light.Hour);
                    ListOwnGroup.Add(Light.LightingGroup);
                    if (Light.Hour != Hour)
                    {
                        Light.LightingGroup = string.Empty;
                    }

                    Light.Hour = SceneLight.Hours.Always;
                }

                foreach (ScenePointLight PointLight in SceneTimeline.ListPointLight)
                {
                    if (PointLight.Hour == SceneLight.Hours.Always)
                    {
                        continue;
                    }

                    ListTimedLight.Add(PointLight);
                    ListOwnHour.Add(PointLight.Hour);
                    ListOwnGroup.Add(PointLight.LightingGroup);
                    if (PointLight.Hour != Hour)
                    {
                        PointLight.LightingGroup = string.Empty;
                    }

                    PointLight.Hour = SceneLight.Hours.Always;
                }
            }

            return ListTimedLight;
        }

        public static void ReleaseHour(List<SceneEvent> ListTimedLight, List<SceneLight.Hours> ListOwnHour, List<string> ListOwnGroup)
        {
            for (int L = 0; L < ListTimedLight.Count; L++)
            {
                SceneLight Light = ListTimedLight[L] as SceneLight;
                ScenePointLight PointLight = ListTimedLight[L] as ScenePointLight;
                if (Light != null)
                {
                    Light.Hour = ListOwnHour[L];
                    Light.LightingGroup = ListOwnGroup[L];
                }
                else
                {
                    PointLight.Hour = ListOwnHour[L];
                    PointLight.LightingGroup = ListOwnGroup[L];
                }
            }
        }

        /// <summary>
        /// The light for the other part of the day beside this one: on the same frame, for the same group. Null for a light without one.
        /// </summary>
        public static SceneLight GetOtherHour(SceneWorkbenchTrack LightTrack, SceneLight Light)
        {
            foreach (object Entry in LightTrack.ListEntry)
            {
                SceneLight OtherLight = (SceneLight)Entry;
                bool IsBeside = OtherLight.LightingGroup == Light.LightingGroup && LightTrack.GetFrame(OtherLight) == LightTrack.GetFrame(Light);
                if (IsBeside && OtherLight.Hour != Light.Hour && OtherLight.Hour != SceneLight.Hours.Always && Light.Hour != SceneLight.Hours.Always)
                {
                    return OtherLight;
                }
            }

            return null;
        }

        /// <summary>
        /// Where a light comes from, seen from the camera.
        /// </summary>
        public static Vector3 ReadDirection(string Direction, Matrix LightView)
        {
            Vector3 ViewDirection = Vector3.TransformNormal(CinematicScene.ReadVector(Direction, Vector3.Up), LightView);
            if (ViewDirection.LengthSquared() == 0)
            {
                return Vector3.Backward;
            }

            return Vector3.Normalize(ViewDirection);
        }

        public static string WriteDirection(Vector3 ViewDirection, Matrix LightView)
        {
            return SceneCoordinates.Write(Vector3.TransformNormal(ViewDirection, Matrix.Invert(LightView)));
        }

        public static string WriteColor(Vector3 LightColor)
        {
            return SceneCoordinates.Write(LightColor);
        }
    }
}
