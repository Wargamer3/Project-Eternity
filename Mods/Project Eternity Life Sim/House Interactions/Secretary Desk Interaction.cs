using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the catalog, the drawing and the desk's capability share about the secretary desk.
    /// </summary>
    public static class SecretaryDeskInteraction
    {
        public const string DeskName = "Hearthvale Secretary Desk";
        internal const string MotionName = "Open Cabinet";

        internal static float Opening(FurnitureItem Desk)
        {
            if (Desk == null || Desk.Interaction != DeskName)
            {
                return -1f;
            }
            if (Desk.DeskOpening >= 0f)
            {
                return Desk.DeskOpening;
            }
            if (Desk.Open)
            {
                return 1f;
            }
            return 0f;
        }
    }

    public sealed class SecretaryDeskMotion : LifeSimStep
    {
        const float Duration = .6f;
        readonly FurnitureItem Desk;
        readonly MapInfo Map;
        readonly bool Open;
        float Elapsed;
        bool Moving;

        public SecretaryDeskMotion(PlayerCharacter Owner, FurnitureItem Desk, MapInfo Map, string Label, bool Open)
            : base(Label, Owner, Duration)
        {
            this.Desk = Desk;
            this.Map = Map;
            this.Open = Open;
        }

        protected override bool CanUseFurniture(FurnitureItem Furniture)
        {
            return Furniture.Open != Open && (!Open || HasOpenSpace());
        }

        bool HasOpenSpace()
        {
            Vector3 Position = ChunkOrigin.PieceToChunk(Map, Desk, Desk.Position);
            MapInfo.PieceSelection Selection = Map.SelectPieces(Position);
            if (Selection == null)
            {
                return false;
            }

            foreach (BoxVolume OpenPart in Desk.OpenCollisionVolumes())
            {
                foreach (FurnitureItem Obstacle in Selection.Furniture)
                {
                    if (Obstacle != Desk && Obstacle.BlocksBody() && BuildPlan.VolumesOverlap(OpenPart, Obstacle.Body))
                    {
                        return false;
                    }
                }
                foreach (BuildingItem Obstacle in Selection.Buildings)
                {
                    if (Obstacle.BlocksBody() && BuildPlan.VolumesOverlap(OpenPart, Obstacle.Body))
                    {
                        return false;
                    }
                }

                BoxVolume PartInChunk = OpenPart;
                PartInChunk.Position = ChunkOrigin.PieceToChunk(Map, Desk, OpenPart.Position);
                foreach (PlayerCharacter NearbyPerson in Map.People)
                {
                    BoxVolume Person = new BoxVolume();
                    Person.Position = NearbyPerson.Position;
                    Person.Width = 2f * PhysicsManager.CharacterRadius;
                    Person.Length = Person.Width;
                    Person.Height = PhysicsManager.CharacterLength;
                    if (BuildPlan.VolumesOverlap(PartInChunk, Person))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        protected override bool AdvanceUse(GameTime Time)
        {
            Moving = true;
            Elapsed = System.MathF.Min(Duration, Elapsed + System.Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
            float Progress = MathHelper.SmoothStep(0f, 1f, Elapsed / Duration);
            if (Open)
            {
                Desk.DeskOpening = Progress;
            }
            else
            {
                Desk.DeskOpening = 1f - Progress;
            }
            return Elapsed < Duration;
        }

        public override bool Update(GameTime Time)
        {
            bool Active = base.Update(Time);
            if (!Active)
            {
                EndMotion();
            }
            return Active;
        }

        protected override void OnFinished()
        {
            Desk.Open = Open;
            Desk.Moved();
            BuildingZones.Refresh(Map);
            LifeKnowledge.ShareFurnitureState(Owner, Map, Desk);
        }

        public override void OnCancel()
        {
            EndMotion();
            base.OnCancel();
        }

        void EndMotion()
        {
            if (Moving)
            {
                Desk.DeskOpening = -1f;
                Moving = false;
            }
        }

        protected override AutomatedAction Copy()
        {
            return new SecretaryDeskMotion(Owner, Desk, Map, ActionName, Open);
        }
    }
}
