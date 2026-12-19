using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town map's placed sounds (EdSetSoundSrcVol, EdPlaySoundSrc): the sound records of its parts (kind 21), heard from a point or along a
    /// line, and its large and small fires (kinds 3 and 12), all one crackle (54) full up to 20 and gone at 150. Each frame a sound heard from
    /// several places plays once, at their volumes added (at most full) and their pans averaged by volume; at most four sounds at once. A
    /// sound out of reach stops.
    /// </summary>
    public class DungeonTownSoundSources
    {
        public const int MaximumSoundCount = 4;
        public const int MaximumPlaceCount = 16;
        public const int FireSound = 54;
        public const float FireNear = 20f;
        public const float FireFar = 150f;

        /// <summary>
        /// EdSetSoundSrcVol's river parts: each river cell (not a bridge) within 300 of the camera is a place of sound 52, full up to 100.
        /// </summary>
        public const int RiverSound = 52;
        public const float RiverNear = 100f;
        public const float RiverFar = 300f;

        /// <summary>
        /// The river cells heard this frame, which the screen sets before Step since rivers come and go with the georama.
        /// </summary>
        public readonly List<Vector3> ListRiverPlace;
        private const float LineFlag = 1f;
        private const int SourceVoice = 0;

        private readonly List<DungeonSceneFunction> ListSource;
        private readonly List<Matrix> ListSourceWorld;
        private readonly List<int> ListPlayingSound;
        private readonly int[] ArraySound;
        private readonly int[] ArrayPlaceCount;
        private readonly float[,] ArrayVolume;
        private readonly float[,] ArrayPan;

        public DungeonTownSoundSources()
        {
            ListSource = new List<DungeonSceneFunction>();
            ListSourceWorld = new List<Matrix>();
            ListPlayingSound = new List<int>();
            ListRiverPlace = new List<Vector3>();
            ArraySound = new int[MaximumSoundCount];
            ArrayPlaceCount = new int[MaximumSoundCount];
            ArrayVolume = new float[MaximumSoundCount, MaximumPlaceCount];
            ArrayPan = new float[MaximumSoundCount, MaximumPlaceCount];
        }

        public int SourceCount
        {
            get
            {
                return ListSource.Count;
            }
        }

        public static bool IsSoundSource(DungeonSceneFunction Function)
        {
            return Function.Kind == DungeonSceneFunction.SoundKind || Function.Kind == DungeonSceneFunction.FireLargeKind
                || Function.Kind == DungeonSceneFunction.FireSmallKind;
        }

        /// <summary>
        /// A record of a part placed at PartWorld.
        /// </summary>
        public bool AddSource(DungeonSceneFunction Function, Matrix PartWorld)
        {
            if (!IsSoundSource(Function))
            {
                return false;
            }

            ListSource.Add(Function);
            ListSourceWorld.Add(PartWorld);
            return true;
        }

        /// <summary>
        /// The record of a part taken away from PartWorld, such as a georama part picked up.
        /// </summary>
        public void RemoveSource(DungeonSceneFunction Function, Matrix PartWorld)
        {
            for (int S = 0; S < ListSource.Count; ++S)
            {
                if (ListSource[S] == Function && ListSourceWorld[S] == PartWorld)
                {
                    ListSource.RemoveAt(S);
                    ListSourceWorld.RemoveAt(S);
                    return;
                }
            }
        }

        /// <summary>
        /// GetDistLine: how far Point is from the segment, and its nearest point on it (an end when the projection falls outside).
        /// </summary>
        public static float GetLineDistance(Vector3 Point, Vector3 From, Vector3 To, out Vector3 Nearest)
        {
            Vector3 Line = To - From;
            float LengthSquared = Line.LengthSquared();
            float Fraction = -1f;
            if (LengthSquared > 0f)
            {
                Fraction = Vector3.Dot(Point - From, Line) / LengthSquared;
            }

            if (Fraction < 0f || Fraction > 1f)
            {
                float FromDistance = Vector3.Distance(Point, From);
                float ToDistance = Vector3.Distance(Point, To);
                if (FromDistance < ToDistance)
                {
                    Nearest = From;
                    return FromDistance;
                }

                Nearest = To;
                return ToDistance;
            }

            Nearest = From + Line * Fraction;
            return Vector3.Distance(Point, Nearest);
        }

        /// <summary>
        /// One frame: what the camera hears of each source on at this clock, mixed into Sounds.
        /// </summary>
        public void Step(DungeonSounds Sounds, float Clock, Vector3 CameraPosition, Vector3 CameraRight)
        {
            for (int S = 0; S < MaximumSoundCount; ++S)
            {
                ArraySound[S] = -1;
                ArrayPlaceCount[S] = 0;
            }

            for (int I = 0; I < ListSource.Count; ++I)
            {
                DungeonSceneFunction ActiveSource = ListSource[I];
                if (!ActiveSource.IsOn(Clock))
                {
                    continue;
                }

                Vector3 From = Vector3.Transform(ActiveSource.Position, ListSourceWorld[I]);
                float Distance = Vector3.Distance(CameraPosition, From);
                if (ActiveSource.Parameters.W == LineFlag)
                {
                    Vector3 To = Vector3.Transform(new Vector3(ActiveSource.Parameters.X, ActiveSource.Parameters.Y, ActiveSource.Parameters.Z),
                        ListSourceWorld[I]);
                    Vector3 Nearest;
                    Distance = GetLineDistance(CameraPosition, From, To, out Nearest);
                    From = Nearest;
                }

                int SoundNumber = (int)ActiveSource.Values.X;
                float Near = ActiveSource.Values.Y;
                float Far = ActiveSource.Values.Z;
                if (ActiveSource.Kind != DungeonSceneFunction.SoundKind)
                {
                    SoundNumber = FireSound;
                    Near = FireNear;
                    Far = FireFar;
                }

                if (Distance > Far)
                {
                    continue;
                }

                int Slot = GetSlot(SoundNumber);
                if (Slot < 0)
                {
                    continue;
                }

                float Volume;
                float Pan;
                DungeonSounds.GetVolumePan(From, CameraPosition, CameraRight, Near, Far, out Volume, out Pan);
                ArraySound[Slot] = SoundNumber;
                if (ArrayPlaceCount[Slot] < MaximumPlaceCount)
                {
                    ArrayVolume[Slot, ArrayPlaceCount[Slot]] = Volume;
                    ArrayPan[Slot, ArrayPlaceCount[Slot]] = Pan;
                    ++ArrayPlaceCount[Slot];
                }
            }

            foreach (Vector3 RiverPlace in ListRiverPlace)
            {
                if (Vector3.Distance(CameraPosition, RiverPlace) > RiverFar)
                {
                    continue;
                }

                int Slot = GetSlot(RiverSound);
                if (Slot < 0)
                {
                    continue;
                }

                float Volume;
                float Pan;
                DungeonSounds.GetVolumePan(RiverPlace, CameraPosition, CameraRight, RiverNear, RiverFar, out Volume, out Pan);
                ArraySound[Slot] = RiverSound;
                if (ArrayPlaceCount[Slot] < MaximumPlaceCount)
                {
                    ArrayVolume[Slot, ArrayPlaceCount[Slot]] = Volume;
                    ArrayPan[Slot, ArrayPlaceCount[Slot]] = Pan;
                    ++ArrayPlaceCount[Slot];
                }
            }

            List<int> ListHeardSound = new List<int>();
            for (int S = 0; S < MaximumSoundCount; ++S)
            {
                if (ArraySound[S] < 0)
                {
                    continue;
                }

                float Volume;
                float Pan;
                GetMix(S, out Volume, out Pan);
                Sounds.Mix(ArraySound[S], SourceVoice, Volume, Pan);
                ListHeardSound.Add(ArraySound[S]);
            }

            foreach (int PlayingSound in ListPlayingSound)
            {
                if (!ListHeardSound.Contains(PlayingSound))
                {
                    Sounds.Stop(PlayingSound, SourceVoice);
                }
            }

            ListPlayingSound.Clear();
            ListPlayingSound.AddRange(ListHeardSound);
        }

        /// <summary>
        /// Every placed sound stops (EdStopSoundSrc).
        /// </summary>
        public void StopAll(DungeonSounds Sounds)
        {
            foreach (int PlayingSound in ListPlayingSound)
            {
                Sounds.Stop(PlayingSound, SourceVoice);
            }

            ListPlayingSound.Clear();
        }

        /// <summary>
        /// The slot the sound already has this frame, or a free one, or none (-1).
        /// </summary>
        private int GetSlot(int SoundNumber)
        {
            for (int S = 0; S < MaximumSoundCount; ++S)
            {
                if (ArraySound[S] == SoundNumber)
                {
                    return S;
                }
            }

            for (int S = 0; S < MaximumSoundCount; ++S)
            {
                if (ArraySound[S] < 0)
                {
                    return S;
                }
            }

            return -1;
        }

        /// <summary>
        /// The slot's volumes added and its pans averaged by volume, each kept within full.
        /// </summary>
        public void GetMix(int Slot, out float Volume, out float Pan)
        {
            Volume = 0f;
            for (int P = 0; P < ArrayPlaceCount[Slot]; ++P)
            {
                Volume += ArrayVolume[Slot, P];
            }

            Pan = 0f;
            if (Volume > 0f)
            {
                for (int P = 0; P < ArrayPlaceCount[Slot]; ++P)
                {
                    Pan += ArrayPan[Slot, P] * ArrayVolume[Slot, P] / Volume;
                }
            }

            Volume = MathHelper.Clamp(Volume, 0f, 1f);
            Pan = MathHelper.Clamp(Pan, -1f, 1f);
        }
    }
}
