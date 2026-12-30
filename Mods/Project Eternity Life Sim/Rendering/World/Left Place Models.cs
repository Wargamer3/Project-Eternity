using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives back the models of the places the players left, with their pictures. The models of a structure load when a player comes near it. A model stays
    // while a player is within ReleaseReach of the last structure that showed it, so a walk around a town doesn't load the same one over and over.
    public sealed class LeftPlaceModels
    {
        private const float ReleaseReach = 500f * PracticeMath.UnitsPerMeter;
        private const float SecondsBetweenChecks = 2f;
        // How long a frame can spend on giving models back. A whole town at once would hold the game for half a second.
        private const double ReleaseMilliseconds = 1d;

        // Only holds the models a structure of the world showed. The others, such as what a character carries, always stay.
        private readonly Dictionary<string, Vector3> DicLastPlaceByModel;
        private readonly HashSet<string> SetShownModel;
        private readonly List<string> ListLeftModel;
        private readonly Queue<GltfModel> QueueReleasedModel;
        private WorldSlot CheckedSlot;
        private float SecondsSinceCheck;
        private bool HasLeftImages;
        // A model that was ready at the last check, but that no structure near a player asked for.
        private string UnwantedModel;

        public LeftPlaceModels()
        {
            DicLastPlaceByModel = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);
            SetShownModel = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ListLeftModel = new List<string>();
            QueueReleasedModel = new Queue<GltfModel>();
        }

        // Call it once each frame, outside the draws.
        public void Update(LifeSimRenderResources Resources, WorldSlot Slot, StructureWorld Structures, IList<Vector3> Eyes, float Seconds)
        {
            SecondsSinceCheck += Seconds;
            // A model being prepared counts on the images that were there when its preparation started.
            if (Resources.PendingBuilding == null)
            {
                DisposeReleasedModels(Resources);
            }

            // A bake holds the models around its structure over many frames.
            if (SecondsSinceCheck < SecondsBetweenChecks || Slot == null || Structures == null || Eyes.Count == 0 || Resources.HouseLight.IsBaking())
            {
                return;
            }

            SecondsSinceCheck = 0f;
            if (Slot != CheckedSlot)
            {
                CheckedSlot = Slot;
                MoveKnownPlaces(Eyes[0]);
            }

            FindShownModels(Structures);
            ReleaseLeftModels(Resources, Eyes);
            DropUnwantedPreparation(Resources);
        }

        // Gives back a few of the models, and the images they were the last to show.
        private void DisposeReleasedModels(LifeSimRenderResources Resources)
        {
            Stopwatch Spent = Stopwatch.StartNew();
            while (QueueReleasedModel.Count > 0 && Spent.Elapsed.TotalMilliseconds < ReleaseMilliseconds)
            {
                QueueReleasedModel.Dequeue().Dispose();
                HasLeftImages = true;
            }

            if (HasLeftImages)
            {
                HasLeftImages = false;
                Resources.PlacedModelOptions.SharedImages.ReleaseUnusedImages();
            }
        }

        // The device is going away, and the models that were still waiting with it.
        internal void DisposeWaitingModels()
        {
            foreach (GltfModel ReleasedModel in QueueReleasedModel)
            {
                ReleasedModel.Dispose();
            }

            QueueReleasedModel.Clear();
        }

        // The places of another world mean nothing in this one: its models leave once the player has walked away from where they started.
        private void MoveKnownPlaces(Vector3 Eye)
        {
            List<string> ListKnownModel = new List<string>(DicLastPlaceByModel.Keys);
            foreach (string KnownModel in ListKnownModel)
            {
                DicLastPlaceByModel[KnownModel] = Eye;
            }
        }

        private void FindShownModels(StructureWorld Structures)
        {
            SetShownModel.Clear();
            foreach (Structure ActiveStructure in Structures.Structures)
            {
                if (!ActiveStructure.PiecesLoaded)
                {
                    continue;
                }

                NotePlace(ActiveStructure);
            }
        }

        // Remembers where the models of the structure's pieces were last shown. A structure can load and unload between two checks, so it is also noted
        // right before it unloads.
        public void NotePlace(Structure ShownStructure)
        {
            BoundingBox Bounds = ShownStructure.Bounds;
            Vector3 Place = new Vector3((Bounds.Min.X + Bounds.Max.X) * 0.5f, 0f, (Bounds.Min.Y + Bounds.Max.Y) * 0.5f);
            foreach (BuildingItem ActiveBuilding in ShownStructure.Buildings)
            {
                KeepModel(ActiveBuilding.Model, Place);
            }

            foreach (FurnitureItem ActiveFurniture in ShownStructure.Furniture)
            {
                KeepModel(ActiveFurniture.Model, Place);
            }
        }

        private void KeepModel(string ModelPath, Vector3 Place)
        {
            if (!string.IsNullOrEmpty(ModelPath) && SetShownModel.Add(ModelPath))
            {
                DicLastPlaceByModel[ModelPath] = Place;
            }
        }

        private void ReleaseLeftModels(LifeSimRenderResources Resources, IList<Vector3> Eyes)
        {
            ListLeftModel.Clear();
            foreach (KeyValuePair<string, Vector3> PlaceEntry in DicLastPlaceByModel)
            {
                if (!SetShownModel.Contains(PlaceEntry.Key) && IsLeft(PlaceEntry.Value, Eyes))
                {
                    ListLeftModel.Add(PlaceEntry.Key);
                }
            }

            foreach (string LeftModel in ListLeftModel)
            {
                DicLastPlaceByModel.Remove(LeftModel);
                if (Resources.DicPlacedModel.Remove(LeftModel, out LifeSimModel ReleasedModel))
                {
                    Resources.ReleasedModelCount++;
                    QueueReleasedModel.Enqueue(ReleasedModel);
                }
            }
        }

        // The model that was being prepared when the player left is never asked for again. It would keep its whole file, and the images of the others.
        private void DropUnwantedPreparation(LifeSimRenderResources Resources)
        {
            if (Resources.PendingBuilding == null || !Resources.PendingBuilding.IsCompleted || SetShownModel.Contains(Resources.PendingBuildingPath))
            {
                UnwantedModel = null;
                return;
            }

            if (UnwantedModel != Resources.PendingBuildingPath)
            {
                UnwantedModel = Resources.PendingBuildingPath;
                return;
            }

            UnwantedModel = null;
            Resources.PendingBuilding = null;
            Resources.PendingBuildingPath = null;
            HasLeftImages = true;
        }

        private static bool IsLeft(Vector3 Place, IList<Vector3> Eyes)
        {
            foreach (Vector3 Eye in Eyes)
            {
                float DistanceX = Eye.X - Place.X;
                float DistanceZ = Eye.Z - Place.Z;
                if (DistanceX * DistanceX + DistanceZ * DistanceZ < ReleaseReach * ReleaseReach)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
