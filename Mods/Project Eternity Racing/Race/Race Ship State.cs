using System.IO;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a replay needs of a ship at a frame besides where it is: the thrust its thrusters show, its damage, the glow of its paint, how built it is,
    /// whether its engine runs, whether it is a vampire, and how far it is in the race, for the standings the replay shows.
    /// </summary>
    public class RaceShipState
    {
        private const byte EngineOffFlag = 1;
        private const byte VampireFlag = 2;
        private const byte FinishedFlag = 4;

        public readonly float ThrustAmount;
        public readonly ShipDamage.DamageStates DamageState;
        public readonly ShipEffectLayer.Layers EffectLayer;
        public readonly float EffectFade;
        public readonly float EffectAnimation;
        public readonly float BuildProgress;
        public readonly bool IsEngineOff;
        public readonly bool IsVampire;
        public readonly bool IsFinished;
        public readonly int LapsCompleted;
        /// <summary>
        /// Distance left to the end of the race along the track, in simulation units, the standings' order.
        /// </summary>
        public readonly float RaceDistanceLeft;

        public RaceShipState(RaceProgress ShipProgress)
        {
            Vehicule RecordedShip = ShipProgress.Ship;
            ShipSimulation RecordedSimulation = RecordedShip.Simulation;

            ThrustAmount = RecordedSimulation.Input.ThrustAmount;
            DamageState = RecordedSimulation.Damage.State;
            EffectLayer = RecordedSimulation.EffectLayer.ShownLayer;
            EffectFade = RecordedSimulation.EffectLayer.Fade;
            EffectAnimation = RecordedSimulation.EffectLayer.Animation;
            BuildProgress = RecordedShip.BuildProgress;
            IsEngineOff = RecordedSimulation.IsDisabled || RecordedSimulation.IsTumbling() || RecordedSimulation.IsBeingReset;
            IsVampire = RecordedShip.IsVampire;
            IsFinished = ShipProgress.IsFinished;
            LapsCompleted = ShipProgress.LapsCompleted;
            RaceDistanceLeft = ShipProgress.RaceDistanceLeft;
        }

        public RaceShipState(BinaryReader BR)
        {
            ThrustAmount = BR.ReadSingle();
            DamageState = (ShipDamage.DamageStates)BR.ReadByte();
            EffectLayer = (ShipEffectLayer.Layers)BR.ReadByte();
            EffectFade = BR.ReadSingle();
            EffectAnimation = BR.ReadSingle();
            BuildProgress = BR.ReadSingle();
            byte Flags = BR.ReadByte();
            IsEngineOff = (Flags & EngineOffFlag) != 0;
            IsVampire = (Flags & VampireFlag) != 0;
            IsFinished = (Flags & FinishedFlag) != 0;
            LapsCompleted = BR.ReadInt16();
            RaceDistanceLeft = BR.ReadSingle();
        }

        public void Write(BinaryWriter BW)
        {
            byte Flags = 0;
            if (IsEngineOff)
            {
                Flags |= EngineOffFlag;
            }

            if (IsVampire)
            {
                Flags |= VampireFlag;
            }

            if (IsFinished)
            {
                Flags |= FinishedFlag;
            }

            BW.Write(ThrustAmount);
            BW.Write((byte)DamageState);
            BW.Write((byte)EffectLayer);
            BW.Write(EffectFade);
            BW.Write(EffectAnimation);
            BW.Write(BuildProgress);
            BW.Write(Flags);
            BW.Write((short)LapsCompleted);
            BW.Write(RaceDistanceLeft);
        }

        /// <summary>
        /// The input the ship's thrusters read, set each update after the ship's input is cleared.
        /// </summary>
        public void ApplyInput(Vehicule ReplayShip)
        {
            ReplayShip.Simulation.Input.ThrustAmount = ThrustAmount;
        }

        /// <summary>
        /// Shows the ship as it was: its damage, paint glow, build, engine and vampire paint.
        /// </summary>
        public void ApplyState(Vehicule ReplayShip)
        {
            ReplayShip.Simulation.Damage.State = DamageState;
            ReplayShip.Simulation.EffectLayer.SetReplayed(EffectLayer, EffectFade, EffectAnimation);
            ReplayShip.Simulation.IsDisabled = IsEngineOff;
            ReplayShip.BuildProgress = BuildProgress;
            ReplayShip.IsVampire = IsVampire;
        }
    }
}
