using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Plays the effect tracks of a replay: at each time, starts the systems and meshes whose track has begun, moves them along their samples, gives
    /// them their parameters and drops those whose track has ended. A system started after the replay jumped in time runs its emitters for the
    /// seconds it should already have lived, up to MaxPrerollTime.
    /// </summary>
    public class RaceReplayEffectPlayer
    {
        private const float MaxPrerollTime = 3f;

        private readonly RaceEffects Effects;
        private readonly List<RaceReplayEffectPlayback> ListPlayback;

        public RaceReplayEffectPlayer(RaceEffects Effects, List<RaceReplayEffectTrack> ListTrack)
        {
            this.Effects = Effects;
            ListPlayback = new List<RaceReplayEffectPlayback>(ListTrack.Count);
            foreach (RaceReplayEffectTrack SourceTrack in ListTrack)
            {
                ListPlayback.Add(new RaceReplayEffectPlayback(SourceTrack));
            }
        }

        /// <summary>
        /// Drops everything the player started, for the replay to start over from another time.
        /// </summary>
        public void Clear()
        {
            foreach (RaceReplayEffectPlayback ActivePlayback in ListPlayback)
            {
                Drop(ActivePlayback);
            }
        }

        /// <summary>
        /// Places every effect alive at the time. The seconds are those the particles run by: none while the replay is paused.
        /// </summary>
        public void Update(float Time, float DeltaTime)
        {
            foreach (RaceReplayEffectPlayback ActivePlayback in ListPlayback)
            {
                RaceReplayEffectTrack ActiveTrack = ActivePlayback.Track;
                if (!ActiveTrack.IsAliveAt(Time))
                {
                    Drop(ActivePlayback);
                    continue;
                }

                if (!ActivePlayback.IsShown())
                {
                    Start(ActivePlayback, Time);
                    if (!ActivePlayback.IsShown())
                    {
                        continue;
                    }
                }

                if (Time < ActivePlayback.LastTime)
                {
                    ActivePlayback.NextParameterIndex = 0;
                }

                ActivePlayback.LastTime = Time;
                GiveParameters(ActivePlayback, Time);
                Matrix Placement = ActiveTrack.GetPlacementAt(Time);
                if (ActivePlayback.PlayedSystem != null)
                {
                    ActivePlayback.PlayedSystem.MoveTo(Placement, DeltaTime);
                    bool IsActive = ActiveTrack.GetIsActiveAt(Time);
                    if (IsActive && !ActivePlayback.PlayedSystem.IsActive)
                    {
                        ActivePlayback.PlayedSystem.Activate();
                    }
                    else if (!IsActive && ActivePlayback.PlayedSystem.IsActive)
                    {
                        ActivePlayback.PlayedSystem.Deactivate();
                    }
                }
                else
                {
                    RaceEffects.MoveMesh(ActivePlayback.PlayedInstance, Placement);
                }
            }
        }

        private void Start(RaceReplayEffectPlayback StartedPlayback, float Time)
        {
            RaceReplayEffectTrack StartedTrack = StartedPlayback.Track;
            Matrix Placement = StartedTrack.GetPlacementAt(Time);
            StartedPlayback.NextParameterIndex = 0;
            if (!StartedTrack.IsMesh)
            {
                float PrerollTime = Math.Min(Time - StartedTrack.StartTime, MaxPrerollTime);
                StartedPlayback.PlayedSystem = Effects.StartSystem(StartedTrack.Name, Placement, PrerollTime);
            }
            else if (StartedTrack.IsMapMesh)
            {
                StartedPlayback.PlayedInstance = Effects.PlaceMapMesh(StartedTrack.Name, Placement);
            }
            else
            {
                StartedPlayback.PlayedInstance = Effects.PlaceMesh(StartedTrack.Name, Placement);
            }
        }

        private static void GiveParameters(RaceReplayEffectPlayback ActivePlayback, float Time)
        {
            List<RaceReplayEffectParameter> ListParameter = ActivePlayback.Track.ListParameter;
            while (ActivePlayback.NextParameterIndex < ListParameter.Count && ListParameter[ActivePlayback.NextParameterIndex].Time <= Time)
            {
                RaceReplayEffectParameter GivenParameter = ListParameter[ActivePlayback.NextParameterIndex];
                if (ActivePlayback.PlayedSystem != null && !GivenParameter.IsMaterial)
                {
                    ActivePlayback.PlayedSystem.SetParameter(GivenParameter.Name, new Vector3(GivenParameter.Value.X, GivenParameter.Value.Y, GivenParameter.Value.Z));
                }
                else if (ActivePlayback.PlayedSystem != null)
                {
                    ActivePlayback.PlayedSystem.SetMaterialParameter(GivenParameter.Name, GivenParameter.Value);
                }
                else
                {
                    ActivePlayback.PlayedInstance.SetMaterialParameter(GivenParameter.Name, GivenParameter.Value);
                }

                ++ActivePlayback.NextParameterIndex;
            }
        }

        private void Drop(RaceReplayEffectPlayback DroppedPlayback)
        {
            if (DroppedPlayback.PlayedSystem != null)
            {
                Effects.RemoveSystem(DroppedPlayback.PlayedSystem);
                DroppedPlayback.PlayedSystem = null;
            }

            if (DroppedPlayback.PlayedInstance != null)
            {
                Effects.RemoveMesh(DroppedPlayback.PlayedInstance);
                DroppedPlayback.PlayedInstance = null;
            }

            DroppedPlayback.NextParameterIndex = 0;
        }
    }
}
