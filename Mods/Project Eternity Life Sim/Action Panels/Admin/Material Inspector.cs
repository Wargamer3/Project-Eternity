using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The look of the selected pieces: the paint laid over all of them, and for one piece the catalog variants that fit its slot and
    // the particle effects it plays, with where each leaves the model. Each paint or variant change is one undoable edit. Effects play
    // in the scene as usual; saving one in the animation editor reloads it here.
    sealed class MaterialInspector
    {
        const long ReloadMilliseconds = 1000;
        const float AttachmentAxisLength = 24f;

        readonly Dictionary<PlacedPiece, MapInfo> DicChunkByPiece;
        public readonly List<string> ListVariantNames;
        // The effect of each attachment and its world pose in render space, in step.
        public readonly List<string> ListAttachmentEffects;
        public readonly List<Matrix> ListAttachments;
        // The distinct effects of the piece, the one the editor opens chosen among them.
        public readonly List<string> ListEffectNames;
        public int ChosenEffectIndex;
        public string ReloadMessage;
        long NextReloadTicks;
        FurnitureItem SelectedFurniture;
        BuildingItem SelectedBuilding;
        MapInfo SelectedChunk;
        bool Open;

        public MaterialInspector()
        {
            DicChunkByPiece = new Dictionary<PlacedPiece, MapInfo>();
            ListVariantNames = new List<string>();
            ListAttachmentEffects = new List<string>();
            ListAttachments = new List<Matrix>();
            ListEffectNames = new List<string>();
            ReloadMessage = string.Empty;
        }

        public bool IsOpen()
        {
            return Open;
        }

        public void OpenSelection(SceneGroup Group)
        {
            Open = true;
            DicChunkByPiece.Clear();
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Group.DicSelected)
            {
                DicChunkByPiece.Add(Entry.Key, Entry.Value);
            }
            SelectedFurniture = null;
            SelectedBuilding = null;
            SelectedChunk = null;
            if (DicChunkByPiece.Count == 1)
            {
                foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicChunkByPiece)
                {
                    SelectedChunk = Entry.Value;
                    SelectedFurniture = PlacedPieceLists.GetFurniture(Entry.Key, Entry.Value);
                    SelectedBuilding = PlacedPieceLists.GetBuilding(Entry.Key, Entry.Value);
                }
            }
            RefreshVariants();
            ChosenEffectIndex = 0;
            ReloadMessage = string.Empty;
        }

        public void Close()
        {
            Open = false;
            DicChunkByPiece.Clear();
            ListVariantNames.Clear();
            ListAttachmentEffects.Clear();
            ListAttachments.Clear();
            ListEffectNames.Clear();
            SelectedFurniture = null;
            SelectedBuilding = null;
            SelectedChunk = null;
        }

        // Drops the pieces that were deleted or unloaded and closes when none is left, then gathers the effects of the one piece where
        // the piece is now and reloads the effect files saved since the last second.
        public void Refresh(TavernEffects Effects)
        {
            if (!Open)
            {
                return;
            }
            RemoveMissing();
            if (!Open)
            {
                return;
            }
            RefreshEffects(Effects);
            long Now = Environment.TickCount64;
            if (Now >= NextReloadTicks)
            {
                NextReloadTicks = Now + ReloadMilliseconds;
                string Reloaded = Effects.ReloadChangedAnimations();
                if (Reloaded.Length > 0)
                {
                    ReloadMessage = Reloaded;
                }
            }
        }

        void RemoveMissing()
        {
            List<PlacedPiece> ListGone = new List<PlacedPiece>();
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicChunkByPiece)
            {
                if (!PieceTransformEdit.Present(Entry.Value, Entry.Key))
                {
                    ListGone.Add(Entry.Key);
                }
            }
            foreach (PlacedPiece GonePiece in ListGone)
            {
                DicChunkByPiece.Remove(GonePiece);
            }
            if (DicChunkByPiece.Count == 0)
            {
                Close();
            }
        }

        public bool HasOnePiece()
        {
            return SelectedFurniture != null || SelectedBuilding != null;
        }

        public FurnitureItem GetSelectedFurniture()
        {
            return SelectedFurniture;
        }

        public BuildingItem GetSelectedBuilding()
        {
            return SelectedBuilding;
        }

        public MapInfo GetSelectedChunk()
        {
            return SelectedChunk;
        }

        public string GetSelectionName()
        {
            if (SelectedFurniture != null)
            {
                return SceneHierarchy.GetPieceName(SelectedFurniture);
            }
            if (SelectedBuilding != null)
            {
                return SceneHierarchy.GetPieceName(SelectedBuilding);
            }
            return DicChunkByPiece.Count + " pieces";
        }

        // Steps every selected piece to the next paint after the one the first piece wears.
        public string ChangePaint(int Step, WorldEditHistory History)
        {
            int Count = PaintPreset.ListPresets.Count;
            int Current = 0;
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicChunkByPiece)
            {
                Current = PaintPreset.IndexOf(Entry.Key.Paint);
                break;
            }
            if (Current < 0)
            {
                Current = 0;
                Step = 0;
            }
            Vector3 Paint = PaintPreset.ListPresets[((Current + Step) % Count + Count) % Count].Color;
            PieceShapeEdit Edit = new PieceShapeEdit("paint");
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicChunkByPiece)
            {
                if (Entry.Key.Paint != Paint)
                {
                    Edit.Add(Entry.Key, Entry.Value);
                    Entry.Key.Paint = Paint;
                }
            }
            if (Edit.Count == 0)
            {
                return GetPaintLabel() + ".";
            }
            Edit.QueueSaves();
            History.Add(Edit);
            return "Paint: " + GetPaintLabel() + " on " + Edit.Count + " piece(s).";
        }

        public string GetPaintLabel()
        {
            bool HasPaint = false;
            Vector3 Paint = Vector3.One;
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicChunkByPiece)
            {
                if (!HasPaint)
                {
                    Paint = Entry.Key.Paint;
                    HasPaint = true;
                }
                else if (Entry.Key.Paint != Paint)
                {
                    return "Mixed paint";
                }
            }
            int Preset = PaintPreset.IndexOf(Paint);
            if (Preset < 0)
            {
                return "Custom paint";
            }
            return PaintPreset.ListPresets[Preset].Name;
        }

        public bool HasVariants()
        {
            return ListVariantNames.Count > 1;
        }

        // Swaps the one selected piece to the next catalog variant that fits its slot.
        public string ChangeVariant(int Step, WorldEditHistory History)
        {
            int Count = ListVariantNames.Count;
            int Current = GetVariantIndex();
            if (Count < 2 || Current < 0)
            {
                return "This piece has no variants.";
            }
            string Name = ListVariantNames[((Current + Step) % Count + Count) % Count];
            PieceShapeEdit Edit = new PieceShapeEdit("variant " + Name);
            if (SelectedFurniture != null)
            {
                FurnitureItem Shape = MaterialVariants.MakeFurnitureVariant(SelectedFurniture, Name, SelectedChunk);
                Edit.Add(SelectedFurniture, SelectedChunk);
                SelectedFurniture.ReleaseUsers();
                CatalogLayout.SetShape(SelectedFurniture, Shape);
            }
            else
            {
                BuildingItem Shape = MaterialVariants.MakeBuildingVariant(SelectedBuilding, Name);
                Edit.Add(SelectedBuilding, SelectedChunk);
                CatalogLayout.SetShape(SelectedBuilding, Shape);
            }
            Edit.QueueSaves();
            History.Add(Edit);
            return "Variant: " + Name + ".";
        }

        public string GetVariantLabel()
        {
            int Current = GetVariantIndex();
            if (!HasVariants() || Current < 0)
            {
                return "No variants";
            }
            return "Variant " + (Current + 1) + " of " + ListVariantNames.Count + ": " + ListVariantNames[Current];
        }

        public bool HasEffects()
        {
            return ListEffectNames.Count > 0;
        }

        public string ChangeEffect(int Step)
        {
            int Count = ListEffectNames.Count;
            if (Count == 0)
            {
                return "This piece plays no effect.";
            }
            ChosenEffectIndex = ((ChosenEffectIndex + Step) % Count + Count) % Count;
            return GetEffectLabel() + ".";
        }

        public string GetEffectLabel()
        {
            if (ListEffectNames.Count == 0)
            {
                return "No effect";
            }
            return ListEffectNames[ChosenEffectIndex] + " (" + CountAttachments(ListEffectNames[ChosenEffectIndex]) + " attachment(s))";
        }

        public string OpenEffectEditor(TavernEffects Effects)
        {
            if (ListEffectNames.Count == 0)
            {
                return "This piece plays no effect.";
            }
            string Name = ListEffectNames[ChosenEffectIndex];
            return EffectEditorLaunch.Open(Name, Effects.GetAnimationPath(Name));
        }

        int CountAttachments(string Name)
        {
            int Count = 0;
            foreach (string AttachmentEffect in ListAttachmentEffects)
            {
                if (AttachmentEffect == Name)
                {
                    Count++;
                }
            }
            return Count;
        }

        void RefreshEffects(TavernEffects Effects)
        {
            ListAttachmentEffects.Clear();
            ListAttachments.Clear();
            ListEffectNames.Clear();
            if (SelectedFurniture != null)
            {
                Effects.CollectPieceEffects(SelectedFurniture, GetPieceShift(SelectedFurniture), ListAttachmentEffects, ListAttachments);
            }
            else if (SelectedBuilding != null)
            {
                Effects.CollectPieceEffects(SelectedBuilding, GetPieceShift(SelectedBuilding), ListAttachmentEffects, ListAttachments);
            }
            foreach (string AttachmentEffect in ListAttachmentEffects)
            {
                if (!ListEffectNames.Contains(AttachmentEffect))
                {
                    ListEffectNames.Add(AttachmentEffect);
                }
            }
            if (ChosenEffectIndex >= ListEffectNames.Count)
            {
                ChosenEffectIndex = 0;
            }
        }

        // The render-space offset that places the piece's own coordinates in the world.
        Vector3 GetPieceShift(PlacedPiece Piece)
        {
            if (Piece.Structure != null)
            {
                return new Vector3(Convert.ToSingle(Piece.Structure.OriginX), 0f, Convert.ToSingle(Piece.Structure.OriginY));
            }
            Vector3 Corner = ChunkOrigin.Shift(SelectedChunk);
            return new Vector3(Corner.X, 0f, Corner.Z);
        }

        // Each attachment as a ring with the direction the effect leaves along, named after its effect. The chosen effect is gold.
        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            for (int A = 0; A < ListAttachments.Count; A++)
            {
                Matrix Attachment = ListAttachments[A];
                Vector3 Point = Attachment.Translation;
                Vector3 Up = Attachment.Up;
                if (Up.LengthSquared() > .000001f)
                {
                    Up.Normalize();
                }
                Color Ink = Color.LightSkyBlue;
                if (ListEffectNames.Count > 0 && ListAttachmentEffects[A] == ListEffectNames[ChosenEffectIndex])
                {
                    Ink = Color.Gold;
                }
                Ring.Draw(Batch, Point, 5f, Ink);
                Ring.DrawSegment(Batch, Point, Point + Up * AttachmentAxisLength, Ink);
                Ring.DrawLabel(Batch, Point + Up * (AttachmentAxisLength + 6f), ListAttachmentEffects[A] + " #" + (A + 1), Ink);
            }
        }

        // Lists the variants again when an undo or another edit changed the piece.
        void RefreshVariants()
        {
            ListVariantNames.Clear();
            if (SelectedFurniture != null)
            {
                MaterialVariants.AddFurnitureVariants(SelectedFurniture, ListVariantNames);
            }
            else if (SelectedBuilding != null)
            {
                MaterialVariants.AddBuildingVariants(SelectedBuilding, ListVariantNames);
            }
        }

        int GetVariantIndex()
        {
            PlacedPiece Piece = SelectedFurniture;
            if (Piece == null)
            {
                Piece = SelectedBuilding;
            }
            if (Piece == null)
            {
                return -1;
            }
            int Current = ListVariantNames.IndexOf(Piece.Interaction);
            if (Current < 0)
            {
                RefreshVariants();
                Current = ListVariantNames.IndexOf(Piece.Interaction);
            }
            return Current;
        }
    }
}
