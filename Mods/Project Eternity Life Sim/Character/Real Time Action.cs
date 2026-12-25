using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The timing of a character's actions in real-time combat: when it may decide, the wind-up of a strike up to its impact, and the recovery after it.
    // Whoever runs the character applies its own rule at the impact, then calls FinishStrike.
    // An action that its own steps time, such as a move or a spell, goes from BeginAction to FinishAction instead.
    public sealed class CharacterRealTimeAction
    {
        public const double StrikeImpactFraction = 1d / 3d;
        public const double DecisionIntervalSeconds = 0.25d;
        // Used when the character has no strike animation.
        public const double FallbackWindupSeconds = 0.15d;
        public const double MinimumRecoverySeconds = 0.2d;
        // How long one action lasts at least when nothing longer, such as its animation or its movement, times it.
        public const double FallbackActionSeconds = 0.45d;

        private readonly PlayerCharacter Character;
        public double RecoveryRemaining;
        private PlayerCharacter PendingTarget;
        private bool WindingUp;
        private double WindupRemaining;
        private double RecoverySeconds;
        private double DecisionRemaining;
        private bool _StrikeAnimationPlaying;
        private bool ActionInProgress;
        private double ActionElapsedSeconds;
        private int StartingActions;

        public bool StrikeAnimationPlaying { get { return _StrikeAnimationPlaying; } }

        public CharacterRealTimeAction(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public bool IsFree()
        {
            return !WindingUp && RecoveryRemaining <= 0d && !ActionInProgress;
        }

        public bool IsWindingUp()
        {
            return WindingUp;
        }

        public PlayerCharacter GetPendingTarget()
        {
            return PendingTarget;
        }

        public double GetRecoverySeconds()
        {
            return RecoverySeconds;
        }

        // Starts the strike animation and times the impact and the recovery on its clip, or on TotalSeconds without one.
        // Target is null for a swing that hits whatever it reaches at the impact, as in the arena.
        public void BeginStrike(PlayerCharacter Target, double TotalSeconds)
        {
            double ClipSeconds = Character.Animation.BeginRealTimeStrikeAnimation();
            _StrikeAnimationPlaying = ClipSeconds > 0d;
            PendingTarget = Target;
            WindingUp = true;
            if (_StrikeAnimationPlaying)
            {
                WindupRemaining = ClipSeconds * StrikeImpactFraction;
                RecoverySeconds = ClipSeconds - WindupRemaining;
            }
            else
            {
                WindupRemaining = Math.Min(FallbackWindupSeconds, TotalSeconds);
                RecoverySeconds = Math.Max(MinimumRecoverySeconds, TotalSeconds - WindupRemaining);
            }
        }

        // Counts the wind-up down and returns true once the strike reaches its impact.
        public bool AdvanceWindup(double Seconds)
        {
            if (!WindingUp)
            {
                return false;
            }

            WindupRemaining -= Seconds;
            return WindupRemaining <= 0d;
        }

        // Ends the wind-up at its impact and returns the target it was aimed at.
        public PlayerCharacter EndWindup()
        {
            PlayerCharacter StruckTarget = PendingTarget;
            PendingTarget = null;
            WindingUp = false;
            return StruckTarget;
        }

        // Starts the recovery after the impact, less the time the last frame ran past it.
        public void FinishStrike()
        {
            RecoveryRemaining = Math.Max(0d, RecoverySeconds + WindupRemaining);
        }

        // Drops the strike before its impact; the character still recovers as if it had struck.
        public void CancelWindup()
        {
            PendingTarget = null;
            WindingUp = false;
            RecoveryRemaining = Math.Max(RecoveryRemaining, RecoverySeconds);
        }

        public void EndStrikeAnimation()
        {
            if (_StrikeAnimationPlaying)
            {
                _StrikeAnimationPlaying = false;
                Character.Animation.EndRealTimeActionAnimation();
            }
        }

        // The animation ends once the strike has landed and the character has recovered.
        public void EndFinishedStrikeAnimation()
        {
            if (_StrikeAnimationPlaying && IsFree())
            {
                EndStrikeAnimation();
            }
        }

        public void AdvanceRecovery(double Seconds)
        {
            RecoveryRemaining -= Seconds;
            if (RecoveryRemaining < 0d)
            {
                RecoveryRemaining = 0d;
            }
        }

        // How many actions the character has as it decides: those it uses set how long it recovers.
        public void NoteActions(int Actions)
        {
            StartingActions = Actions;
        }

        public int GetStartingActions()
        {
            return StartingActions;
        }

        public void BeginAction()
        {
            ActionInProgress = true;
            ActionElapsedSeconds = 0d;
        }

        public bool IsActing()
        {
            return ActionInProgress;
        }

        public void AdvanceAction(double Seconds)
        {
            if (ActionInProgress)
            {
                ActionElapsedSeconds += Seconds;
            }
        }

        // Ends the action; the character recovers for what is left of MinimumSeconds once it is over.
        public void FinishAction(double MinimumSeconds)
        {
            ActionInProgress = false;
            RecoveryRemaining = Math.Max(RecoveryRemaining, MinimumSeconds - ActionElapsedSeconds);
        }

        // Counts down to the next decision and returns true when one is due, starting the next interval.
        public bool AdvanceDecisionClock(double Seconds)
        {
            DecisionRemaining -= Seconds;
            if (DecisionRemaining > 0d)
            {
                return false;
            }

            DecisionRemaining = DecisionIntervalSeconds;
            return true;
        }
    }
}
