using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The people a selected piece of furniture belongs to right now: who sits on it, who uses or reserved it, a door leaf's opener and
    // a counter's innkeeper included, and the reservations left behind by an action that is no longer running. The editor lists them
    // so a busy seat, a stuck door or a held counter can be traced to its character.
    sealed class PieceUsers
    {
        public readonly List<PlayerCharacter> ListPeople;
        public readonly List<string> ListRoles;
        FurnitureItem Piece;
        MapInfo Chunk;

        public PieceUsers()
        {
            ListPeople = new List<PlayerCharacter>();
            ListRoles = new List<string>();
        }

        // Lists the users of the piece, or nobody when no single piece of furniture is selected.
        public void Refresh(FurnitureItem SelectedPiece, MapInfo SelectedChunk)
        {
            Piece = SelectedPiece;
            Chunk = SelectedChunk;
            ListPeople.Clear();
            ListRoles.Clear();
            if (Piece == null)
            {
                return;
            }
            foreach (MapInfo Loaded in WorldStream.ByCoord.Values)
            {
                foreach (PlayerCharacter ActiveBody in Loaded.People)
                {
                    SeatMotion Seating = ActiveBody.Movement.Seating;
                    if (Seating.Active && Seating.Chair != null && Seating.Chair.Furniture == Piece)
                    {
                        AddUser(ActiveBody, "sitting");
                    }
                }
            }
            foreach (LifeSimStep Holder in Piece.Reservations)
            {
                if (!Holder.ReservationCurrent)
                {
                    AddUser(Holder.Owner, "old reservation from " + Holder.ActionName);
                }
                else if (Holder.UsingFurniture && Piece.Kind == BoxKind.DoorLeaf)
                {
                    AddUser(Holder.Owner, "opening the door");
                }
                else if (Holder.UsingFurniture)
                {
                    AddUser(Holder.Owner, "using it for " + Holder.ActionName);
                }
                else
                {
                    AddUser(Holder.Owner, "reserved for " + Holder.ActionName);
                }
            }
            if (TavernLife.ServesDrinks(Piece.Interaction))
            {
                PlayerCharacter Keeper = TavernLife.InnkeeperAt(Piece);
                if (Keeper != null)
                {
                    AddUser(Keeper, "serving at the counter");
                }
            }
        }

        void AddUser(PlayerCharacter Person, string Role)
        {
            if (Person == null)
            {
                return;
            }
            for (int P = 0; P < ListPeople.Count; P++)
            {
                if (ListPeople[P] == Person && ListRoles[P] == Role)
                {
                    return;
                }
            }
            ListPeople.Add(Person);
            ListRoles.Add(Role);
        }

        public string GetLabel(int Index)
        {
            return ListPeople[Index].Name + " - " + ListRoles[Index];
        }

        // A line from the piece to each user with the user's name. Old reservations are orange.
        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            if (Piece == null || ListPeople.Count == 0)
            {
                return;
            }
            Vector3 PieceTop = ChunkOrigin.ModelWorld(ChunkOrigin.PieceToChunk(Chunk, Piece, Piece.Position), ChunkOrigin.Shift(Chunk)) + new Vector3(0f, Piece.Height, 0f);
            for (int P = 0; P < ListPeople.Count; P++)
            {
                PlayerCharacter Person = ListPeople[P];
                MapInfo Here = Person.SharedMapContex.CurrentMapInfo;
                if (Here == null)
                {
                    continue;
                }
                Vector3 Head = ChunkOrigin.ModelWorld(Person.Position, ChunkOrigin.Shift(Here)) + new Vector3(0f, 2f * PracticeMath.UnitsPerMeter, 0f);
                Color Ink = Color.LightGreen;
                if (ListRoles[P].StartsWith("old", StringComparison.Ordinal))
                {
                    Ink = Color.Orange;
                }
                Ring.DrawSegment(Batch, PieceTop, Head, Ink);
                Ring.Draw(Batch, Head, 6f, Ink);
                Ring.DrawLabel(Batch, Head + new Vector3(0f, 12f, 0f), GetLabel(P), Ink);
            }
        }
    }
}
