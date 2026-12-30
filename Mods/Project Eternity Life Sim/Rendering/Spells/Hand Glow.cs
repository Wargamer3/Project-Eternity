using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The magic between the hands of a spell user that isn't casting: it holds a spell while the others react to it, or makes a gesture over a spell that already acts.
    public sealed class HandGlow
    {
        // What gathers in the hands lasts a second and two thirds: a new one starts before it fades.
        private const float RestartSeconds = 1.3f;

        private readonly PlayerCharacter Body;
        private readonly List<string> ListHandBoneName;
        private readonly List<LastingBurst> ListGlow;
        private Spell ShownSpell;
        // Null for a spell that isn't seen.
        private SpellLook Look;
        private bool FlashesByItself;
        private float SecondsUntilFlash;

        public HandGlow(PlayerCharacter Body)
        {
            this.Body = Body;
            ListHandBoneName = new List<string>();
            ListGlow = new List<LastingBurst>();
        }

        // Look: null for a spell that isn't seen.
        public void Start(List<string> ListHandBoneName, Spell ShownSpell, SpellLook Look)
        {
            Stop();
            this.ShownSpell = ShownSpell;
            this.Look = Look;
            FlashesByItself = false;
            if (Look == null)
            {
                return;
            }

            this.ListHandBoneName.AddRange(Body.Animation.GetHandNames(ListHandBoneName));
            foreach (string HandBoneName in this.ListHandBoneName)
            {
                ListGlow.Add(new LastingBurst(Look.GetAnimationName(ShownSpell, SpellLook.Moments.Gather), Look, Body, HandBoneName, RestartSeconds));
            }
        }

        // The gesture does what it does in so many seconds.
        public void FlashIn(float Seconds)
        {
            FlashesByItself = true;
            SecondsUntilFlash = Seconds;
        }

        public void Advance(float Seconds)
        {
            foreach (LastingBurst Glow in ListGlow)
            {
                Glow.Advance();
            }

            if (FlashesByItself)
            {
                SecondsUntilFlash -= Seconds;
                if (SecondsUntilFlash <= 0f)
                {
                    Flash();
                }
            }
        }

        // It goes off in the hands.
        public void Flash()
        {
            foreach (string HandBoneName in ListHandBoneName)
            {
                new BodyBurst(Look.GetAnimationName(ShownSpell, SpellLook.Moments.Cast), Body, HandBoneName, 1f);
            }

            Stop();
        }

        public void Stop()
        {
            FlashesByItself = false;
            foreach (LastingBurst Glow in ListGlow)
            {
                Glow.Stop();
            }

            ListGlow.Clear();
            ListHandBoneName.Clear();
        }
    }
}
