using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CGeoStone: the stone of a floor that remembers the past of its village. It stands on its pedestal, floating up and down, until event 1130
    /// (DNG_EVENT_GEOSTONE) takes it.
    /// </summary>
    public class ActionGeoStone
    {
        public const string PackPath = "effect/giostone.chr";

        /// <summary>
        /// The pedestal's part of the floor's map (gio_parts).
        /// </summary>
        private const string PartName = "p01_gio";
        private const string LoopMotion = "ループ";
        private const float WayInDistance = 320f;
        private const float PutAreaRadius = 40f;
        private const float FloatHeight = 20f;
        private const float FloatReach = 3f;
        private const float FloatStep = MathHelper.Pi / 60f;
        private const float EventRadius = 30f;
        private const float DrawDistance = 1000f;
        private const int PlaceTries = 200;

        private StoryEventCharacter _Character;
        private readonly List<DungeonCollisionMesh> ListPartMesh;
        private readonly List<Matrix> ListPartMeshLocal;
        private readonly List<CollisionTriangle> ListCollisionTriangle;
        private DungeonCollision Collision;
        private bool IsOnFloor;
        private bool IsFloating;
        private float FloatAngle;

        public ActionGeoStone()
        {
            ListPartMesh = new List<DungeonCollisionMesh>();
            ListPartMeshLocal = new List<Matrix>();
            ListCollisionTriangle = new List<CollisionTriangle>();
            _Character = null;
            Collision = null;
            IsOnFloor = false;
            IsFloating = false;
            FloatAngle = 0f;
        }

        public StoryEventCharacter Character
        {
            get
            {
                return _Character;
            }
        }

        public void SetCharacter(StoryEventCharacter NewCharacter)
        {
            _Character = NewCharacter;
            if (_Character != null)
            {
                _Character.IsActive = true;
                _Character.SetShadow(false);
                _Character.SetMotion(LoopMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
            }
        }

        /// <summary>
        /// Another floor, without its stone.
        /// </summary>
        public void Clear()
        {
            ListPartMesh.Clear();
            ListPartMeshLocal.Clear();
            ListCollisionTriangle.Clear();
            Collision = null;
            IsOnFloor = false;
        }

        /// <summary>
        /// AutoSetTreasure's geostone: a flat place more than 320 from the way in and 40 from the treasure boxes and the circles, before the
        /// random stones look for theirs.
        /// </summary>
        public void Place(ActionMonsters Monsters, GridFloor Floor, ActionTreasureBoxes TreasureBoxes, ActionRandomCircles RandomCircles)
        {
            if (_Character == null)
            {
                return;
            }

            for (int T = 0; T < PlaceTries; ++T)
            {
                Vector3 PlacePosition;
                if (!Monsters.SearchFlatPosition(Floor, out PlacePosition))
                {
                    return;
                }

                if (Vector3.Distance(Floor.StartPosition, PlacePosition) > WayInDistance && TreasureBoxes.CheckArea(PlacePosition, PutAreaRadius)
                    && RandomCircles.CheckArea(PlacePosition, PutAreaRadius))
                {
                    Put(Floor, PlacePosition + new Vector3(0f, FloatHeight, 0f));
                    return;
                }
            }
        }

        private void Put(GridFloor Floor, Vector3 PlacePosition)
        {
            Collision = Floor.Collision;
            Floor.GetPartPieces(PartName, new List<string>(), new List<Matrix>(), ListPartMesh, ListPartMeshLocal);
            for (int M = 0; M < ListPartMesh.Count; ++M)
            {
                ListCollisionTriangle.AddRange(Collision.AddRemovableMesh(ListPartMesh[M], ListPartMeshLocal[M] * Matrix.CreateTranslation(PlacePosition)));
            }

            _Character.SetParent(null, string.Empty);
            _Character.SetPosition(PlacePosition);
            _Character.SetRotation(Vector3.Zero);
            _Character.Scale = Vector3.One;
            _Character.IsShown = true;
            FloatAngle = 0f;
            IsFloating = true;
            IsOnFloor = true;
        }

        /// <summary>
        /// _GEOSTONE_SET_FLAG(0): the stone leaves the floor and no longer blocks the way.
        /// </summary>
        public void Remove()
        {
            IsOnFloor = false;
            if (Collision != null)
            {
                Collision.RemoveTriangles(ListCollisionTriangle);
                ListCollisionTriangle.Clear();
            }
        }

        /// <summary>
        /// _GEOSTONE_ANIME_OFF: the stone stays still, drawn from any distance.
        /// </summary>
        public void StopFloating()
        {
            IsFloating = false;
        }

        /// <summary>
        /// _GEOSTONE_SET_REFERENCE: the stone hangs from a frame of who takes it.
        /// </summary>
        public void HangFrom(StoryEventObject Holder, string NodeName)
        {
            if (_Character != null)
            {
                _Character.SetParent(Holder, NodeName);
            }
        }

        public void Release()
        {
            HangFrom(null, string.Empty);
        }

        /// <summary>
        /// CheckObjectPutArea's geostone: false when it stands closer than Radius.
        /// </summary>
        public bool CheckArea(Vector3 Position, float Radius)
        {
            return !IsOnFloor || Vector3.Distance(_Character.GetPosition(), Position) >= Radius;
        }

        /// <summary>
        /// CheckEvent: whether someone at Position can take it.
        /// </summary>
        public bool CheckEvent(Vector3 Position)
        {
            return IsOnFloor && Vector3.Distance(_Character.GetPosition() - new Vector3(0f, FloatHeight, 0f), Position) <= EventRadius;
        }

        /// <summary>
        /// The stone for the mini map's marks.
        /// </summary>
        public void GetPositions(List<Vector3> ListPosition)
        {
            ListPosition.Clear();
            if (IsOnFloor)
            {
                ListPosition.Add(_Character.GetPosition());
            }
        }

        /// <summary>
        /// GeoStep, once a tick.
        /// </summary>
        public void Step(ActionSounds Sounds)
        {
            if (IsOnFloor)
            {
                _Character.Step(Sounds);
                FloatAngle = MathHelper.WrapAngle(FloatAngle + FloatStep);
            }
        }

        /// <summary>
        /// GeoDraw: the stone rises and falls only where it is drawn.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            Vector3 PlayerPosition)
        {
            if (!IsOnFloor)
            {
                return;
            }

            if (!IsFloating)
            {
                _Character.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
                return;
            }

            Vector3 HomePosition = _Character.GetPosition();
            if (Vector3.Distance(PlayerPosition, HomePosition) < DrawDistance)
            {
                _Character.SetPosition(HomePosition + new Vector3(0f, FloatReach * (float)Math.Sin(FloatAngle), 0f));
                _Character.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
                _Character.SetPosition(HomePosition);
            }
        }
    }
}
