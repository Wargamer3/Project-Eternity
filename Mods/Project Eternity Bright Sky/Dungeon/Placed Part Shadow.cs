using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The shadow of a part placed on a town's map (CMapObject::DrawShade, DrawShadow): its shade, a mesh laid where the part always darkens the
    /// map, and its shadow model, dropped away from the light onto a plane below the part. The objects of the part that are switched off cast
    /// none. What was built is kept until the light, the part or its objects change.
    /// </summary>
    public class PlacedPartShadow
    {
        /// <summary>
        /// CMapObject::Initialize's shadow_offset: how far below the part its shadow ends.
        /// </summary>
        public const float ShadowDrop = 8f;

        /// <summary>
        /// Either is null for a part without one.
        /// </summary>
        private readonly ScenePartMesh Shadow;
        private readonly ScenePartMesh Shade;

        private readonly List<bool> ListShadowPieceShown;
        private readonly List<bool> ListShadePieceShown;
        private readonly List<Vector3> ListVolumeCorner;
        private readonly List<Vector3> ListShadeCorner;
        private Matrix VolumeWorld;
        private Vector3 VolumeDirection;
        private Matrix ShadeWorld;

        public PlacedPartShadow(ScenePartMesh Shadow, ScenePartMesh Shade)
        {
            this.Shadow = Shadow;
            this.Shade = Shade;
            ListShadowPieceShown = new List<bool>();
            ListShadePieceShown = new List<bool>();
            ListVolumeCorner = new List<Vector3>();
            ListShadeCorner = new List<Vector3>();
            VolumeWorld = Matrix.Identity;
            VolumeDirection = Vector3.Zero;
            ShadeWorld = Matrix.Identity;
        }

        /// <summary>
        /// Adds the shade and the shadow of PartModel where it stands, the light falling along Direction, to those the next draw shows.
        /// </summary>
        public void AddTo(DungeonShadows Shadows, PlacedPartModel PartModel, Vector3 Direction)
        {
            if (Shade != null)
            {
                bool HasChanged = UpdateShownPieces(Shade, PartModel, ListShadePieceShown);
                if (HasChanged || ShadeWorld != PartModel.World)
                {
                    ShadeWorld = PartModel.World;
                    ListShadeCorner.Clear();
                    AddCorners(Shade, ListShadePieceShown, ShadeWorld, ListShadeCorner);
                }

                Shadows.AddShade(ListShadeCorner);
            }

            if (Shadow != null)
            {
                bool HasChanged = UpdateShownPieces(Shadow, PartModel, ListShadowPieceShown);
                if (HasChanged || VolumeWorld != PartModel.World || VolumeDirection != Direction)
                {
                    VolumeWorld = PartModel.World;
                    VolumeDirection = Direction;
                    List<Vector3> ListCorner = new List<Vector3>();
                    AddCorners(Shadow, ListShadowPieceShown, VolumeWorld, ListCorner);
                    ListVolumeCorner.Clear();
                    DungeonShadows.AddFarSidePrisms(ListCorner, Direction, VolumeWorld.Translation.Y - ShadowDrop, ListVolumeCorner);
                }

                Shadows.AddVolume(ListVolumeCorner);
            }
        }

        /// <summary>
        /// Which pieces of Mesh the part shows now; whether that changed.
        /// </summary>
        private static bool UpdateShownPieces(ScenePartMesh Mesh, PlacedPartModel PartModel, List<bool> ListPieceShown)
        {
            bool HasChanged = false;
            for (int P = 0; P < Mesh.ListPieceName.Count; ++P)
            {
                bool IsShown = true;
                foreach (string ObjectName in Mesh.ListPieceName[P])
                {
                    if (PartModel.IsObjectHidden(ObjectName))
                    {
                        IsShown = false;
                        break;
                    }
                }

                if (P >= ListPieceShown.Count)
                {
                    ListPieceShown.Add(IsShown);
                    HasChanged = true;
                }
                else if (ListPieceShown[P] != IsShown)
                {
                    ListPieceShown[P] = IsShown;
                    HasChanged = true;
                }
            }

            return HasChanged;
        }

        private static void AddCorners(ScenePartMesh Mesh, List<bool> ListPieceShown, Matrix World, List<Vector3> ListCorner)
        {
            for (int P = 0; P < Mesh.ListPieceCorner.Count; ++P)
            {
                if (!ListPieceShown[P])
                {
                    continue;
                }

                foreach (Vector3 Corner in Mesh.ListPieceCorner[P])
                {
                    ListCorner.Add(Vector3.Transform(Corner, World));
                }
            }
        }
    }
}
