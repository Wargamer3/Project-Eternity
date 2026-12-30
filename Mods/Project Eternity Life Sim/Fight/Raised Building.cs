using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something a spell raised in the world, that goes away with the spell. No save holds it.
    public sealed class RaisedBuilding : SpellTrace
    {
        private readonly PlayerCharacter SpellUser;
        private readonly Structure RaisedStructure;
        private readonly Vector2 Middle;
        private readonly Vector2 Half;
        private readonly float Angle;
        // It vanishes once the user of the spell went in and came out.
        private readonly bool EndsWhenLeft;
        private bool WasEntered;
        private bool IsLeft;
        private readonly List<ClearedGround> ListClearedGround;

        public RaisedBuilding(PlayerCharacter SpellUser, string BuildingName, SpellBuildingPlan Plan, SpellBuildingSite Site, bool EndsWhenLeft)
        {
            this.SpellUser = SpellUser;
            this.EndsWhenLeft = EndsWhenLeft;
            Middle = Site.Middle;
            Half = Plan.Half;
            Angle = Site.Angle;
            Plan.Turn(Site.Angle, Site.Level);
            Vector2 Along = new Vector2(System.MathF.Cos(Angle), System.MathF.Sin(Angle));
            Vector2 Origin = Middle - Along * Plan.Middle.X - new Vector2(-Along.Y, Along.X) * Plan.Middle.Y;
            RaisedStructure = WorldStream.Structures.AddUnsaved(Origin.X, Origin.Y, Plan.ListBuilding, Plan.ListFurniture, BuildingName);
            // No file could bring its pieces back: they stay however far one goes.
            RaisedStructure.Revision++;
            ListClearedGround = new List<ClearedGround>();
            if (Plan.ListBuilding.Count > 0)
            {
                ClearGround();
            }
        }

        // No plant grows through its floor.
        private void ClearGround()
        {
            float Reach = Half.Length();
            float ChunkSize = WorldStream.Slot.ChunkSize;
            foreach (MapInfo Chunk in ChunkCross.Maps)
            {
                Vector3 Shift = ChunkOrigin.Shift(Chunk);
                Vector2 LocalMiddle = Middle - new Vector2(Shift.X, Shift.Z);
                bool IsNear = LocalMiddle.X > -Reach && LocalMiddle.Y > -Reach && LocalMiddle.X < ChunkSize + Reach && LocalMiddle.Y < ChunkSize + Reach;
                if (IsNear)
                {
                    ListClearedGround.Add(new ClearedGround(Chunk, LocalMiddle, Half, Angle));
                }
            }
        }

        public override void Follow()
        {
            if (!EndsWhenLeft)
            {
                return;
            }

            if (SpellBuildingSite.IsInside(ArenaGround.GetWorldPosition(SpellUser), Middle, Half, Angle))
            {
                WasEntered = true;
            }
            else if (WasEntered)
            {
                IsLeft = true;
            }
        }

        public override bool IsLost()
        {
            return IsLeft || !IsStanding();
        }

        // False once the world it stood in is closed, which takes the pieces apart.
        private bool IsStanding()
        {
            return RaisedStructure.Alive && RaisedStructure.Furniture.Count > 0 && RaisedStructure.Furniture[0].Structure == RaisedStructure;
        }

        public override void End()
        {
            if (!IsStanding())
            {
                return;
            }

            foreach (FurnitureItem Piece in new List<FurnitureItem>(RaisedStructure.Furniture))
            {
                FurnitureUse.ReleaseAll(Piece);
            }

            WorldStream.Structures.RemoveEmptyStructure(RaisedStructure);
            foreach (ClearedGround EndedGround in ListClearedGround)
            {
                EndedGround.GrowBack();
            }
        }
    }
}
