using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Plays the closest furniture sounds around the listener as loops, each on its own side. Each one fades with distance to silence at the piece's
    // radius, and is quieter when one of the two stands under a roof and the other in the open, or when the walls of a dungeon stand between them.
    public class SoundEmitterAmbience
    {
        // FMOD plays 16 channels in all, shared with the rain, thunder and menus, and a voice leaving range holds one while it fades.
        public const int MaxEmitters = 6;
        const float FadeSeconds = 0.6f;
        const float AcrossRoofLevel = 0.35f;
        // The widest radius the emitter inspector allows, which bounds the search around the listener.
        const float MaxSoundRadius = 60f * PracticeMath.UnitsPerMeter;
        // The furniture of the houses around is looked through this often, and again as soon as the listener walked that far.
        const float SearchSeconds = 0.5f;
        const float SearchSlack = 4f * PracticeMath.UnitsPerMeter;
        const float SearchRadius = MaxSoundRadius + SearchSlack;

        // The closest emitters in reach, nearest first.
        readonly List<SoundEmitterReach> ListClosestEmitter;
        readonly List<SoundEmitterVoice> ListVoice;
        // The pieces that make a sound, as the last search found them.
        readonly List<SoundEmitterPlace> ListSoundingPiece;
        readonly List<Structure> ListNearbyStructure;
        readonly List<PieceGroup> ListNearbyGroup;
        Vector3 SearchPosition;
        float SecondsUntilSearch;

        public SoundEmitterAmbience()
        {
            ListClosestEmitter = new List<SoundEmitterReach>();
            ListVoice = new List<SoundEmitterVoice>();
            ListSoundingPiece = new List<SoundEmitterPlace>();
            ListNearbyStructure = new List<Structure>();
            ListNearbyGroup = new List<PieceGroup>();
        }

        // Without maps, every voice fades out.
        public void Advance(AmbienceSoundCache SoundCache, IList<MapInfo> ListMaps, Vector3 ListenerPosition, bool IsListenerSheltered, SoundSurroundings Around, float Seconds)
        {
            GatherClosestEmitters(SoundCache, ListMaps, ListenerPosition, Seconds);
            foreach (SoundEmitterVoice ActiveVoice in ListVoice)
            {
                ActiveVoice.Loop.TargetGain = 0f;
            }

            foreach (SoundEmitterReach ClosestEmitter in ListClosestEmitter)
            {
                SoundEmitterVoice HeardVoice = GetVoice(ClosestEmitter.Emitter);
                if (HeardVoice == null)
                {
                    string SoundPath = ClosestEmitter.Emitter.SoundFile;
                    HeardVoice = new SoundEmitterVoice(ClosestEmitter.Emitter, new AmbienceLoop(SoundPath, SoundCache.TakeSound(SoundPath)));
                    ListVoice.Add(HeardVoice);
                }

                float Muffling = Around.GetMuffling(ClosestEmitter.WorldPosition);
                HeardVoice.Loop.TargetGain = GetEmitterGain(ClosestEmitter, IsListenerSheltered) * WorldSound.GetMuffledVolume(Muffling);
                HeardVoice.Loop.SetPlace(WorldSounds.GetPan(ClosestEmitter.WorldPosition), WorldSound.GetMuffledTone(Muffling), Around.GetEcho());
            }

            for (int V = ListVoice.Count - 1; V >= 0; V--)
            {
                AmbienceLoop VoiceLoop = ListVoice[V].Loop;
                VoiceLoop.Advance(Seconds, FadeSeconds, SoundOptions.AmbiencePercent / 100f);
                if (VoiceLoop.IsSilent())
                {
                    VoiceLoop.Stop();
                    SoundCache.GiveBack(VoiceLoop.SoundPath, VoiceLoop.Sound);
                    ListVoice.RemoveAt(V);
                }
            }
        }

        static float GetEmitterGain(SoundEmitterReach Reach, bool IsListenerSheltered)
        {
            float Closeness = 1f - Reach.Distance / Reach.Emitter.SoundRadius;
            float Gain = Reach.Emitter.SoundVolume * Closeness * Closeness;
            Vector3 EmitterPosition = Reach.WorldPosition;
            bool IsEmitterSheltered = WeatherDraw.IsCoveredAbove(EmitterPosition.X, EmitterPosition.Z, EmitterPosition.Y + ListenerShelter.CeilingClearance);
            if (IsEmitterSheltered != IsListenerSheltered)
            {
                Gain *= AcrossRoofLevel;
            }

            return Gain;
        }

        // The voice playing the piece's current file. A piece whose file changed gets a new voice while the old one fades.
        SoundEmitterVoice GetVoice(FurnitureItem Emitter)
        {
            foreach (SoundEmitterVoice ActiveVoice in ListVoice)
            {
                if (ActiveVoice.Emitter == Emitter && ActiveVoice.Loop.SoundPath == Emitter.SoundFile)
                {
                    return ActiveVoice;
                }
            }

            return null;
        }

        void GatherClosestEmitters(AmbienceSoundCache SoundCache, IList<MapInfo> ListMaps, Vector3 ListenerPosition, float Seconds)
        {
            ListClosestEmitter.Clear();
            if (ListMaps == null)
            {
                ForgetSoundingPieces();
                return;
            }

            SecondsUntilSearch -= Seconds;
            if (SecondsUntilSearch <= 0f || Vector3.Distance(ListenerPosition, SearchPosition) > SearchSlack)
            {
                ListSoundingPiece.Clear();
                FindSoundingPieces(ListMaps, ListenerPosition);
                SearchPosition = ListenerPosition;
                SecondsUntilSearch = SearchSeconds;
            }

            foreach (SoundEmitterPlace SoundingPiece in ListSoundingPiece)
            {
                float Distance = Vector3.Distance(SoundingPiece.WorldPosition, ListenerPosition);
                if (!SoundingPiece.Emitter.HasSound() || Distance >= SoundingPiece.Emitter.SoundRadius || !SoundCache.HasFile(SoundingPiece.Emitter.SoundFile))
                {
                    continue;
                }

                KeepClosestEmitter(SoundingPiece.Emitter, SoundingPiece.WorldPosition, Distance);
            }
        }

        void ForgetSoundingPieces()
        {
            ListSoundingPiece.Clear();
            SecondsUntilSearch = 0f;
        }

        // Looks through the loose furniture and the structures of every loaded chunk around the listener.
        void FindSoundingPieces(IList<MapInfo> ListMaps, Vector3 ListenerPosition)
        {
            foreach (MapInfo Chunk in ListMaps)
            {
                if (Chunk == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                float ChunkX = Chunk.MapMapContainer.OffsetX;
                float ChunkY = Chunk.MapMapContainer.OffsetY;
                float ListenerLocalX = ListenerPosition.X - ChunkX;
                float ListenerLocalY = ListenerPosition.Z - ChunkY;
                if (ListenerLocalX + SearchRadius < 0f || ListenerLocalY + SearchRadius < 0f
                    || ListenerLocalX - SearchRadius >= Chunk.MapMapContainer.SpanX || ListenerLocalY - SearchRadius >= Chunk.MapMapContainer.SpanY)
                {
                    continue;
                }

                ListNearbyGroup.Clear();
                StructureWorld.Near(Chunk, ListenerLocalX - SearchRadius, ListenerLocalY - SearchRadius, ListenerLocalX + SearchRadius, ListenerLocalY + SearchRadius, ListNearbyStructure, ListNearbyGroup);
                foreach (PieceGroup NearbyGroup in ListNearbyGroup)
                {
                    if (NearbyGroup.Furniture == null)
                    {
                        continue;
                    }

                    foreach (FurnitureItem NearbyPiece in NearbyGroup.Furniture)
                    {
                        if (NearbyPiece == null || !NearbyPiece.HasSound())
                        {
                            continue;
                        }

                        float LocalX = NearbyPiece.Position.X + NearbyGroup.Shift.X;
                        float LocalY = NearbyPiece.Position.Y + NearbyGroup.Shift.Y;
                        // A structure crossing chunks is listed by each of them. The chunk under the piece hears it.
                        if (ChunkCross.Outside(Chunk, LocalX, LocalY))
                        {
                            continue;
                        }

                        Vector3 PieceWorldPosition = new Vector3(ChunkX + LocalX, NearbyPiece.Position.Z, ChunkY + LocalY);
                        ListSoundingPiece.Add(new SoundEmitterPlace(NearbyPiece, PieceWorldPosition));
                    }
                }
            }
        }

        void KeepClosestEmitter(FurnitureItem Emitter, Vector3 WorldPosition, float Distance)
        {
            int InsertIndex = ListClosestEmitter.Count;
            while (InsertIndex > 0 && ListClosestEmitter[InsertIndex - 1].Distance > Distance)
            {
                InsertIndex--;
            }

            if (InsertIndex >= MaxEmitters)
            {
                return;
            }

            ListClosestEmitter.Insert(InsertIndex, new SoundEmitterReach(Emitter, WorldPosition, Distance));
            if (ListClosestEmitter.Count > MaxEmitters)
            {
                ListClosestEmitter.RemoveAt(MaxEmitters);
            }
        }

        public void Stop(AmbienceSoundCache SoundCache)
        {
            foreach (SoundEmitterVoice ActiveVoice in ListVoice)
            {
                ActiveVoice.Loop.Stop();
                SoundCache.GiveBack(ActiveVoice.Loop.SoundPath, ActiveVoice.Loop.Sound);
            }

            ListVoice.Clear();
            ListClosestEmitter.Clear();
            ForgetSoundingPieces();
        }
    }
}
