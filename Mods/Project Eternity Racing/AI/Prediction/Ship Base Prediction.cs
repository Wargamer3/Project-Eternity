using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Where a ship goes if it holds its current turn, thrust and roll, from the native base prediction every vehicle makes each tick.
    /// The planar model runs the bots' full prediction, without stopping at the track's edge. A negative thrust is the brake.
    /// Locations are in simulation units, the start location first.
    /// </summary>
    public class ShipBasePrediction
    {
        private readonly ShipSimulation Simulation;
        private readonly AIConstants AI;
        private readonly ShipPredictionModel Model;
        private readonly PredictedShipState State;
        private readonly float SecondsPerPredictionStep;

        public ShipBasePrediction(ShipSimulation Simulation, AIConstants AI)
        {
            this.Simulation = Simulation;
            this.AI = AI;

            Model = new ShipPredictionModel(Simulation);
            State = new PredictedShipState();
            SecondsPerPredictionStep = AI.PredictionLookaheadTime / AI.PredictionSteps;
            Update();
        }

        public void Update()
        {
            ShipInput Input = Simulation.Input;
            float Thrust = Input.ThrustAmount - Input.BrakeAmount;

            State.Initialize(Simulation);
            for (int S = 0; S < AI.PredictionSteps; ++S)
            {
                Model.Step(State, Input.TurnAmount, Thrust, Input.RollAmount, SecondsPerPredictionStep, Vector2.Zero);
            }
        }

        /// <summary>
        /// The location after the given number of steps, from the start up to the full prediction.
        /// </summary>
        public Vector3 GetLocation(int StepCount)
        {
            if (StepCount < 0)
            {
                return State.ListTrajectoryLocation[0];
            }

            if (StepCount > AI.PredictionSteps)
            {
                return State.ListTrajectoryLocation[AI.PredictionSteps];
            }

            return State.ListTrajectoryLocation[StepCount];
        }
    }
}
