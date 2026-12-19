using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The blast of a magnet that blew up on a ship, which only shows: the race pushes the ship once. Its radius grows over the blast time
    /// along the blast curve from its start offset, and its opacity is the elapsed fraction minus one raised to the opacity curve power, as the original's
    /// magnet blast. The center is in simulation units on the world's axes.
    /// </summary>
    public class MagnetBlastEffect
    {
        private readonly MagnetSettings Settings;
        private readonly BlastMeshEffect BlastMesh;
        private readonly System.Numerics.Vector3 SimulationCenter;
        private float Timer;

        public bool IsFinished
        {
            get
            {
                return Timer >= Settings.BlastTime;
            }
        }

        public MagnetBlastEffect(MagnetSettings Settings, RaceEffects Effects, System.Numerics.Vector3 SimulationCenter)
        {
            this.Settings = Settings;
            this.SimulationCenter = SimulationCenter;

            Timer = 0f;
            BlastMesh = new BlastMeshEffect(Effects, Settings.BlastMesh, Settings.BlastMeshRadius, Settings.OpacityParameter, SimulationCenter, 0f);
            BlastMesh.Update(SimulationCenter, 0f, 1f);
        }

        public void Update(float DeltaTime)
        {
            Timer += DeltaTime;
            float BlastProgress = Math.Min(Timer / Settings.BlastTime, 1f);
            float CurveTime = BlastProgress * (1f - Settings.BlastCurveStartOffset) + Settings.BlastCurveStartOffset;
            float BlastRadius = Settings.FinalBlastRadius * (MathF.Pow(CurveTime, Settings.BlastCurvePower) - MathF.Pow(Settings.BlastCurveStartOffset, Settings.BlastCurvePower));
            BlastMesh.Update(SimulationCenter, BlastRadius, MathF.Abs(MathF.Pow(BlastProgress - 1f, Settings.OpacityCurvePower)));
        }

        public void Remove(RaceEffects Effects)
        {
            BlastMesh.Remove(Effects);
        }
    }
}
