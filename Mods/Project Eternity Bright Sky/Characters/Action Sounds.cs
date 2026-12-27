using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What Dark Cloud 2's dungeon asks of its sound driver in a tick, kept as requests a player plays afterwards (or a test reads), and the loops
    /// CLoopSeMngr keeps: a loop asked for again before its keep time runs out keeps playing; it stops once it was not asked for that long.
    /// Positional sounds are heard from the microphone, which sndSetMicPos puts at the camera looking at its target.
    /// </summary>
    public class ActionSounds
    {
        /// <summary>
        /// The distances character sounds fade between (sndGetVolPan(160, 1200)).
        /// </summary>
        public const float Near = 160f;
        public const float Far = 1200f;

        /// <summary>
        /// The voice loops play on (SeLoopPlayStop's last argument, 13 everywhere in the dungeon).
        /// </summary>
        public const int LoopVoice = 13;

        private const float PanRate = 0.7f;
        private const float SideBoost = 0.4f;

        private class ActionSoundLoop
        {
            public string Bank;
            public int SoundNumber;
            public int Voice;
            public int KeepTicks;
            public int Count;
            public bool IsPositional;
            public Vector3 Position;
            public float Near;
            public float Far;
        }

        public readonly List<ActionSoundRequest> ListRequest;
        private readonly List<ActionSoundLoop> ListLoop;

        /// <summary>
        /// Every request since the last ClearLog, for tests.
        /// </summary>
        public readonly List<string> ListLog;
        public bool IsLogging;

        /// <summary>
        /// The microphone (sndSetMicPos): the camera and the way it looks.
        /// </summary>
        public Vector3 MicrophonePosition;
        public Vector3 MicrophoneDirection;

        /// <summary>
        /// The second player's microphone: a sound is heard by the nearer of the two.
        /// </summary>
        public bool HasSecondMicrophone;
        public Vector3 SecondMicrophonePosition;
        public Vector3 SecondMicrophoneDirection;

        public ActionSounds()
        {
            ListRequest = new List<ActionSoundRequest>();
            ListLoop = new List<ActionSoundLoop>();
            ListLog = new List<string>();
            IsLogging = false;
            MicrophonePosition = Vector3.Zero;
            MicrophoneDirection = Vector3.Forward;
            HasSecondMicrophone = false;
            SecondMicrophonePosition = Vector3.Zero;
            SecondMicrophoneDirection = Vector3.Forward;
        }

        /// <summary>
        /// sndSePlay: an entry of a bank at its full volume. An empty bank or a negative number plays nothing.
        /// </summary>
        public void Play(string Bank, int SoundNumber)
        {
            Play(Bank, SoundNumber, 0);
        }

        public void Play(string Bank, int SoundNumber, int Voice)
        {
            if (Bank == string.Empty || SoundNumber < 0)
            {
                return;
            }

            AddRequest(new ActionSoundRequest(ActionSoundRequest.RequestKinds.Play, Bank, SoundNumber, Voice));
        }

        /// <summary>
        /// sndSePlayVPf with sndGetVolPan's volume and pan of a position.
        /// </summary>
        public void Play(string Bank, int SoundNumber, Vector3 Position)
        {
            if (Bank == string.Empty || SoundNumber < 0)
            {
                return;
            }

            AddRequest(new ActionSoundRequest(ActionSoundRequest.RequestKinds.Play, Bank, SoundNumber, 0, Position, Near, Far));
        }

        /// <summary>
        /// sndSeStop.
        /// </summary>
        public void Stop(string Bank, int SoundNumber)
        {
            if (Bank == string.Empty || SoundNumber < 0)
            {
                return;
            }

            AddRequest(new ActionSoundRequest(ActionSoundRequest.RequestKinds.Stop, Bank, SoundNumber, 0));
        }

        /// <summary>
        /// CLoopSeMngr::SeLoopPlayStop: starts the loop on the next Step, or keeps the one playing for KeepTicks more ticks.
        /// </summary>
        public void KeepLoop(string Bank, int SoundNumber, int KeepTicks, int Voice)
        {
            KeepLoop(Bank, SoundNumber, KeepTicks, Voice, false, Vector3.Zero, 0f, 0f);
        }

        public void KeepLoop(string Bank, int SoundNumber, int KeepTicks, int Voice, Vector3 Position)
        {
            KeepLoop(Bank, SoundNumber, KeepTicks, Voice, true, Position, Near, Far);
        }

        /// <summary>
        /// The same with how near it is loudest and how far it is heard.
        /// </summary>
        public void KeepLoop(string Bank, int SoundNumber, int KeepTicks, int Voice, Vector3 Position, float NearDistance, float FarDistance)
        {
            KeepLoop(Bank, SoundNumber, KeepTicks, Voice, true, Position, NearDistance, FarDistance);
        }

        private void KeepLoop(string Bank, int SoundNumber, int KeepTicks, int Voice, bool IsPositional, Vector3 Position, float NearDistance, float FarDistance)
        {
            if (Bank == string.Empty || SoundNumber < 0)
            {
                return;
            }

            ActionSoundLoop ActiveLoop = null;
            bool IsFound = false;
            foreach (ActionSoundLoop KeptLoop in ListLoop)
            {
                if (KeptLoop.Bank == Bank && KeptLoop.SoundNumber == SoundNumber && KeptLoop.Voice == Voice)
                {
                    ActiveLoop = KeptLoop;
                    IsFound = true;
                    break;
                }
            }

            if (ActiveLoop == null)
            {
                ActiveLoop = new ActionSoundLoop();
                ActiveLoop.Bank = Bank;
                ActiveLoop.SoundNumber = SoundNumber;
                ActiveLoop.Voice = Voice;
                ListLoop.Add(ActiveLoop);
            }

            ActiveLoop.KeepTicks = KeepTicks;
            ActiveLoop.IsPositional = IsPositional;
            ActiveLoop.Position = Position;
            ActiveLoop.Near = NearDistance;
            ActiveLoop.Far = FarDistance;
            if (IsFound)
            {
                ActiveLoop.Count = 1;
            }
            else
            {
                ActiveLoop.Count = 0;
            }
        }

        /// <summary>
        /// CLoopSeMngr::Step, once a tick: new loops play, kept ones follow their position, and those not asked for in their keep time stop.
        /// </summary>
        public void Step()
        {
            for (int L = ListLoop.Count - 1; L >= 0; --L)
            {
                ActionSoundLoop ActiveLoop = ListLoop[L];
                if (ActiveLoop.Count == 0)
                {
                    if (ActiveLoop.IsPositional)
                    {
                        AddRequest(new ActionSoundRequest(ActionSoundRequest.RequestKinds.Play, ActiveLoop.Bank, ActiveLoop.SoundNumber, ActiveLoop.Voice,
                            ActiveLoop.Position, ActiveLoop.Near, ActiveLoop.Far));
                    }
                    else
                    {
                        AddRequest(new ActionSoundRequest(ActionSoundRequest.RequestKinds.Play, ActiveLoop.Bank, ActiveLoop.SoundNumber, ActiveLoop.Voice));
                    }
                }
                else if (ActiveLoop.IsPositional)
                {
                    AddRequest(new ActionSoundRequest(ActionSoundRequest.RequestKinds.Place, ActiveLoop.Bank, ActiveLoop.SoundNumber, ActiveLoop.Voice,
                        ActiveLoop.Position, ActiveLoop.Near, ActiveLoop.Far));
                }

                if (ActiveLoop.Count >= ActiveLoop.KeepTicks)
                {
                    AddRequest(new ActionSoundRequest(ActionSoundRequest.RequestKinds.Stop, ActiveLoop.Bank, ActiveLoop.SoundNumber, ActiveLoop.Voice));
                    ListLoop.RemoveAt(L);
                    continue;
                }

                ++ActiveLoop.Count;
            }
        }

        /// <summary>
        /// Forgets the loops (CLoopSeMngr::AllSeStop) and asks every playing sound to stop.
        /// </summary>
        public void Clear()
        {
            ListLoop.Clear();
            ListRequest.Clear();
        }

        public void ClearRequests()
        {
            ListRequest.Clear();
        }

        private void AddRequest(ActionSoundRequest NewRequest)
        {
            ListRequest.Add(NewRequest);
            if (IsLogging)
            {
                ListLog.Add(NewRequest.ToString());
            }
        }

        /// <summary>
        /// sndGetVolPan: full volume nearer than Near, none farther than Far, and a pan from the side the sound is on as the microphone looks,
        /// made louder the more it is to a side.
        /// </summary>
        public void GetVolumePan(Vector3 Position, float NearDistance, float FarDistance, out float Volume, out float Pan)
        {
            Vector3 HeardPosition = MicrophonePosition;
            Vector3 HeardDirection = MicrophoneDirection;
            float Distance = Vector3.Distance(Position, MicrophonePosition);
            if (HasSecondMicrophone && Vector3.Distance(Position, SecondMicrophonePosition) < Distance)
            {
                HeardPosition = SecondMicrophonePosition;
                HeardDirection = SecondMicrophoneDirection;
                Distance = Vector3.Distance(Position, SecondMicrophonePosition);
            }

            Volume = 1f - (Distance - NearDistance) / (FarDistance - NearDistance);
            if (Distance > FarDistance)
            {
                Volume = 0f;
            }

            if (Distance < NearDistance)
            {
                Volume = 1f;
            }

            Pan = 0f;
            Vector3 Direction = new Vector3(HeardDirection.X, 0f, HeardDirection.Z);
            Vector3 Toward = new Vector3(Position.X - HeardPosition.X, 0f, Position.Z - HeardPosition.Z);
            if (Direction.LengthSquared() <= 0f || Toward.LengthSquared() <= 0f)
            {
                return;
            }

            Direction.Normalize();
            Toward.Normalize();
            Vector3 Side = new Vector3(Direction.Z, 0f, -Direction.X);
            float Projection = -Vector3.Dot(Toward, Side);
            float Sign = Math.Sign(Projection);
            Projection = Math.Abs(Projection);
            Projection *= Projection;
            Projection *= Projection;
            Pan = PanRate * Sign * Projection;
            Volume *= 1f + SideBoost * Math.Abs(Pan);
        }
    }
}
