using System;
using System.Collections.Generic;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The 3D models of the creatures. Only those on the board, in the hands and about to be drawn are loaded, unless the player chose to keep every creature of the books in memory.
    /// </summary>
    public sealed class BoardCreatureModels
    {
        // The cards of a hand and the next ones of the book add up to at least this number.
        private const int CardsReadyPerPlayer = 6;
        private const int ModelsReadAhead = 8;

        private readonly SorcererStreetMap Map;
        private readonly bool KeepsEveryModel;
        private readonly object DiskLock;
        private readonly Dictionary<string, Animated3DModel> DicModelByPath;
        private readonly Dictionary<string, ModelFile> DicPendingFileByPath;
        private readonly List<SorcererStreetUnit> ListUsefulPiece;

        public BoardCreatureModels(SorcererStreetMap Map)
        {
            this.Map = Map;
            KeepsEveryModel = MemoryOptions.SelectedMemoryUse == MemoryOptions.MemoryUses.High;
            DiskLock = new object();
            DicModelByPath = new Dictionary<string, Animated3DModel>();
            DicPendingFileByPath = new Dictionary<string, ModelFile>();
            ListUsefulPiece = new List<SorcererStreetUnit>();
        }

        /// <summary>
        /// Loads what the match starts with. While a model is made, the other processors decode the next files. A decoded file takes far more room than its model, so only a few wait.
        /// </summary>
        public void LoadStartingModels()
        {
            FindUsefulPieces();
            if (KeepsEveryModel)
            {
                AddBookPieces();
            }

            List<string> ListModelPath = GetMissingModelPaths();
            for (int M = 0; M < ListModelPath.Count; M++)
            {
                StartReadingAhead(ListModelPath, M);
                MakeModel(ListModelPath[M]);
            }

            foreach (SorcererStreetUnit UsefulPiece in ListUsefulPiece)
            {
                Bind(UsefulPiece);
            }
        }

        /// <summary>
        /// Reads the creatures that just became useful in the background, and makes at most one model per frame.
        /// </summary>
        public void Update()
        {
            FindUsefulPieces();
            foreach (SorcererStreetUnit UsefulPiece in ListUsefulPiece)
            {
                if (DicModelByPath.ContainsKey(UsefulPiece.GltfPath))
                {
                    Bind(UsefulPiece);
                }
                else
                {
                    StartReading(UsefulPiece.GltfPath);
                }
            }

            foreach (KeyValuePair<string, ModelFile> PendingFile in DicPendingFileByPath)
            {
                if (PendingFile.Value.IsRead())
                {
                    MakeModel(PendingFile.Key);
                    break;
                }
            }
        }

        /// <summary>
        /// Gives the piece its model. Waits for it if it isn't ready.
        /// </summary>
        public void Bind(SorcererStreetUnit CreaturePiece)
        {
            if (!DicModelByPath.ContainsKey(CreaturePiece.GltfPath))
            {
                StartReading(CreaturePiece.GltfPath);
                MakeModel(CreaturePiece.GltfPath);
            }

            Animated3DModel CreatureModel = DicModelByPath[CreaturePiece.GltfPath];
            if (CreaturePiece.UnitGltfModel != CreatureModel)
            {
                CreaturePiece.SetCreatureBoardModel(CreatureModel);
            }
        }

        /// <summary>
        /// For a creature that is in no book, such as one sold by a shop.
        /// </summary>
        public void PreloadOtherCreature(SorcererStreetUnit CreaturePiece)
        {
            if (KeepsEveryModel)
            {
                Bind(CreaturePiece);
            }
        }

        /// <summary>
        /// Called between two turns, when no animation shows a creature that left the board.
        /// </summary>
        public void ReleaseUnusedModels()
        {
            if (KeepsEveryModel)
            {
                return;
            }

            FindUsefulPieces();
            HashSet<string> SetUsefulPath = new HashSet<string>();
            foreach (SorcererStreetUnit UsefulPiece in ListUsefulPiece)
            {
                SetUsefulPath.Add(UsefulPiece.GltfPath);
            }

            foreach (string LoadedPath in new List<string>(DicModelByPath.Keys))
            {
                if (!SetUsefulPath.Contains(LoadedPath))
                {
                    DicModelByPath[LoadedPath].Dispose();
                    DicModelByPath.Remove(LoadedPath);
                }
            }

            foreach (string PendingPath in new List<string>(DicPendingFileByPath.Keys))
            {
                if (!SetUsefulPath.Contains(PendingPath))
                {
                    DicPendingFileByPath.Remove(PendingPath);
                }
            }
        }

        public void Unload()
        {
            foreach (Animated3DModel CreatureModel in DicModelByPath.Values)
            {
                CreatureModel.Dispose();
            }

            DicModelByPath.Clear();
            DicPendingFileByPath.Clear();
        }

        private void FindUsefulPieces()
        {
            ListUsefulPiece.Clear();
            foreach (TerrainSorcererStreet DefendingTerrain in Map.ListSummonedCreature)
            {
                ListUsefulPiece.Add(DefendingTerrain.DefendingCreature.GamePiece);
            }

            foreach (Player HandOwner in Map.ListPlayer)
            {
                for (int C = 0; C < HandOwner.ListCardInHand.Count; C++)
                {
                    AddUsefulCreature(HandOwner.GetCreatureInHand(C));
                }

                int UpcomingCardCount = Math.Max(1, CardsReadyPerPlayer - HandOwner.ListCardInHand.Count);
                UpcomingCardCount = Math.Min(UpcomingCardCount, HandOwner.ListRemainingCardInDeck.Count);
                for (int C = 0; C < UpcomingCardCount; C++)
                {
                    AddUsefulCreature(HandOwner.GetUpcomingCreature(C));
                }
            }
        }

        private void AddBookPieces()
        {
            foreach (Player BookOwner in Map.ListPlayer)
            {
                for (int C = 0; C < BookOwner.ListCardInDeck.Count; C++)
                {
                    AddUsefulCreature(BookOwner.GetCreatureInDeck(C));
                }
            }
        }

        private void AddUsefulCreature(CreatureCard UsefulCreature)
        {
            if (UsefulCreature != null)
            {
                ListUsefulPiece.Add(UsefulCreature.GamePiece);
            }
        }

        private List<string> GetMissingModelPaths()
        {
            List<string> ListModelPath = new List<string>();
            foreach (SorcererStreetUnit UsefulPiece in ListUsefulPiece)
            {
                if (!DicModelByPath.ContainsKey(UsefulPiece.GltfPath) && !ListModelPath.Contains(UsefulPiece.GltfPath))
                {
                    ListModelPath.Add(UsefulPiece.GltfPath);
                }
            }

            return ListModelPath;
        }

        private void StartReadingAhead(List<string> ListModelPath, int NextModelIndex)
        {
            int LastModelReadAhead = Math.Min(NextModelIndex + ModelsReadAhead, ListModelPath.Count - 1);
            for (int M = NextModelIndex; M <= LastModelReadAhead; M++)
            {
                StartReading(ListModelPath[M]);
            }
        }

        private void StartReading(string ModelPath)
        {
            if (!DicPendingFileByPath.ContainsKey(ModelPath))
            {
                DicPendingFileByPath.Add(ModelPath, new ModelFile(ModelPath, DiskLock));
            }
        }

        private void MakeModel(string ModelPath)
        {
            Animated3DModel CreatureModel = SorcererStreetGltf.LoadBoardModel(Map.Content, DicPendingFileByPath[ModelPath]);
            CreatureModel.Lighting = Map.ModelLights.PieceLighting;
            DicModelByPath.Add(ModelPath, CreatureModel);
            DicPendingFileByPath.Remove(ModelPath);
        }
    }
}
