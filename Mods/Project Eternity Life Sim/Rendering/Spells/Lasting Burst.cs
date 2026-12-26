using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An effect that stays on a body for as long as its cause, as flames on one that burns: a new one starts before the last is over.
    public sealed class LastingBurst
    {
        // The effects made for it last twice as long, and swell then fade.
        public const float PeriodSeconds = 1f;
        // A flame on a body lights what is close to it.
        private const float LightMeters = 3.6f;
        private const float LightStrength = .5f;

        private readonly string AnimationName;
        // Whose light it gives. Null for an effect without one.
        private readonly SpellLook Look;
        private readonly PlayerCharacter Body;
        private readonly List<BodyBurst> ListBurst;
        // On the clock the effects play by.
        private float StartClock;

        public LastingBurst(string AnimationName, SpellLook Look, PlayerCharacter Body)
        {
            this.AnimationName = AnimationName;
            this.Look = Look;
            this.Body = Body;
            ListBurst = new List<BodyBurst>();
        }

        public void Advance()
        {
            if (ListBurst.Count == 0 || SkyDraw.CloudClock - StartClock >= PeriodSeconds)
            {
                StartClock = SkyDraw.CloudClock;
                Start();
            }

            foreach (BodyBurst ActiveBurst in ListBurst)
            {
                ActiveBurst.Follow();
            }
        }

        private void Start()
        {
            BodyBurst NewBurst = new BodyBurst(AnimationName, Body, BodyBurst.ChestBoneName, 1f);
            if (Look != null)
            {
                NewBurst.Shown.Light = Look.CreateLight(LightMeters * PracticeMath.UnitsPerMeter, LightStrength, Vector3.Zero, 0f);
            }

            ListBurst.Add(NewBurst);
            // The one before the last is over.
            if (ListBurst.Count > 2)
            {
                ListBurst.RemoveAt(0);
            }
        }
    }
}
