using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world's ambience: the rain at the listener and the sounds of nearby furniture. NavMapGameManager updates it once per
    // frame after the panels, in play and in the world editor, and releases it when the screen unloads.
    public class AmbienceAudio
    {
        public readonly ListenerShelter Shelter;
        // Fades every sound of the place out, for a view that is not where the listener stands.
        public bool Silent;
        readonly AmbienceSoundCache SoundCache;
        readonly RainAmbience Rain;
        readonly SoundEmitterAmbience Emitters;
        // The world the playing sounds belong to. Loading another world stops them.
        WorldSlot HeardWorld;

        public AmbienceAudio()
        {
            Shelter = new ListenerShelter();
            SoundCache = new AmbienceSoundCache();
            Rain = new RainAmbience();
            Emitters = new SoundEmitterAmbience();
        }

        public void Update(NavMapGameManager World, IList<PlayerOverseer> ListLocalPlayer, float Seconds)
        {
            if (GameScreen.FMODSystem == null || !SoundSystem.AudioFound)
            {
                return;
            }

            if (WorldStream.Slot != HeardWorld)
            {
                Stop();
                HeardWorld = WorldStream.Slot;
            }

            Vector3 ListenerPosition;
            if (!AmbienceListener.GetListenerPosition(ListLocalPlayer, out ListenerPosition) || Silent)
            {
                Rain.Advance(SoundCache, 0f, Shelter.GetOpenness(), Seconds);
                Emitters.Advance(SoundCache, null, ListenerPosition, Shelter.IsSheltered(), Seconds);
                return;
            }

            Shelter.Advance(ListenerPosition, Seconds);
            float RainStrength = Climate.RainOf(Forecast.Look(World, ListenerPosition.X, ListenerPosition.Z));
            Rain.Advance(SoundCache, RainStrength, Shelter.GetOpenness(), Seconds);
            Emitters.Advance(SoundCache, World.AllChunks, ListenerPosition, Shelter.IsSheltered(), Seconds);
        }

        public void Stop()
        {
            Rain.Stop(SoundCache);
            Emitters.Stop(SoundCache);
            Shelter.Reset();
        }

        public void Release()
        {
            Stop();
            SoundCache.Release();
            HeardWorld = null;
        }
    }
}
