using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world's ambience: the rain at the listener, the sounds of nearby furniture and those of a dungeon or of its open floors. NavMapGameManager updates it once per
    // frame after the panels, in play and in the world editor, and releases it when the screen unloads.
    public class AmbienceAudio
    {
        public readonly ListenerShelter Shelter;
        // Fades every sound of the place out, for a view that is not where the listener stands.
        public bool Silent;
        readonly AmbienceSoundCache SoundCache;
        readonly RainAmbience Rain;
        readonly SoundEmitterAmbience Emitters;
        readonly DungeonAmbience Dungeon;
        readonly OpenAirAmbience OpenAir;
        // The echo of the place the listener is in.
        SoundSystem.EchoRooms Echo;
        // The world the playing sounds belong to. Loading another world stops them.
        WorldSlot HeardWorld;

        public AmbienceAudio()
        {
            Shelter = new ListenerShelter();
            SoundCache = new AmbienceSoundCache();
            Rain = new RainAmbience();
            Emitters = new SoundEmitterAmbience();
            Dungeon = new DungeonAmbience();
            OpenAir = new OpenAirAmbience();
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

            SoundSurroundings Around = WorldSounds.GetSurroundings();
            Vector3 ListenerPosition;
            bool IsListening = AmbienceListener.GetListenerPosition(ListLocalPlayer, out ListenerPosition) && !Silent;
            if (IsListening)
            {
                Around.Look(ListenerPosition);
            }
            else
            {
                Around.LookAway();
            }

            SetEcho(Around);
            WorldSounds.Advance(Seconds);
            Dungeon.Advance(SoundCache, Around, Seconds);
            if (!IsListening)
            {
                Rain.Advance(SoundCache, 0f, Shelter.GetOpenness(), Seconds);
                OpenAir.Advance(SoundCache, Around, World.Clock.Hour, 0f, Seconds);
                Emitters.Advance(SoundCache, null, ListenerPosition, Shelter.IsSheltered(), Around, Seconds);
                return;
            }

            Shelter.Advance(ListenerPosition, Around.GetDungeon() != null, Seconds);
            float RainStrength = Climate.RainOf(Forecast.Look(World, ListenerPosition.X, ListenerPosition.Z));
            Rain.Advance(SoundCache, RainStrength, Shelter.GetOpenness(), Seconds);
            OpenAir.Advance(SoundCache, Around, World.Clock.Hour, RainStrength, Seconds);
            Emitters.Advance(SoundCache, World.AllChunks, ListenerPosition, Shelter.IsSheltered(), Around, Seconds);
        }

        void SetEcho(SoundSurroundings Around)
        {
            SoundSystem.EchoRooms NewEcho = SoundSystem.EchoRooms.None;
            if (Around.Theme != null)
            {
                NewEcho = Around.Theme.Echo;
            }

            if (NewEcho != Echo)
            {
                Echo = NewEcho;
                GameScreen.FMODSystem.SetRoom(Echo);
            }
        }

        public void Stop()
        {
            WorldSounds.Stop();
            Rain.Stop(SoundCache);
            Emitters.Stop(SoundCache);
            Dungeon.Stop(SoundCache);
            OpenAir.Stop(SoundCache);
            WorldSounds.GetSurroundings().LookAway();
            SetEcho(WorldSounds.GetSurroundings());
            Shelter.Reset();
        }

        public void Release()
        {
            Stop();
            WorldSounds.Release();
            SoundCache.Release();
            HeardWorld = null;
        }
    }
}
