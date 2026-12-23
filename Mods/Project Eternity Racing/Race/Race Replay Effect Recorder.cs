using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Records every particle system and mesh the race starts through its effects while it races: the ships' thrusters, hover trails, damage and hits,
    /// the weapons' rockets, blasts, cables and shields, the wrecks. Each gets a track that the replay plays again, so the replay needs none of the
    /// ships' or the weapons' own code to show them.
    /// </summary>
    public class RaceReplayEffectRecorder
    {
        public readonly List<RaceReplayEffectTrack> ListTrack;
        private readonly Dictionary<SceneryParticleSystem, RaceReplayEffectCapture> DicCaptureBySystem;
        private readonly Dictionary<SceneryInstance, RaceReplayEffectCapture> DicCaptureByInstance;
        /// <summary>
        /// The recording's time, where the effects that start now are placed on the replay's timeline.
        /// </summary>
        public float CurrentTime;

        public RaceReplayEffectRecorder()
        {
            ListTrack = new List<RaceReplayEffectTrack>();
            DicCaptureBySystem = new Dictionary<SceneryParticleSystem, RaceReplayEffectCapture>();
            DicCaptureByInstance = new Dictionary<SceneryInstance, RaceReplayEffectCapture>();
            CurrentTime = 0f;
        }

        public void StartSystem(SceneryParticleSystem StartedSystem, string SystemName)
        {
            RaceReplayEffectTrack NewTrack = new RaceReplayEffectTrack(false, false, SystemName, CurrentTime);
            ListTrack.Add(NewTrack);
            DicCaptureBySystem.Add(StartedSystem, new RaceReplayEffectCapture(NewTrack, StartedSystem, null));
        }

        public void StartMesh(SceneryInstance PlacedInstance, string MeshName, bool IsMapMesh)
        {
            RaceReplayEffectTrack NewTrack = new RaceReplayEffectTrack(true, IsMapMesh, MeshName, CurrentTime);
            ListTrack.Add(NewTrack);
            DicCaptureByInstance.Add(PlacedInstance, new RaceReplayEffectCapture(NewTrack, null, PlacedInstance));
        }

        public void EndSystem(SceneryParticleSystem EndedSystem)
        {
            RaceReplayEffectCapture EndedCapture;
            if (DicCaptureBySystem.TryGetValue(EndedSystem, out EndedCapture))
            {
                EndedCapture.Track.EndTime = CurrentTime;
                DicCaptureBySystem.Remove(EndedSystem);
            }
        }

        public void EndMesh(SceneryInstance RemovedInstance)
        {
            RaceReplayEffectCapture EndedCapture;
            if (DicCaptureByInstance.TryGetValue(RemovedInstance, out EndedCapture))
            {
                EndedCapture.Track.EndTime = CurrentTime;
                DicCaptureByInstance.Remove(RemovedInstance);
            }
        }

        /// <summary>
        /// Keeps where each effect still going is and what it was given, at the recording's time.
        /// </summary>
        public void Sample(float Time)
        {
            CurrentTime = Time;
            foreach (RaceReplayEffectCapture ActiveCapture in DicCaptureBySystem.Values)
            {
                ActiveCapture.Sample(Time);
            }

            foreach (RaceReplayEffectCapture ActiveCapture in DicCaptureByInstance.Values)
            {
                ActiveCapture.Sample(Time);
            }
        }
    }
}
