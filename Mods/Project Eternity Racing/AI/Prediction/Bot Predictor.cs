using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Flies a copy of the ship ahead with one held turn and thrust, follows it along the path,
    /// and scores where it ends. The flight stops at the first step off the track.
    /// A boost prediction also pushes the copy as an air blast or a boost rocket fired when it starts would.
    /// </summary>
    public class BotPredictor
    {
        /// <summary>
        /// Boost time of a weapon that is not boosting.
        /// </summary>
        private const float NoBoostTime = -1f;

        private readonly ShipSimulation Simulation;
        private readonly BotPath Path;
        private readonly AIConstants AI;
        private readonly ShipPredictionModel Model;
        private readonly PredictedShipState State;
        private readonly PredictedTrackPosition TrackPosition;
        private readonly PredictionEvaluator Evaluator;
        private readonly AirBlastSettings AirBlast;
        private readonly RocketSettings Rocket;

        public BotPredictor(ShipSimulation Simulation, BotPath Path, AIConstants AI, Vector3 VehicleBoundingBox, BotHunter Hunter, RacingWeaponSettings WeaponSettings)
        {
            this.Simulation = Simulation;
            this.Path = Path;
            this.AI = AI;

            AirBlast = WeaponSettings.AirBlast;
            Rocket = WeaponSettings.Rocket;

            Model = new ShipPredictionModel(Simulation);
            State = new PredictedShipState();
            TrackPosition = new PredictedTrackPosition(Path, AI);
            Evaluator = new PredictionEvaluator(Path, AI, Simulation, VehicleBoundingBox, Hunter);
        }

        /// <summary>
        /// Uses the result's Turn and Thrust and fills the rest of it.
        /// </summary>
        public void Predict(PredictionResult Result, float PredictionTime)
        {
            PredictWithBoost(Result, PredictionTime, NoBoostTime, NoBoostTime);
        }

        public void PredictAirBlastBoost(PredictionResult Result, float PredictionTime)
        {
            PredictWithBoost(Result, PredictionTime, 0f, NoBoostTime);
        }

        public void PredictRocketBoost(PredictionResult Result, float PredictionTime)
        {
            PredictWithBoost(Result, PredictionTime, NoBoostTime, 0f);
        }

        /// <summary>
        /// A boost time of 0 or more is the time since that weapon started boosting; it moves on with each step.
        /// </summary>
        private void PredictWithBoost(PredictionResult Result, float PredictionTime, float AirBlastTime, float BoostRocketTime)
        {
            float DeltaTime = PredictionTime / AI.PredictionSteps;
            bool IsOnTrack;
            bool IsFacingEvaluated = false;
            int Step = 0;

            State.Initialize(Simulation);
            TrackPosition.SegmentIndex = Path.CurrentSegmentIndex;

            do
            {
                Vector2 WeaponBoostForce = State.Forward * (GetAirBlastBoostForce(AirBlastTime) + GetBoostRocketForce(BoostRocketTime));
                Model.Step(State, Result.Turn, Result.Thrust, Result.Roll, DeltaTime, WeaponBoostForce);
                if (AirBlastTime >= 0f)
                {
                    AirBlastTime += DeltaTime;
                }

                if (BoostRocketTime >= 0f)
                {
                    BoostRocketTime += DeltaTime;
                }

                Vector3 CurrentLocation = State.ListTrajectoryLocation[Step + 1];
                Vector3 PreviousLocation = State.ListTrajectoryLocation[Step];
                IsOnTrack = TrackPosition.AdvanceStep(PreviousLocation, CurrentLocation);
                ++Step;

                if (Step == AI.TurnEvaluationPredictionStep)
                {
                    Evaluator.EvaluateFacing(TrackPosition.SegmentIndex, State, Result);
                    IsFacingEvaluated = true;
                }
            }
            while (Step < AI.PredictionSteps && IsOnTrack);

            if (!IsFacingEvaluated)
            {
                Evaluator.EvaluateFacing(TrackPosition.SegmentIndex, State, Result);
            }

            Result.IsOnTrack = IsOnTrack;
            Evaluator.EvaluatePrediction(TrackPosition.SegmentIndex, State, Result);
        }

        /// <summary>
        /// The air blast's push on its owner, as AirBlast gives it: weaker near the maximum boost speed, fading over the blast time.
        /// The weapons push the ship's body with world impulses, so in simulation units their force is UnitsPerWorldUnit times larger.
        /// </summary>
        private float GetAirBlastBoostForce(float AirBlastTime)
        {
            if (AirBlastTime < 0f || AirBlastTime >= AirBlast.BlastTime)
            {
                return 0f;
            }

            float FadeBase = AirBlastTime / AirBlast.BlastTime - 1f;
            float Opacity = FadeBase;
            int Power = 1;
            while (Power < AirBlast.OpacityCurvePower)
            {
                Opacity *= FadeBase;
                ++Power;
            }

            float BoostedSpeed = MathF.Min(State.Speed, AirBlast.MaxBoostSpeed);

            return (1f - BoostedSpeed / AirBlast.MaxBoostSpeed) * Opacity * AirBlast.BoostForce * ShipSimulationSpace.UnitsPerWorldUnit;
        }

        /// <summary>
        /// The boost rocket's push, as BoostRocket gives it, for the boost time.
        /// </summary>
        private float GetBoostRocketForce(float BoostRocketTime)
        {
            if (BoostRocketTime < 0f || BoostRocketTime >= Rocket.BoostTime)
            {
                return 0f;
            }

            return Rocket.BoostForce * Simulation.AttachedProjectile.BoostRocketForceMultiplier * ShipSimulationSpace.UnitsPerWorldUnit;
        }
    }
}
