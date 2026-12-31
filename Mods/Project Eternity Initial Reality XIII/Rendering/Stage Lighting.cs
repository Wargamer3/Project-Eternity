using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The lights a scene puts on a lighting group at a frame, as a model of the group receives them.
    /// </summary>
    public sealed class StageLighting
    {
        // The two lights of the light cue, then the first two point lights.
        private const int LightCount = 4;
        // A point light uses three times the colour written in the scene.
        private const float PointLightStrength = 3;
        // The third point light is a lamp among the characters: it lights the models it reaches, each point by its own distance.
        private const int LampSlot = 3;

        public readonly Vector4[] ArrayDirection;
        public readonly Vector4[] ArrayColor;
        public Vector4 Ambient;
        // Where the lamp is, then how fast it fades.
        public Vector4 LampPlace;
        // Its colour, then 1 when it lights this model, 2 when it is also the light that casts the shadow.
        public Vector4 LampColor;
        // The light that was measured where the model stands, then the base of its skeleton and 1 when there is some.
        public readonly Vector4[] ArrayMeasuredLight;
        public Vector4 MeasuredLightRoot;

        public StageLighting()
        {
            ArrayDirection = new Vector4[LightCount];
            ArrayColor = new Vector4[LightCount];
            ArrayMeasuredLight = new Vector4[StageMeasuredLight.NumberCount];
            Ambient = Vector4.One;
        }

        public void Read(CinematicScene Route, int Frame, string LightingGroup, Vector3 ModelCenter, float ModelRadius, List<StageModel> ListModel, float LampFade, bool HasLampShadow)
        {
            for (int L = 0; L < LightCount; L++)
            {
                ArrayDirection[L] = new Vector4(0, 1, 0, 0);
                ArrayColor[L] = Vector4.Zero;
            }

            SceneLight ActiveLight = null;
            foreach (SceneLight LightCue in Route.ListLight)
            {
                if (LightCue.LightingGroup == LightingGroup && LightCue.IsPlaying(Frame) && LightCue.TakesOver(ActiveLight))
                {
                    ActiveLight = LightCue;
                }
            }

            // Without a light, a model shows its own colours.
            Ambient = Vector4.One;
            if (ActiveLight != null && ActiveLight.Enabled)
            {
                float LightWeight = GetLightWeight(Route, Frame, LightingGroup, ActiveLight);
                float Strength = 0.3f + 0.7f * LightWeight;
                Ambient = new Vector4(Vector3.Lerp(new Vector3(0.25f), CinematicScene.ReadVector(ActiveLight.Ambient, Vector3.One), LightWeight), 1);
                SetLight(0, CinematicScene.ReadVector(ActiveLight.Direction, Vector3.Up), CinematicScene.ReadVector(ActiveLight.Color, Vector3.Zero) * Strength);
                SetLight(1, CinematicScene.ReadVector(ActiveLight.FillDirection, Vector3.Up), CinematicScene.ReadVector(ActiveLight.FillColor, Vector3.Zero) * Strength);
            }

            ReadPointLights(Route, Frame, LightingGroup, ModelCenter, ListModel);
            ReadLamp(Route, Frame, LightingGroup, ModelCenter, ModelRadius, ListModel, LampFade, HasLampShadow);
        }

        public void ReadMeasuredLight(StagePlace Place, int Frame, Vector3 RootPosition)
        {
            MeasuredLightRoot = Vector4.Zero;
            if (Place.ReadMeasuredLight(RootPosition, Frame, ArrayMeasuredLight))
            {
                MeasuredLightRoot = new Vector4(RootPosition, 1);
            }
        }

        private void ReadPointLights(CinematicScene Route, int Frame, string LightingGroup, Vector3 ModelCenter, List<StageModel> ListModel)
        {
            for (int S = 1; S <= LightCount - 2; S++)
            {
                ScenePointLight ActivePointLight = GetPointLight(Route, Frame, LightingGroup, S);
                if (ActivePointLight != null)
                {
                    Vector3 Offset = GetPosition(ActivePointLight, ListModel) - ModelCenter;
                    float Strength = Math.Max(0, 1 - Offset.Length() / ActivePointLight.Radius) * PointLightStrength;
                    SetLight(S + 1, Offset, CinematicScene.ReadVector(ActivePointLight.Color, Vector3.One) * Strength);
                }
            }
        }

        /// <summary>
        /// The reach of a lamp only tells which models it lights: its light doesn't stop there.
        /// </summary>
        private void ReadLamp(CinematicScene Route, int Frame, string LightingGroup, Vector3 ModelCenter, float ModelRadius, List<StageModel> ListModel, float LampFade, bool HasLampShadow)
        {
            LampPlace = Vector4.Zero;
            LampColor = Vector4.Zero;
            ScenePointLight ActiveLamp = GetPointLight(Route, Frame, LightingGroup, LampSlot);
            if (ActiveLamp != null)
            {
                Vector3 LampPosition = GetPosition(ActiveLamp, ListModel);
                if (Vector3.Distance(LampPosition, ModelCenter) <= ActiveLamp.Radius + ModelRadius)
                {
                    LampPlace = new Vector4(LampPosition, LampFade);
                    LampColor = new Vector4(CinematicScene.ReadVector(ActiveLamp.Color, Vector3.One) * PointLightStrength, 1);
                    if (HasLampShadow)
                    {
                        LampColor.W = 2;
                    }
                }
            }
        }

        /// <summary>
        /// Null when the group has no light in this slot, or when it is off.
        /// </summary>
        private static ScenePointLight GetPointLight(CinematicScene Route, int Frame, string LightingGroup, int Slot)
        {
            ScenePointLight ActivePointLight = null;
            foreach (ScenePointLight PointLightCue in Route.ListPointLight)
            {
                if (PointLightCue.LightingGroup == LightingGroup && PointLightCue.Slot == Slot && PointLightCue.IsPlaying(Frame) && PointLightCue.TakesOver(ActivePointLight))
                {
                    ActivePointLight = PointLightCue;
                }
            }

            if (ActivePointLight != null && ActivePointLight.Radius <= 0)
            {
                return null;
            }

            return ActivePointLight;
        }

        private static Vector3 GetPosition(ScenePointLight PointLightCue, List<StageModel> ListModel)
        {
            Vector3 LightPosition = CinematicScene.ReadVector(PointLightCue.Position, Vector3.Zero);
            foreach (StageModel HoldingModel in ListModel)
            {
                if (HoldingModel.LentCharacter.Name == PointLightCue.PositionNode)
                {
                    return Vector3.Transform(LightPosition, HoldingModel.GetWorldMatrix());
                }
            }

            return LightPosition;
        }

        private void SetLight(int LightIndex, Vector3 Direction, Vector3 LightColor)
        {
            if (Direction.LengthSquared() > 0)
            {
                ArrayDirection[LightIndex] = new Vector4(Vector3.Normalize(Direction), 0);
                ArrayColor[LightIndex] = new Vector4(LightColor, 0);
            }
        }

        private static float GetLightWeight(CinematicScene Route, int Frame, string LightingGroup, SceneLight ActiveLight)
        {
            SceneLightingTransition ActiveTransition = null;
            foreach (SceneLightingTransition TransitionCue in Route.ListLightingTransition)
            {
                if (TransitionCue.Frame >= ActiveLight.Frame && TransitionCue.IsPlaying(Frame)
                    && (string.IsNullOrEmpty(TransitionCue.LightingGroup) || TransitionCue.LightingGroup == LightingGroup)
                    && TransitionCue.TakesOver(ActiveTransition))
                {
                    ActiveTransition = TransitionCue;
                }
            }

            if (ActiveTransition == null)
            {
                return 1;
            }

            return 1 - Math.Clamp((Frame - ActiveTransition.Frame) / Math.Max(1f, ActiveTransition.Duration), 0, 1);
        }
    }
}
