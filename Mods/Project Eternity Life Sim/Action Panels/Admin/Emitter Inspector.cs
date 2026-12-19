using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The light and sound of one selected piece: lamp colour, intensity, reach and schedule, and the looping sound it plays with its
    // radius and volume. Each change is one undoable edit.
    sealed class EmitterInspector
    {
        const string SoundFolder = "Content/SFX";
        const float MaxIntensity = 8f;
        const float MaxReachMeters = 40f;
        const float MaxRadiusMeters = 60f;

        public readonly List<string> ListSoundFiles;
        FurnitureItem Piece;
        MapInfo Chunk;

        public EmitterInspector()
        {
            ListSoundFiles = new List<string>();
        }

        public bool IsOpen()
        {
            return Piece != null;
        }

        public FurnitureItem GetPiece()
        {
            return Piece;
        }

        public void Open(FurnitureItem Piece, MapInfo Chunk)
        {
            this.Piece = Piece;
            this.Chunk = Chunk;
            ListSoundFiles.Clear();
            if (Directory.Exists(SoundFolder))
            {
                foreach (string FilePath in Directory.EnumerateFiles(SoundFolder, "*.*", SearchOption.AllDirectories))
                {
                    string Extension = Path.GetExtension(FilePath).ToLowerInvariant();
                    if (Extension == ".wav" || Extension == ".ogg" || Extension == ".mp3")
                    {
                        ListSoundFiles.Add(FilePath.Replace('\\', '/'));
                    }
                }
            }
            ListSoundFiles.Sort(StringComparer.OrdinalIgnoreCase);
        }

        public void Close()
        {
            Piece = null;
            Chunk = null;
        }

        // Closes when the piece was deleted or its chunk unloaded.
        public void Refresh()
        {
            if (Piece != null && !PieceTransformEdit.Present(Chunk, Piece))
            {
                Close();
            }
        }

        public string GetPieceName()
        {
            return SceneHierarchy.GetPieceName(Piece);
        }

        public string ChangeColor(int Step, WorldEditHistory History)
        {
            PieceEmitterEdit Edit = new PieceEmitterEdit(Chunk, Piece);
            int Count = LampColorPreset.ListPresets.Count;
            int Current = LampColorPreset.IndexOf(Piece.LightColor);
            if (Current < 0)
            {
                Current = 0;
                Step = 0;
            }
            Piece.LightColor = LampColorPreset.ListPresets[((Current + Step) % Count + Count) % Count].Color;
            return Commit(Edit, History, "Light colour: " + GetColorLabel());
        }

        public string ChangeIntensity(int Step, WorldEditHistory History)
        {
            PieceEmitterEdit Edit = new PieceEmitterEdit(Chunk, Piece);
            Piece.LightIntensity = Math.Clamp(MathF.Round((Piece.LightIntensity + Step * .25f) * 4f) / 4f, 0f, MaxIntensity);
            return Commit(Edit, History, GetIntensityLabel());
        }

        public string ChangeReach(int Step, WorldEditHistory History)
        {
            PieceEmitterEdit Edit = new PieceEmitterEdit(Chunk, Piece);
            float Meters = MathF.Round(Piece.LightReach / PracticeMath.UnitsPerMeter) + Step;
            Piece.LightReach = Math.Clamp(Meters, 0f, MaxReachMeters) * PracticeMath.UnitsPerMeter;
            return Commit(Edit, History, GetReachLabel());
        }

        public string ChangeSchedule(WorldEditHistory History)
        {
            PieceEmitterEdit Edit = new PieceEmitterEdit(Chunk, Piece);
            FurnitureItem.LampSchedules Next = FurnitureItem.LampSchedules.Night;
            if (Piece.LightSchedule == FurnitureItem.LampSchedules.Night)
            {
                Next = FurnitureItem.LampSchedules.Always;
            }
            Piece.LightSchedule = Next;
            return Commit(Edit, History, GetScheduleLabel());
        }

        // Steps through no sound, then each sound file of the game.
        public string ChangeSound(int Step, WorldEditHistory History)
        {
            PieceEmitterEdit Edit = new PieceEmitterEdit(Chunk, Piece);
            int Options = ListSoundFiles.Count + 1;
            int Current = ListSoundFiles.IndexOf(Piece.SoundFile) + 1;
            int Next = ((Current + Step) % Options + Options) % Options;
            Piece.SoundFile = string.Empty;
            if (Next > 0)
            {
                Piece.SoundFile = ListSoundFiles[Next - 1];
            }
            return Commit(Edit, History, GetSoundLabel());
        }

        public string ChangeRadius(int Step, WorldEditHistory History)
        {
            PieceEmitterEdit Edit = new PieceEmitterEdit(Chunk, Piece);
            float Meters = MathF.Round(Piece.SoundRadius / PracticeMath.UnitsPerMeter) + Step;
            Piece.SoundRadius = Math.Clamp(Meters, 1f, MaxRadiusMeters) * PracticeMath.UnitsPerMeter;
            return Commit(Edit, History, GetRadiusLabel());
        }

        public string ChangeVolume(int Step, WorldEditHistory History)
        {
            PieceEmitterEdit Edit = new PieceEmitterEdit(Chunk, Piece);
            Piece.SoundVolume = Math.Clamp(MathF.Round((Piece.SoundVolume + Step * .1f) * 10f) / 10f, 0f, 1f);
            return Commit(Edit, History, GetVolumeLabel());
        }

        string Commit(PieceEmitterEdit Edit, WorldEditHistory History, string Message)
        {
            PieceEmitterEdit.QueueSave(Chunk, Piece);
            History.Add(Edit);
            return Message + ".";
        }

        public bool IsLamp()
        {
            Vector4 Light;
            return LampGlow.HasLampLight(Piece, Vector3.Zero, out Light);
        }

        // Whether the lamp is lit in real time, baked, or baked with settings it no longer has.
        public string GetBakeLabel(HouseLightAtlas Atlas)
        {
            if (!IsLamp())
            {
                return "Not a lamp";
            }
            HouseLightAtlas.LampBakeStates State = Atlas.GetLampBakeState(Piece);
            if (State == HouseLightAtlas.LampBakeStates.NeedsRebake)
            {
                return "Baked light out of date: rebake";
            }
            if (State == HouseLightAtlas.LampBakeStates.Baked)
            {
                return "Baked light up to date";
            }
            return "Lit in real time";
        }

        public string GetColorLabel()
        {
            int Preset = LampColorPreset.IndexOf(Piece.LightColor);
            if (Preset < 0)
            {
                return "Custom colour";
            }
            return LampColorPreset.ListPresets[Preset].Name;
        }

        public string GetIntensityLabel()
        {
            return "Intensity " + Piece.LightIntensity.ToString("0.00");
        }

        public string GetReachLabel()
        {
            if (Piece.LightReach <= 0f)
            {
                return "Reach from model";
            }
            return "Reach " + MathF.Round(Piece.LightReach / PracticeMath.UnitsPerMeter) + " m";
        }

        public string GetScheduleLabel()
        {
            if (Piece.LightSchedule == FurnitureItem.LampSchedules.Night)
            {
                return "On at night only";
            }
            return "Always on";
        }

        public string GetSoundLabel()
        {
            if (!Piece.HasSound())
            {
                return "No sound";
            }
            return Path.GetFileNameWithoutExtension(Piece.SoundFile);
        }

        public string GetRadiusLabel()
        {
            return "Heard within " + MathF.Round(Piece.SoundRadius / PracticeMath.UnitsPerMeter) + " m";
        }

        public string GetVolumeLabel()
        {
            return "Volume " + MathF.Round(Piece.SoundVolume * 100f) + "%";
        }

        // The render-space offset that places the piece's own coordinates in the world.
        Vector3 GetPieceShift()
        {
            if (Piece.Structure != null)
            {
                return new Vector3(Convert.ToSingle(Piece.Structure.OriginX), 0f, Convert.ToSingle(Piece.Structure.OriginY));
            }
            Vector3 Corner = ChunkOrigin.Shift(Chunk);
            return new Vector3(Corner.X, 0f, Corner.Z);
        }

        // The light's reach around its bulb in the lamp colour, and the sound's radius in blue.
        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            Vector3 Shift = GetPieceShift();
            Vector4 Light;
            if (LampGlow.HasLampLight(Piece, Shift, out Light))
            {
                Vector3 Bulb = new Vector3(Light.X, Light.Y, Light.Z);
                Color Ink = new Color(Piece.LightColor);
                Ring.Draw(Batch, Bulb, Light.W, Ink);
                Ring.Draw(Batch, Bulb, 6f, Ink);
                Ring.DrawLabel(Batch, Bulb + new Vector3(0f, 16f, 0f), GetColorLabel() + ", " + GetIntensityLabel(), Ink);
            }
            if (Piece.HasSound())
            {
                Vector3 Center = new Vector3(Piece.Position.X, Piece.Position.Z + 4f, Piece.Position.Y) + Shift;
                Ring.Draw(Batch, Center, Piece.SoundRadius, Color.DeepSkyBlue);
                Ring.DrawLabel(Batch, Center + new Vector3(0f, 32f, 0f), GetSoundLabel(), Color.DeepSkyBlue);
            }
        }
    }
}
