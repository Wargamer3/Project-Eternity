using System;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The timing of a character's actions in real-time combat: when it may decide, the wind-up of a strike up to its impact, and the recovery after it.
    // The body follows this timing. RealTimeCombat counts the recovery of everyone.
    // Whoever runs the character applies its own rule at the impact, then calls FinishStrike.
    public sealed class CharacterRealTimeAction
    {
        // The part of a strike that goes by before its impact.
        public const double StrikeImpactFraction = .5d;
        public const double DecisionIntervalSeconds = 0.25d;
        public const double MinimumRecoverySeconds = 0.2d;

        private readonly PlayerCharacter Character;
        private readonly TimedBlowMotion Blow;
        // The character strikes this way, as in the arena, rather than by the rules of an encounter.
        private bool StrikesInRealTime;
        public double RecoveryRemaining;
        private bool WindingUp;
        private double WindupRemaining;
        private double RecoverySeconds;
        private double DecisionRemaining;

        public CharacterRealTimeAction(PlayerCharacter Character)
        {
            this.Character = Character;
            Blow = new TimedBlowMotion(Character);
        }

        public bool IsFree()
        {
            return !WindingUp && RecoveryRemaining <= 0d;
        }

        public bool IsWindingUp()
        {
            return WindingUp;
        }

        // StrikesInRealTime: false for a character that leaves the arena.
        public void TakePart(bool StrikesInRealTime)
        {
            this.StrikesInRealTime = StrikesInRealTime;
        }

        // The body, or the weapon in its hands, is new.
        public void PrepareClips(GltfModel Body)
        {
            if (StrikesInRealTime)
            {
                Blow.PrepareClip(Body);
            }
        }

        // True while the body still makes the blow it began.
        public bool IsMakingBlow()
        {
            return Blow.IsPlaying();
        }

        // False for a body that strikes as it walks or runs: its legs have their own steps.
        public bool BlowOwnsBody()
        {
            return Blow.OwnsBody();
        }

        // Starts a strike that takes TotalSeconds and hits whatever it reaches at its impact.
        public void BeginStrike(double TotalSeconds)
        {
            WindingUp = true;
            WindupRemaining = TotalSeconds * StrikeImpactFraction;
            RecoverySeconds = TotalSeconds - WindupRemaining;
            Blow.Begin(WindupRemaining);
        }

        // Counts the wind-up down and returns true once the strike reaches its impact.
        public bool AdvanceWindup(double Seconds)
        {
            if (!WindingUp)
            {
                return false;
            }

            WindupRemaining -= Seconds;
            Blow.Advance(Seconds);
            return WindupRemaining <= 0d;
        }

        // The impact: the recovery starts, less the time the last frame ran past it.
        public void FinishStrike()
        {
            WindingUp = false;
            RecoveryRemaining = Math.Max(0d, RecoverySeconds + WindupRemaining);
        }

        // The body can't go on with its strike. One dropped before its impact is recovered from as if it had landed.
        public void DropStrike()
        {
            if (WindingUp)
            {
                WindingUp = false;
                RecoveryRemaining = RecoverySeconds;
            }

            Blow.Stop();
        }

        public void AdvanceRecovery(double Seconds)
        {
            RecoveryRemaining = Math.Max(0d, RecoveryRemaining - Seconds);
            if (!WindingUp)
            {
                Blow.Advance(Seconds);
            }
        }

        // The legs take the body back once it moves and can strike again, before the end of its last blow.
        public void MoveOn()
        {
            if (IsFree())
            {
                Blow.Stop();
            }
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
