using System;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // When a blow of a chain starts, lands and gives way to the next one, in seconds of an action fight.
    public sealed class ScheduledBlow
    {
        public readonly ChainedBlow Blow;
        // What the body does for it.
        public readonly GestureMotion Motion;
        public readonly double FirstSecond;
        public readonly double ContactSecond;
        public readonly double LastSecond;
        private readonly float ClipStartSeconds;
        private readonly float Speed;

        // IsLast: the body recovers in full, as no other blow follows.
        public ScheduledBlow(ChainedBlow Blow, GestureMotion Motion, float Speed, double FirstSecond, bool IsLast)
        {
            this.Blow = Blow;
            this.Motion = Motion;
            this.Speed = Speed;
            this.FirstSecond = FirstSecond;
            ClipStartSeconds = Math.Min(Blow.StartSeconds, Motion.ContactSeconds * ActionFighter.LatestStartShare);
            ContactSecond = FirstSecond + (Motion.ContactSeconds - ClipStartSeconds) / Speed;
            double RecoverySeconds = Blow.RecoverySeconds;
            if (!IsLast)
            {
                RecoverySeconds *= ActionFighter.ChainedRecoveryShare;
            }

            LastSecond = ContactSecond + RecoverySeconds;
        }

        // Where its animation is at a second of the chain.
        public double GetClipSeconds(double ChainSecond)
        {
            return ClipStartSeconds + (Math.Clamp(ChainSecond, FirstSecond, LastSecond) - FirstSecond) * Speed;
        }
    }
}
