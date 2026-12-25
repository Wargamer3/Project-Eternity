using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI does with a sequence of two basic movements: it stands up, then Strides to where it would fight. A player chooses them in the panel of the sequence.
    public sealed class StandAndStrideManeuver : EncounterManeuver
    {
        private readonly string CapabilityName;
        private readonly string CapabilityPath;
        private readonly bool OncePerRound;

        public StandAndStrideManeuver(string CapabilityName, string CapabilityPath, bool OncePerRound)
            : base(false, false, true, false, ManeuverMotion.StandUp)
        {
            this.CapabilityName = CapabilityName;
            this.CapabilityPath = CapabilityPath;
            this.OncePerRound = OncePerRound;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return Character.Combat.Prone && !Character.Combat.Grabbed && !Character.Combat.HasFlag(ConditionRules.CannotStandFlag)
                && !(OncePerRound && Character.Combat.HasSpentOncePerRound(CapabilityPath, Character.Combat.CombatEncounter.Fight.Round));
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return false;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            if (OncePerRound)
            {
                Character.Combat.SpendOncePerRound(CapabilityPath, Fight.Round);
            }

            Character.Combat.Prone = false;
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction(CapabilityName).AddText(" to stand and Stride."));
            GrantedMoveRules StrideRules = new GrantedMoveRules();
            StrideRules.AllowedMoves = GrantedMoveRules.Moves.Stride;
            StrideRules.Distance = GrantedMoveRules.Distances.Speed;
            List<GrantedMove> ListMove = new List<GrantedMove>();
            ListMove.Add(new GrantedMove(Character, null, CapabilityName, StrideRules));
            Fight.StartSequence(new EncounterGrantedMoves(Character.Combat.CombatEncounter, ListMove), Character);
        }
    }
}
