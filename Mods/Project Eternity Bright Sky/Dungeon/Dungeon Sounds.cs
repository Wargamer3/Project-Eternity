using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sound effects the dungeon asks for, kept in order until the screen plays them once its tick is over. Toan, the monsters and the screen
    /// all ask here. A sound kept alive (SndSeSeqPlayStop) starts on the next step and stops a number of steps after it was last asked for,
    /// in one of 32 slots; a sound asked for later waits its ticks the same way. The camera hears the positional sounds (SndGetVolPan).
    /// </summary>
    public class DungeonSounds
    {
        public const float DefaultNear = 20f;
        public const float DefaultFar = 500f;
        public const int KeptSoundCount = 32;

        private const int FreeSlot = -1;
        private const float PanRate = 0.7f;
        private const float CenterVolume = 0.7f;
        private const float SideVolume = 0.3f;
        private const float VolumeBoost = 1.4f;

        public readonly List<DungeonSoundRequest> ListRequest;

        private readonly int[] ArrayKeptNumber;
        private readonly int[] ArrayKeptVoice;
        private readonly int[] ArrayKeptLength;
        private readonly int[] ArrayKeptStep;
        private readonly int[] ArrayKeptVoiceSet;

        /// <summary>
        /// The voice of the character that makes the next sounds.
        /// </summary>
        public int VoiceSet;

        public DungeonSounds()
        {
            ListRequest = new List<DungeonSoundRequest>();
            ArrayKeptNumber = new int[KeptSoundCount];
            ArrayKeptVoice = new int[KeptSoundCount];
            ArrayKeptLength = new int[KeptSoundCount];
            ArrayKeptStep = new int[KeptSoundCount];
            ArrayKeptVoiceSet = new int[KeptSoundCount];
            VoiceSet = 0;

            for (int K = 0; K < KeptSoundCount; ++K)
            {
                ArrayKeptNumber[K] = FreeSlot;
            }
        }

        private void AddRequest(DungeonSoundRequest NewRequest)
        {
            NewRequest.VoiceSet = VoiceSet;
            ListRequest.Add(NewRequest);
        }

        /// <summary>
        /// SndSePlay(number, -1, 0): the sound at its default volume, in the middle.
        /// </summary>
        public void Play(int SoundNumber)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.Play, SoundNumber, 0));
        }

        /// <summary>
        /// The sound as heard from the camera, fading out from Near to Far (SndSePlay with a position).
        /// </summary>
        public void PlayAt(int SoundNumber, Vector3 Position, float Near, float Far)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.Play, SoundNumber, 0, Position, Near, Far));
        }

        /// <summary>
        /// SndSePlay(number, 0, 0): the sound starts at volume 0, for a loop whose volume is set later.
        /// </summary>
        public void PlaySilent(int SoundNumber)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.PlaySilent, SoundNumber, 0));
        }

        /// <summary>
        /// SndSPSePlay(number, -1): a special sound, from sound/special/spN.snd.
        /// </summary>
        public void PlaySpecial(int SpecialNumber)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.PlaySpecial, SpecialNumber, 0));
        }

        /// <summary>
        /// SndSPSeStop: the special sound stops.
        /// </summary>
        public void StopSpecial(int SpecialNumber)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.StopSpecial, SpecialNumber, 0));
        }

        /// <summary>
        /// SndSetSPSeVolf and SndSetSPSePanf from a position: the playing special sound takes the volume and pan the camera hears it with.
        /// </summary>
        public void PlaceSpecial(int SpecialNumber, Vector3 Position, float Near, float Far)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.PlaceSpecial, SpecialNumber, 0, Position, Near, Far));
        }

        /// <summary>
        /// SndSeStop: the instance stops.
        /// </summary>
        public void Stop(int SoundNumber, int Voice)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.Stop, SoundNumber, Voice));
        }

        /// <summary>
        /// SndSetSeVolf and SndSetSePanf from a position: the playing instance takes the volume and pan the camera hears it with.
        /// </summary>
        public void Place(int SoundNumber, int Voice, Vector3 Position, float Near, float Far)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.Place, SoundNumber, Voice, Position, Near, Far));
        }

        /// <summary>
        /// A town's sound source (EdPlaySoundSrc): the instance starts silent when it is not playing, then takes the volume and pan given.
        /// </summary>
        public void Mix(int SoundNumber, int Voice, float Volume, float Pan)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.Mix, SoundNumber, Voice, Volume, Pan));
        }

        /// <summary>
        /// SndSetSeVol(number, 0, voice): the playing instance goes on at volume 0.
        /// </summary>
        public void Silence(int SoundNumber, int Voice)
        {
            AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.Silence, SoundNumber, Voice));
        }

        /// <summary>
        /// SndSeSeqPlayStop: a sound asked for again keeps its slot and goes on; a new one takes a free slot and starts on the next step.
        /// Either way it stops Length steps after this. With no slot free, nothing happens.
        /// </summary>
        public void KeepAlive(int SoundNumber, int Length, int Voice)
        {
            int Slot = FreeSlot;
            for (int K = 0; K < KeptSoundCount; ++K)
            {
                if (ArrayKeptNumber[K] == SoundNumber && ArrayKeptVoice[K] == Voice)
                {
                    ArrayKeptStep[K] = 1;
                    ArrayKeptLength[K] = Length;
                    return;
                }

                if (Slot == FreeSlot && ArrayKeptNumber[K] == FreeSlot)
                {
                    Slot = K;
                }
            }

            if (Slot == FreeSlot)
            {
                return;
            }

            ArrayKeptNumber[Slot] = SoundNumber;
            ArrayKeptVoice[Slot] = Voice;
            ArrayKeptLength[Slot] = Length;
            ArrayKeptStep[Slot] = 0;
            ArrayKeptVoiceSet[Slot] = VoiceSet;
        }

        /// <summary>
        /// True while the instance holds a slot of the sounds kept alive.
        /// </summary>
        public bool IsKeptAlive(int SoundNumber, int Voice)
        {
            for (int K = 0; K < KeptSoundCount; ++K)
            {
                if (ArrayKeptNumber[K] == SoundNumber && ArrayKeptVoice[K] == Voice)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// SndSeSeqStep, once a tick: a kept sound on its first step plays, and one past its length stops and frees its slot.
        /// </summary>
        public void Step()
        {
            int CurrentVoiceSet = VoiceSet;
            for (int K = 0; K < KeptSoundCount; ++K)
            {
                if (ArrayKeptNumber[K] == FreeSlot)
                {
                    continue;
                }

                if (ArrayKeptStep[K] == 0)
                {
                    VoiceSet = ArrayKeptVoiceSet[K];
                    AddRequest(new DungeonSoundRequest(DungeonSoundRequest.RequestKinds.Play, ArrayKeptNumber[K], ArrayKeptVoice[K]));
                    VoiceSet = CurrentVoiceSet;
                }

                if (ArrayKeptStep[K] >= ArrayKeptLength[K])
                {
                    Stop(ArrayKeptNumber[K], ArrayKeptVoice[K]);
                    ArrayKeptNumber[K] = FreeSlot;
                    continue;
                }

                ++ArrayKeptStep[K];
            }
        }

        /// <summary>
        /// Forgets the requests once they are played.
        /// </summary>
        public void ClearRequests()
        {
            ListRequest.Clear();
        }

        /// <summary>
        /// Everything stops: the requests and kept sounds are forgotten (SndStopAllSe when a floor's sounds load).
        /// </summary>
        public void Reset()
        {
            ListRequest.Clear();

            for (int K = 0; K < KeptSoundCount; ++K)
            {
                ArrayKeptNumber[K] = FreeSlot;
            }
        }

        /// <summary>
        /// SndGetVolPan: how loud and where the camera hears a sound. Full up to Near, fading to nothing at Far, by the straight distance.
        /// Pan is the sound's side seen from above, from -1 on the camera's left to 1 on its right, to the fourth power and scaled by 0.7,
        /// so a sound barely pans unless it is beside the camera. The volume is raised for a sound on the side: by 0.7 plus 0.3 of the pan,
        /// times 1.4, so it can pass 1.
        /// </summary>
        public static void GetVolumePan(Vector3 Position, Vector3 CameraPosition, Vector3 CameraRight, float Near, float Far, out float Volume, out float Pan)
        {
            float Distance = Vector3.Distance(Position, CameraPosition);
            float Level = 1f - (Distance - Near) / (Far - Near);
            if (Distance > Far)
            {
                Level = 0f;
            }

            if (Distance < Near)
            {
                Level = 1f;
            }

            float Side = 0f;
            Vector3 Toward = new Vector3(Position.X - CameraPosition.X, 0f, Position.Z - CameraPosition.Z);
            Vector3 FlatRight = new Vector3(CameraRight.X, 0f, CameraRight.Z);
            if (Toward.LengthSquared() > 0f && FlatRight.LengthSquared() > 0f)
            {
                Toward.Normalize();
                FlatRight.Normalize();
                Side = Vector3.Dot(Toward, FlatRight);
            }

            Pan = PanRate * Math.Sign(Side) * Side * Side * Side * Side;
            Volume = Level * (CenterVolume + SideVolume * Math.Abs(Pan)) * VolumeBoost;
        }
    }
}
