using System.Collections.Generic;
using ProjectEternity.Core.Sounds;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds of the scenery's particle systems, its own and the race's effects, as the original's emitter plays its RequiredModule's
    /// EmitterSoundCue (82579470 in the Xbox 360 executable): when an emitter with a sound starts or completes a loop, it plays the sound
    /// from an audio component of its own, unless that sound is still playing. The sound follows its system, in simulation space as the systems are,
    /// as the original's component follows the actor that owns the particles, and plays to its end once the system is gone.
    /// The sounds of the scenery's systems and of the race's effects are loaded with the race.
    /// </summary>
    public class RaceParticleSounds
    {
        private readonly RaceSounds Sounds;
        private readonly SceneryModel Scenery;
        private readonly List<RaceParticleEmitterSound> ListEmitterSound;
        private readonly Dictionary<SceneryParticleEmitterInstance, RaceParticleEmitterSound> DicEmitterSoundByEmitter;
        private int UpdateIndex;

        public RaceParticleSounds(RaceSounds Sounds, SceneryModel Scenery, RaceEffects Effects)
        {
            this.Sounds = Sounds;
            this.Scenery = Scenery;
            ListEmitterSound = new List<RaceParticleEmitterSound>();
            DicEmitterSoundByEmitter = new Dictionary<SceneryParticleEmitterInstance, RaceParticleEmitterSound>();
            LoadEmitterSounds(Scenery.ListParticleSystemTemplate);
            LoadEmitterSounds(Effects.GetListParticleSystemTemplate());
        }

        private void LoadEmitterSounds(List<SceneryParticleSystemTemplate> ListSystemTemplate)
        {
            foreach (SceneryParticleSystemTemplate SystemTemplate in ListSystemTemplate)
            {
                foreach (SceneryParticleEmitterTemplate EmitterTemplate in SystemTemplate.ListEmitter)
                {
                    if (EmitterTemplate.SoundFilePath.Length > 0)
                    {
                        Sounds.Device.LoadCue(EmitterTemplate.SoundFilePath);
                    }
                }
            }
        }

        public void Update()
        {
            ++UpdateIndex;
            foreach (SceneryParticleSystem SoundSystem in Scenery.ListParticleSystem)
            {
                foreach (SceneryParticleEmitterInstance SoundEmitter in SoundSystem.ListEmitterInstance)
                {
                    if (SoundEmitter.Template.SoundFilePath.Length > 0)
                    {
                        UpdateEmitterSound(GetEmitterSound(SoundEmitter), SoundSystem);
                    }
                }
            }

            for (int E = ListEmitterSound.Count - 1; E >= 0; --E)
            {
                if (ListEmitterSound[E].LastSeenUpdateIndex != UpdateIndex)
                {
                    DicEmitterSoundByEmitter.Remove(ListEmitterSound[E].SoundEmitter);
                    ListEmitterSound.RemoveAt(E);
                }
            }
        }

        private RaceParticleEmitterSound GetEmitterSound(SceneryParticleEmitterInstance SoundEmitter)
        {
            RaceParticleEmitterSound EmitterSound;
            if (!DicEmitterSoundByEmitter.TryGetValue(SoundEmitter, out EmitterSound))
            {
                EmitterSound = new RaceParticleEmitterSound(SoundEmitter);
                DicEmitterSoundByEmitter.Add(SoundEmitter, EmitterSound);
                ListEmitterSound.Add(EmitterSound);
            }

            EmitterSound.LastSeenUpdateIndex = UpdateIndex;
            return EmitterSound;
        }

        private void UpdateEmitterSound(RaceParticleEmitterSound EmitterSound, SceneryParticleSystem SoundSystem)
        {
            if (EmitterSound.SoundEmitter.SoundStartCount != EmitterSound.PlayedStartCount)
            {
                EmitterSound.PlayedStartCount = EmitterSound.SoundEmitter.SoundStartCount;
                if (EmitterSound.PlayingSound == null || EmitterSound.PlayingSound.IsDone())
                {
                    EmitterSound.PlayingSound = Sounds.Device.CreateSound(Sounds.Device.LoadCue(EmitterSound.SoundEmitter.Template.SoundFilePath));
                    EmitterSound.PlayingSound.HasOwner = true;
                    MoveSound(EmitterSound.PlayingSound, SoundSystem);
                    EmitterSound.PlayingSound.Play();
                    return;
                }
            }

            if (EmitterSound.PlayingSound != null && !EmitterSound.PlayingSound.IsDone())
            {
                MoveSound(EmitterSound.PlayingSound, SoundSystem);
            }
        }

        private static void MoveSound(SoundCuePlayback MovedSound, SceneryParticleSystem SoundSystem)
        {
            MovedSound.Location = SoundSystem.ComponentToWorld.Translation;
            MovedSound.Velocity = SoundSystem.ComponentVelocity;
        }
    }
}
