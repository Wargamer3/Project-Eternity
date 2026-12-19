using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Places a pack of bestiary creatures in a grid around a point, five feet apart, for a test fight. The creatures are not town
    // residents: the world does not save them, and undo takes them out again.
    internal sealed class CreaturePackEdit : WorldEdit
    {
        readonly NavMapGameManager Manager;
        readonly string EntryPath;
        readonly Vector3 Center;
        readonly int PackSize;
        readonly List<PlayerCharacter> ListCreature;
        MapInfo Home;
        bool Placed;

        internal CreaturePackEdit(NavMapGameManager Manager, string EntryPath, Vector3 Center, int PackSize)
            : base(EntryPath)
        {
            this.Manager = Manager;
            this.EntryPath = EntryPath;
            this.Center = Center;
            this.PackSize = PackSize;
            ListCreature = new List<PlayerCharacter>();
        }

        internal override bool Switch()
        {
            if (Placed)
            {
                foreach (PlayerCharacter PlacedCreature in ListCreature)
                {
                    PlacedCreature.Movement.ResidentChunk.Drop(PlacedCreature);
                    if (PlacedCreature.Movement.BodyPhysics != null)
                    {
                        PlacedCreature.Movement.BodyPhysics.Release(PlacedCreature);
                    }
                }
                Placed = false;
                return true;
            }

            bool FirstPlacement = Home == null;
            if (FirstPlacement)
            {
                Home = ChunkCross.At(Center.X, Center.Y);
                if (Home == null)
                {
                    Home = WorldStream.ChunkAt(ConvertCell(Center.X), ConvertCell(Center.Y), true);
                }
                if (Home == null || Home.Kind == GroundKind.None)
                {
                    Home = null;
                    return false;
                }

                BestiaryEntry Entry = new BestiaryEntry(EntryPath);
                for (int C = 0; C < PackSize; C++)
                {
                    PlayerCharacter Creature = new PlayerCharacter(Entry, Manager.Content, Manager, Home);
                    Creature.AI.AIControlled = true;
                    Creature.Movement.Body.CanJump = true;
                    Creature.Movement.Body.CanWallRun = true;
                    ListCreature.Add(Creature);
                }
            }

            int Columns = Convert.ToInt32(Math.Ceiling(Math.Sqrt(PackSize)));
            float Spacing = PracticeMath.ToUnits(5f);
            Vector3 Corner = new Vector3(Center.X - Home.MapMapContainer.OffsetX, Center.Y - Home.MapMapContainer.OffsetY, Center.Z);
            Corner.X -= (Columns - 1) * Spacing * .5f;
            Corner.Y -= ((PackSize - 1) / Columns) * Spacing * .5f;
            for (int C = 0; C < ListCreature.Count; C++)
            {
                PlayerCharacter Creature = ListCreature[C];
                Vector3 Spot = new Vector3(Corner.X + (C % Columns) * Spacing, Corner.Y + (C / Columns) * Spacing, Center.Z);
                if (Home.Heights != null)
                {
                    Spot.Z = HeightField.Stand(Home, Spot.X, Spot.Y);
                }
                Home.Adopt(Creature);
                Creature.Movement.SetPosition(Spot);
                if (FirstPlacement)
                {
                    Creature.AI.SeedBelief();
                    Creature.Init();
                }
            }
            Placed = true;
            return true;
        }

        static int ConvertCell(float Position)
        {
            return Convert.ToInt32(Math.Floor(Position / WorldStream.Slot.ChunkSize));
        }
    }
}
