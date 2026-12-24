using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fixed part of a town, interior or scene map as its scripts hold it (CMapParts under _HOBJ_FIXPARTS and _HOBJ_INTERIORPARTS): the whole
    /// part, moved, turned, scaled or hidden, as the Turtle that sinks in Queens' harbour, or one of its frames, as the Turtle's lid and its
    /// two ramps. Its models follow, and so does what it put on the floor's collision.
    /// </summary>
    public class DungeonMapPart
    {
        /// <summary>
        /// The part's models: its own, its water and its ripples, those it has.
        /// </summary>
        public readonly List<PlacedPartModel> ListModel;
        private readonly Dictionary<string, DungeonMapPartFrame> DicFrame;
        private readonly DungeonScenePart ScenePart;

        /// <summary>
        /// The collision and camera triangles the part has on the floor.
        /// </summary>
        private readonly List<CollisionTriangle> ListTriangle;
        private readonly List<CollisionTriangle> ListCameraTriangle;

        /// <summary>
        /// The part's collision models, read once a script first moves something of it.
        /// </summary>
        private DungeonCollisionMesh Mesh;
        private DungeonCollisionMesh CameraMesh;
        private bool HasReadMeshes;

        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;
        public bool IsShown;

        public DungeonMapPart(DungeonGroundPlace Place, DungeonScenePart ScenePart, GeoramaPartView View)
        {
            this.ScenePart = ScenePart;
            Position = Place.Position;
            Rotation = Place.Rotation;
            Scale = Vector3.One;
            IsShown = true;
            ListModel = new List<PlacedPartModel>();
            DicFrame = new Dictionary<string, DungeonMapPartFrame>();
            ListTriangle = View.ListTriangle;
            ListCameraTriangle = View.ListCameraTriangle;
            Mesh = null;
            CameraMesh = null;
            HasReadMeshes = false;
        }

        public void AddModel(PlacedPartModel NewModel)
        {
            if (NewModel != null)
            {
                ListModel.Add(NewModel);
            }
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                * Matrix.CreateTranslation(Position);
        }

        /// <summary>
        /// The frame a script names, by its name before "__"; made when AddsFrame asks, null when no script touched it otherwise.
        /// </summary>
        private DungeonMapPartFrame GetFrame(string FrameName, bool AddsFrame)
        {
            string BaseName = DungeonCollisionMesh.GetBaseName(FrameName);
            DungeonMapPartFrame FoundFrame;
            if (!DicFrame.TryGetValue(BaseName, out FoundFrame))
            {
                FoundFrame = null;
                if (AddsFrame)
                {
                    FoundFrame = new DungeonMapPartFrame();
                    DicFrame.Add(BaseName, FoundFrame);
                }
            }

            return FoundFrame;
        }

        /// <summary>
        /// get_obj_pos: the whole part's place on the map, or what was added to the frame's own place, 0 before any script.
        /// </summary>
        public Vector3 GetPosition(string FrameName)
        {
            if (FrameName.Length == 0)
            {
                return Position;
            }

            DungeonMapPartFrame ActiveFrame = GetFrame(FrameName, false);
            if (ActiveFrame == null)
            {
                return Vector3.Zero;
            }

            return ActiveFrame.Offset;
        }

        /// <summary>
        /// get_obj_rot: the whole part's turn, or the frame's as the scripts set it, 0 before any.
        /// </summary>
        public Vector3 GetRotation(string FrameName)
        {
            if (FrameName.Length == 0)
            {
                return Rotation;
            }

            DungeonMapPartFrame ActiveFrame = GetFrame(FrameName, false);
            if (ActiveFrame == null)
            {
                return Vector3.Zero;
            }

            return ActiveFrame.Rotation;
        }

        /// <summary>
        /// get_obj_world_pos: where the part, or its frame, stands on the map; false for a frame its models do not hold.
        /// </summary>
        public bool GetWorldPosition(string FrameName, out Vector3 WorldPosition)
        {
            WorldPosition = Position;
            if (FrameName.Length == 0)
            {
                return true;
            }

            foreach (PlacedPartModel ActiveModel in ListModel)
            {
                Matrix ObjectWorld;
                if (ActiveModel.UseNode(FrameName) && ActiveModel.GetObjectWorld(FrameName, out ObjectWorld))
                {
                    WorldPosition = ObjectWorld.Translation;
                    return true;
                }
            }

            return false;
        }

        public void SetPosition(string FrameName, Vector3 NewPosition, DungeonCollision Collision, DungeonCollision CameraCollision)
        {
            if (GetPosition(FrameName) == NewPosition)
            {
                return;
            }

            if (FrameName.Length == 0)
            {
                Position = NewPosition;
            }
            else
            {
                GetFrame(FrameName, true).Offset = NewPosition;
            }

            Update(FrameName, Collision, CameraCollision);
        }

        public void SetRotation(string FrameName, Vector3 NewRotation, DungeonCollision Collision, DungeonCollision CameraCollision)
        {
            if (GetRotation(FrameName) == NewRotation)
            {
                return;
            }

            if (FrameName.Length == 0)
            {
                Rotation = NewRotation;
            }
            else
            {
                GetFrame(FrameName, true).Rotation = NewRotation;
            }

            Update(FrameName, Collision, CameraCollision);
        }

        public void SetScale(string FrameName, Vector3 NewScale, DungeonCollision Collision, DungeonCollision CameraCollision)
        {
            if (FrameName.Length == 0)
            {
                Scale = NewScale;
            }
            else
            {
                GetFrame(FrameName, true).Scale = NewScale;
            }

            Update(FrameName, Collision, CameraCollision);
        }

        /// <summary>
        /// obj_draw: the whole part (draw_on, which also takes its collision away) or its frame drawn and standing, or neither.
        /// </summary>
        public void SetShown(string FrameName, bool IsNowShown, DungeonCollision Collision, DungeonCollision CameraCollision)
        {
            if (FrameName.Length == 0)
            {
                IsShown = IsNowShown;
            }
            else
            {
                GetFrame(FrameName, true).IsShown = IsNowShown;
            }

            Update(FrameName, Collision, CameraCollision);
        }

        /// <summary>
        /// All a script sets on the whole part (no FrameName) or on a frame, as it is now.
        /// </summary>
        public DungeonMapPartFrame GetState(string FrameName)
        {
            DungeonMapPartFrame State = new DungeonMapPartFrame();
            State.Offset = GetPosition(FrameName);
            State.Rotation = GetRotation(FrameName);
            if (FrameName.Length == 0)
            {
                State.Scale = Scale;
                State.IsShown = IsShown;
                return State;
            }

            DungeonMapPartFrame ActiveFrame = GetFrame(FrameName, false);
            if (ActiveFrame != null)
            {
                State.Scale = ActiveFrame.Scale;
                State.IsShown = ActiveFrame.IsShown;
            }

            return State;
        }

        /// <summary>
        /// Sets all of it at once.
        /// </summary>
        public void SetState(string FrameName, DungeonMapPartFrame State, DungeonCollision Collision, DungeonCollision CameraCollision)
        {
            if (FrameName.Length == 0)
            {
                Position = State.Offset;
                Rotation = State.Rotation;
                Scale = State.Scale;
                IsShown = State.IsShown;
            }
            else
            {
                DungeonMapPartFrame ActiveFrame = GetFrame(FrameName, true);
                ActiveFrame.Offset = State.Offset;
                ActiveFrame.Rotation = State.Rotation;
                ActiveFrame.Scale = State.Scale;
                ActiveFrame.IsShown = State.IsShown;
            }

            Update(FrameName, Collision, CameraCollision);
        }

        /// <summary>
        /// What a frame hangs from in the world, and its own place there; false for a frame the part's models do not hold.
        /// </summary>
        public bool GetHolder(string FrameName, out Matrix HolderWorld, out Vector3 OwnPlace)
        {
            HolderWorld = Matrix.Identity;
            OwnPlace = Vector3.Zero;
            foreach (PlacedPartModel ActiveModel in ListModel)
            {
                if (ActiveModel.UseNode(FrameName) && ActiveModel.GetObjectHolder(FrameName, out HolderWorld, out OwnPlace))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The models and the collision take what the scripts last set on the whole part (no FrameName) or on a frame.
        /// </summary>
        private void Update(string FrameName, DungeonCollision Collision, DungeonCollision CameraCollision)
        {
            Matrix World = GetWorld();
            foreach (PlacedPartModel ActiveModel in ListModel)
            {
                if (FrameName.Length == 0)
                {
                    ActiveModel.World = World;
                    ActiveModel.IsPartHidden = !IsShown;
                }
                else if (ActiveModel.UseNode(FrameName))
                {
                    DungeonMapPartFrame ActiveFrame = GetFrame(FrameName, true);
                    ActiveModel.SetObjectOffset(FrameName, ActiveFrame.Offset);
                    ActiveModel.SetObjectRotation(FrameName, ActiveFrame.Rotation);
                    ActiveModel.SetObjectScale(FrameName, ActiveFrame.Scale);
                    ActiveModel.SetObjectShown(FrameName, ActiveFrame.IsShown);
                }
            }

            if (ScenePart == null)
            {
                return;
            }

            if (!HasReadMeshes)
            {
                HasReadMeshes = true;
                if (ScenePart.ArrayCollisionMesh != null)
                {
                    Mesh = new DungeonCollisionMesh(ScenePart.ArrayCollisionMesh);
                }

                if (ScenePart.ArrayCameraMesh != null)
                {
                    CameraMesh = new DungeonCollisionMesh(ScenePart.ArrayCameraMesh);
                }
            }

            UpdateCollision(FrameName, Mesh, ListTriangle, Collision, World);
            UpdateCollision(FrameName, CameraMesh, ListCameraTriangle, CameraCollision, World);
        }

        private void UpdateCollision(string FrameName, DungeonCollisionMesh PartMesh, List<CollisionTriangle> ListPartTriangle, DungeonCollision PartCollision, Matrix World)
        {
            if (PartMesh == null || (FrameName.Length > 0 && PartMesh.FindObject(DungeonCollisionMesh.GetBaseName(FrameName)) < 0))
            {
                return;
            }

            PartCollision.RemoveTriangles(ListPartTriangle);
            ListPartTriangle.Clear();
            if (IsShown)
            {
                ListPartTriangle.AddRange(PartCollision.AddRemovableMesh(PartMesh.GetPosedMesh(DicFrame), World));
            }
        }
    }
}
