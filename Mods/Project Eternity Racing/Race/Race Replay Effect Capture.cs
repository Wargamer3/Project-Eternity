using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A particle system or mesh of the race that the replay records, with what its track last kept of it. A sample is only kept when the effect moved or
    /// changed whether it emits; the sample before such a change is kept too, so the replay holds the effect still until then.
    /// </summary>
    public class RaceReplayEffectCapture
    {
        public readonly RaceReplayEffectTrack Track;
        private readonly SceneryParticleSystem CapturedSystem;
        private readonly SceneryInstance CapturedInstance;
        private readonly Dictionary<string, Vector4> DicLastParameterByName;
        private readonly Dictionary<string, Vector4> DicLastMaterialParameterByName;
        private Matrix LastPlacement;
        private bool LastIsActive;
        private float LastKeptTime;
        private float PreviousSampleTime;
        private bool IsFirstSample;

        public RaceReplayEffectCapture(RaceReplayEffectTrack Track, SceneryParticleSystem CapturedSystem, SceneryInstance CapturedInstance)
        {
            this.Track = Track;
            this.CapturedSystem = CapturedSystem;
            this.CapturedInstance = CapturedInstance;
            DicLastParameterByName = new Dictionary<string, Vector4>();
            DicLastMaterialParameterByName = new Dictionary<string, Vector4>();

            LastPlacement = GetPlacement();
            LastIsActive = GetIsActive();
            LastKeptTime = Track.StartTime;
            PreviousSampleTime = Track.StartTime;
            IsFirstSample = true;
            Track.ListSample.Add(new RaceReplayEffectSample(Track.StartTime, LastPlacement, LastIsActive));
        }

        private Matrix GetPlacement()
        {
            if (CapturedSystem != null)
            {
                return CapturedSystem.ComponentToWorld;
            }

            return RaceEffects.GetMeshToSimulation(CapturedInstance.MeshToScenery);
        }

        private bool GetIsActive()
        {
            if (CapturedSystem != null)
            {
                return CapturedSystem.IsActive;
            }

            return true;
        }

        public void Sample(float Time)
        {
            Matrix Placement = GetPlacement();
            bool IsActive = GetIsActive();
            if (Placement != LastPlacement || IsActive != LastIsActive)
            {
                if (PreviousSampleTime > LastKeptTime)
                {
                    Track.ListSample.Add(new RaceReplayEffectSample(PreviousSampleTime, LastPlacement, LastIsActive));
                }

                Track.ListSample.Add(new RaceReplayEffectSample(Time, Placement, IsActive));
                LastPlacement = Placement;
                LastIsActive = IsActive;
                LastKeptTime = Time;
            }

            float ParameterTime = Time;
            if (IsFirstSample)
            {
                ParameterTime = Track.StartTime;
            }

            if (CapturedSystem != null)
            {
                foreach (KeyValuePair<string, Vector3> ActiveParameter in CapturedSystem.DicParameterByName)
                {
                    KeepParameter(DicLastParameterByName, ActiveParameter.Key, new Vector4(ActiveParameter.Value, 0f), false, ParameterTime);
                }

                foreach (KeyValuePair<string, Vector4> ActiveParameter in CapturedSystem.DicMaterialParameterByName)
                {
                    KeepParameter(DicLastMaterialParameterByName, ActiveParameter.Key, ActiveParameter.Value, true, ParameterTime);
                }
            }
            else
            {
                foreach (KeyValuePair<string, Vector4> ActiveParameter in CapturedInstance.DicMaterialParameterByName)
                {
                    KeepParameter(DicLastMaterialParameterByName, ActiveParameter.Key, ActiveParameter.Value, true, ParameterTime);
                }
            }

            PreviousSampleTime = Time;
            IsFirstSample = false;
        }

        private void KeepParameter(Dictionary<string, Vector4> DicLastValueByName, string ParameterName, Vector4 ParameterValue, bool IsMaterial, float ParameterTime)
        {
            Vector4 LastValue;
            if (DicLastValueByName.TryGetValue(ParameterName, out LastValue) && LastValue == ParameterValue)
            {
                return;
            }

            DicLastValueByName[ParameterName] = ParameterValue;
            Track.ListParameter.Add(new RaceReplayEffectParameter(ParameterTime, ParameterName, IsMaterial, ParameterValue));
        }
    }
}
