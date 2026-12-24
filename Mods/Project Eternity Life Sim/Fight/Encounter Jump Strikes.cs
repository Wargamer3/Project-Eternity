using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The Strikes a creature makes at one point of a jump that gives several: it stays there while it chooses each foe, until it declines, no foe is within reach or no Strike
    /// is left. The jump goes on afterward.
    /// </summary>
    public sealed class EncounterJumpStrikes : EncounterSequence
    {
        private readonly EncounterJumpStep JumpStep;
        private readonly Skirmish Fight;
        // In the frame of the jump.
        private readonly Vector3 HeldPoint;
        private SpellTargetChoice FoeChoice;
        private EncounterStrike ActiveStrike;

        public EncounterJumpStrikes(EncounterJumpStep JumpStep, Skirmish Fight, Vector3 HeldPoint)
        {
            this.JumpStep = JumpStep;
            this.Fight = Fight;
            this.HeldPoint = HeldPoint;
        }

        public override void PlayStages()
        {
            JumpStep.HoldBody(HeldPoint);
            while (!IsComplete)
            {
                if (ActiveStrike != null)
                {
                    if (!ActiveStrike.IsComplete)
                    {
                        return;
                    }

                    ActiveStrike = null;
                    FoeChoice = null;
                }

                if (FoeChoice == null)
                {
                    FoeChoice = JumpStep.AskNextStrike();
                }

                if (FoeChoice == null)
                {
                    IsComplete = true;
                }
                else if (!FoeChoice.Answered)
                {
                    return;
                }
                else
                {
                    StartChosenStrike();
                }
            }
        }

        private void StartChosenStrike()
        {
            if (FoeChoice.ChosenTarget != null)
            {
                ActiveStrike = JumpStep.StartNextStrike(FoeChoice.ChosenTarget);
            }

            IsComplete = ActiveStrike == null;
        }
    }
}
