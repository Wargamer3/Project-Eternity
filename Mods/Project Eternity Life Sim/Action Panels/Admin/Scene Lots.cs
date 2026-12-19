using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SceneLots
    {
        internal enum Modes { Off, Pick, Edit, First, Edge, Width, Entrance, Corner, Name, Price }

        internal BuildingZone Lot;
        internal Modes Mode;
        internal string Text;
        internal string Hint;
        readonly WorldEditHistory History;
        bool Creating;
        Structure ExistingHouse;
        bool ReplaceText;
        Vector2 First;
        Vector2 Second;
        Vector2 Opposite;
        int RectangleIndex;
        Point CornerPress;
        LotRect Preview;
        bool Valid;

        internal SceneLots(WorldEditHistory History)
        {
            this.History = History;
        }

        internal void Close()
        {
            Mode = Modes.Off;
            Lot = null;
            Creating = false;
            ExistingHouse = null;
            Valid = false;
        }

        internal void Select(BuildingZone Selected)
        {
            Close();
            Lot = Selected;
            if (Lot == null)
            {
                Mode = Modes.Pick;
                Hint = "Click a property to select its lot.";
                return;
            }
            Mode = Modes.Edit;
            Hint = "Drag a corner to reshape the lot. Click another property to select it.";
        }

        internal void New(Structure SelectedHouse)
        {
            Close();
            Creating = true;
            if (SelectedHouse != null && SelectedHouse.Alive && SelectedHouse.Lot == null)
            {
                ExistingHouse = SelectedHouse;
            }
            Rectangle();
        }

        internal void Rectangle()
        {
            Mode = Modes.First;
            Hint = "Click the first corner, then the end of the first edge.";
            Valid = false;
        }

        internal void Entrance()
        {
            Mode = Modes.Entrance;
            Hint = "Click the approach side of a door, or the ground where visitors should arrive.";
        }

        internal void Cancel()
        {
            if (Creating || Mode == Modes.Edit || Mode == Modes.Pick)
            {
                Close();
            }
            else
            {
                Select(Lot);
            }
        }

        internal void Reconcile()
        {
            if (Lot != null && !Creating && WorldStream.Lots.Find(Lot.Id) != Lot)
            {
                Select(null);
            }
        }

        internal void Command(int Choice)
        {
            if (Lot == null || Creating)
            {
                return;
            }
            Select(Lot);
            switch (Choice)
            {
                case 0:
                    Mode = Modes.Name;
                    Text = Lot.Name;
                    ReplaceText = true;
                    Hint = "Type a name and press Enter. Esc cancels.";
                    break;

                case 1:
                    Mode = Modes.Price;
                    Text = Lot.Price.ToString();
                    ReplaceText = true;
                    Hint = "Type a nonnegative price and press Enter. Esc cancels.";
                    break;

                case 2:
                    LotEdit Access = new LotEdit("lot access", Lot);
                    Lot.Public = !Lot.Public;
                    Access.Commit(History);
                    break;

                case 3:
                    Rectangle();
                    break;

                case 4:
                    Entrance();
                    break;

                case 5:
                    LotPresenceEdit Removal = new LotPresenceEdit("delete lot", Lot, null, null);
                    if (Removal.Switch())
                    {
                        History.Add(Removal);
                        Select(null);
                        Hint = "Lot deleted. Undo restores its house and furniture.";
                    }
                    break;
            }
        }

        internal void Type(KeyboardState KeysDown, KeyboardState Previous)
        {
            bool Shift = KeysDown.IsKeyDown(Keys.LeftShift) || KeysDown.IsKeyDown(Keys.RightShift);
            foreach (Keys Key in KeysDown.GetPressedKeys())
            {
                if (Previous.IsKeyDown(Key))
                {
                    continue;
                }
                if (Key == Keys.Enter)
                {
                    int Amount = 0;
                    if ((Mode == Modes.Price && !int.TryParse(Text, out Amount)) || (Mode == Modes.Name && string.IsNullOrWhiteSpace(Text)))
                    {
                        Hint = "Enter a valid value or press Esc.";
                        return;
                    }
                    LotEdit Change = new LotEdit("lot details", Lot);
                    if (Mode == Modes.Price)
                    {
                        Lot.Price = Amount;
                    }
                    else
                    {
                        Lot.Name = Text.Trim();
                    }
                    Change.Commit(History);
                    Select(Lot);
                    return;
                }
                string Letter = "";
                if (Key >= Keys.D0 && Key <= Keys.D9)
                {
                    Letter = (Key - Keys.D0).ToString();
                }
                else if (Key >= Keys.NumPad0 && Key <= Keys.NumPad9)
                {
                    Letter = (Key - Keys.NumPad0).ToString();
                }
                else if (Mode == Modes.Name && Key >= Keys.A && Key <= Keys.Z)
                {
                    Letter = Key.ToString();
                    if (!Shift)
                    {
                        Letter = Letter.ToLowerInvariant();
                    }
                }
                else if (Mode == Modes.Name && Key == Keys.Space)
                {
                    Letter = " ";
                }
                else if (Mode == Modes.Name && Key == Keys.OemMinus)
                {
                    Letter = "-";
                }
                else if (Mode == Modes.Name && Key == Keys.OemQuotes)
                {
                    Letter = "'";
                }
                if (Key == Keys.Back || Letter.Length > 0)
                {
                    if (ReplaceText)
                    {
                        Text = "";
                        ReplaceText = false;
                    }
                    if (Key == Keys.Back && Text.Length > 0)
                    {
                        Text = Text.Substring(0, Text.Length - 1);
                    }
                    else if (Text.Length < 64)
                    {
                        Text += Letter;
                    }
                }
            }
        }

        static Vector2 Corner(LotRect Bounds, int Index)
        {
            Vector2 Offset = Bounds.Half;
            if (Index == 0 || Index == 3)
            {
                Offset.X = -Offset.X;
            }
            if (Index < 2)
            {
                Offset.Y = -Offset.Y;
            }
            return Bounds.Center + Vector2.Transform(Offset, Matrix.CreateRotationZ(Bounds.Angle));
        }

        Vector2 Origin()
        {
            if (Lot == null)
            {
                return Vector2.Zero;
            }
            return new Vector2(Convert.ToSingle(Lot.OriginX), Convert.ToSingle(Lot.OriginY));
        }

        static Vector3 Screen(Vector2 Ground, float Height, Viewport Pane, Matrix View, Matrix Lens)
        {
            MapInfo Chunk = ChunkCross.At(Ground.X, Ground.Y);
            if (Chunk != null && Chunk.Heights != null && Chunk.Heights.Sample(Ground.X - Chunk.MapMapContainer.OffsetX, Ground.Y - Chunk.MapMapContainer.OffsetY, out float Surface, out _, out _))
            {
                Height = Surface;
            }
            return Pane.Project(WorldAnchor.Render(new Vector3(Ground.X, Height, Ground.Y)), Lens, View, Matrix.Identity);
        }

        internal void Aim(Vector2 Ground)
        {
            if (Mode == Modes.Width)
            {
                Valid = LotRect.TryFromThreePoints(First, Second, Ground, out Preview);
            }
            else if (Mode == Modes.Corner)
            {
                LotRect Bounds = Lot.Rects[RectangleIndex];
                Vector2 Diagonal = Vector2.Transform(Ground - Opposite, Matrix.CreateRotationZ(-Bounds.Angle));
                Preview = new LotRect((Ground + Opposite) * .5f, new Vector2(Math.Abs(Diagonal.X), Math.Abs(Diagonal.Y)) * .5f, Bounds.Angle);
                Valid = Preview.Half.X >= .5f && Preview.Half.Y >= .5f;
            }
        }

        internal void Press(ChunkSurfaceHit Hit, Point Pointer, Viewport Pane, Matrix View, Matrix Lens)
        {
            Vector2 Ground = new Vector2(Hit.WorldPosition.X, Hit.WorldPosition.Z);
            if (Mode == Modes.Edit || Mode == Modes.Pick)
            {
                if (Lot != null)
                {
                    float Best = 121f;
                    for (int R = 0; R < Lot.Rects.Count; R++)
                    {
                        for (int C = 0; C < 4; C++)
                        {
                            Vector3 Pixel = Screen(Origin() + Corner(Lot.Rects[R], C), Lot.Level, Pane, View, Lens);
                            float Gap = Vector2.DistanceSquared(Pointer.ToVector2(), new Vector2(Pixel.X, Pixel.Y));
                            if (Pixel.Z > 0f && Pixel.Z < 1f && Gap < Best)
                            {
                                RectangleIndex = R;
                                Opposite = Origin() + Corner(Lot.Rects[R], (C + 2) % 4);
                                Mode = Modes.Corner;
                                Best = Gap;
                            }
                        }
                    }
                    if (Mode == Modes.Corner)
                    {
                        Valid = false;
                        CornerPress = Pointer;
                        Hint = "Drag the corner and release to apply. Esc cancels.";
                        return;
                    }
                }
                Select(WorldStream.Lots.At(Ground.X, Ground.Y));
            }
            else if (Mode == Modes.First)
            {
                First = Ground;
                Mode = Modes.Edge;
                Hint = "Click the other end of the edge.";
            }
            else if (Mode == Modes.Edge && Vector2.DistanceSquared(Ground, First) >= 1f)
            {
                Second = Ground;
                Mode = Modes.Width;
                Hint = "Move sideways to set the width, then click.";
            }
            else if (Mode == Modes.Width)
            {
                Aim(Ground);
                if (!Valid)
                {
                    return;
                }
                if (Creating)
                {
                    Lot = new BuildingZone();
                    Lot.OriginX = Preview.Center.X;
                    Lot.OriginY = Preview.Center.Y;
                    Lot.Name = "New lot";
                    Lot.Public = true;
                    Lot.Level = Hit.WorldPosition.Y;
                    if (TownLife.Book != null)
                    {
                        Lot.Town = TownLife.Book.At(Preview.Center.X, Preview.Center.Y);
                    }
                    Preview.Center = Vector2.Zero;
                    Lot.Rects.Add(Preview);
                    Entrance();
                }
                else
                {
                    LotEdit Change = new LotEdit("add lot rectangle", Lot);
                    Preview.Center -= Origin();
                    Lot.Rects.Add(Preview);
                    Change.Commit(History);
                    Select(Lot);
                }
                Valid = false;
            }
            else if (Mode == Modes.Entrance)
            {
                Vector3 Point = CursorGround.From(Hit.WorldPosition);
                if (Hit.Furniture != null && Hit.Furniture.Kind == BoxKind.DoorLeaf)
                {
                    Vector3 Approach = BuiltDoor.Approach(Hit.Furniture, Hit.Chunk, CursorGround.From(Hit.LocalPosition) + CursorGround.From(Hit.Normal));
                    Point = Approach + new Vector3(Hit.Chunk.MapMapContainer.OffsetX, Hit.Chunk.MapMapContainer.OffsetY, 0f);
                }
                else if (Hit.Building != null && Hit.Building.Kind == BuildingKind.Door)
                {
                    Vector3 Center = ChunkOrigin.PieceToChunk(Hit.Chunk, Hit.Building, Hit.Building.Position);
                    Vector2 Across = Vector2.UnitY;
                    if (Hit.Building.Length > Hit.Building.Width)
                    {
                        Across = Vector2.UnitX;
                    }
                    Vector2 Normal = Vector2.Transform(Across, Matrix.CreateRotationZ(Hit.Building.Angle));
                    Vector3 Near = CursorGround.From(Hit.LocalPosition) - Center;
                    if (Near.X * Normal.X + Near.Y * Normal.Y < 0f)
                    {
                        Normal = -Normal;
                    }
                    Vector2 Stand = Normal * (Math.Min(Hit.Building.Length, Hit.Building.Width) * .5f + PhysicsManager.CharacterRadius + 2f);
                    Point = Center + new Vector3(Hit.Chunk.MapMapContainer.OffsetX + Stand.X, Hit.Chunk.MapMapContainer.OffsetY + Stand.Y, 0f);
                }
                else if (Hit.Solid && Hit.Normal.Y < .6f)
                {
                    Hint = "Click a door or a walkable surface.";
                    return;
                }
                if (Creating && ExistingHouse != null && !Lot.ContainsWorld(ExistingHouse.OriginX, ExistingHouse.OriginY))
                {
                    Lot = null;
                    Rectangle();
                    Hint = "Place the first corner of a lot around the selected house. Esc cancels.";
                    return;
                }
                LotEdit Change = new LotEdit("lot entrance", Lot);
                Lot.SetDoor(Point.X, Point.Y, Point.Z);
                if (Creating)
                {
                    if (ExistingHouse != null)
                    {
                        LotPresenceEdit Creation = new LotPresenceEdit("create lot", Lot, null, ExistingHouse);
                        if (!Creation.Switch())
                        {
                            Hint = "The selected house is no longer available.";
                            Close();
                            return;
                        }
                        History.Add(Creation);
                    }
                    else
                    {
                        WorldTerrainStroke Grading = new WorldTerrainStroke(TerrainStroke.Flatten);
                        BuildingZones.Add(WorldStream.Lots, Lot, WorldStream.ByCoord.Values, Grading);
                        History.Add(new LotPresenceEdit("create lot", Lot, Grading, null));
                    }
                }
                else
                {
                    Change.Commit(History);
                }
                Select(Lot);
            }
        }

        internal void Release(bool OnGround, Point Pointer)
        {
            if (Mode != Modes.Corner)
            {
                return;
            }
            if (OnGround && Valid && Vector2.DistanceSquared(Pointer.ToVector2(), CornerPress.ToVector2()) >= 4f)
            {
                LotEdit Change = new LotEdit("reshape lot", Lot);
                Preview.Center -= Origin();
                Lot.Rects[RectangleIndex] = Preview;
                Change.Commit(History);
            }
            Select(Lot);
        }

        internal static void Line(CustomSpriteBatch Batch, Vector3 Start, Vector3 End, Color Tint)
        {
            if (Start.Z <= 0f || End.Z <= 0f || Start.Z >= 1f || End.Z >= 1f)
            {
                return;
            }
            Vector2 From = new Vector2(Start.X, Start.Y);
            Vector2 Delta = new Vector2(End.X - Start.X, End.Y - Start.Y);
            Batch.Draw(GameScreen.sprPixel, From, null, Tint, MathF.Atan2(Delta.Y, Delta.X), Vector2.Zero, new Vector2(Delta.Length(), 2f), SpriteEffects.None, 0f);
        }

        static void Outline(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, Vector2 Offset, LotRect Bounds, float Height, Color Tint)
        {
            Vector3 Last = Screen(Offset + Corner(Bounds, 3), Height, Pane, View, Lens);
            for (int C = 0; C < 4; C++)
            {
                Vector3 Pixel = Screen(Offset + Corner(Bounds, C), Height, Pane, View, Lens);
                Line(Batch, Last, Pixel, Tint);
                if (Pixel.Z > 0f && Pixel.Z < 1f)
                {
                    WorldEditorUI.Fill(Batch, new Rectangle(Convert.ToInt32(Pixel.X) - 4, Convert.ToInt32(Pixel.Y) - 4, 9, 9), Tint);
                }
                Last = Pixel;
            }
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, bool HasHit, ChunkSurfaceHit Hit)
        {
            if (Mode == Modes.Pick && HasHit)
            {
                BuildingZone Hover = BuildingZones.At(Hit.Chunk, Hit.LocalPosition.X, Hit.LocalPosition.Z);
                if (Hover != null)
                {
                    Vector2 Offset = new Vector2(Convert.ToSingle(Hover.OriginX), Convert.ToSingle(Hover.OriginY));
                    foreach (LotRect Shape in Hover.Rects)
                    {
                        Outline(Batch, Pane, View, Lens, Offset, Shape, Hover.Level, Color.Aquamarine);
                    }
                }
            }
            if (Lot != null)
            {
                for (int R = 0; R < Lot.Rects.Count; R++)
                {
                    if (Mode != Modes.Corner || !Valid || R != RectangleIndex)
                    {
                        Outline(Batch, Pane, View, Lens, Origin(), Lot.Rects[R], Lot.Level, Color.Aquamarine);
                    }
                }
                if (!Creating)
                {
                    Vector2 Door = Origin() + new Vector2(Lot.Door.X, Lot.Door.Y);
                    Vector3 Pixel = Pane.Project(WorldAnchor.Render(new Vector3(Door.X, Lot.Door.Z, Door.Y)), Lens, View, Matrix.Identity);
                    if (Pixel.Z > 0f && Pixel.Z < 1f)
                    {
                        int X = Convert.ToInt32(Pixel.X);
                        int Y = Convert.ToInt32(Pixel.Y);
                        WorldEditorUI.Fill(Batch, new Rectangle(X - 7, Y - 1, 15, 3), Color.Gold);
                        WorldEditorUI.Fill(Batch, new Rectangle(X - 1, Y - 7, 3, 15), Color.Gold);
                    }
                }
            }
            if (Valid && HasHit && (Mode == Modes.Width || Mode == Modes.Corner))
            {
                Outline(Batch, Pane, View, Lens, Vector2.Zero, Preview, Hit.WorldPosition.Y, Color.Gold);
            }
            else if (Mode == Modes.Edge && HasHit)
            {
                Vector2 End = new Vector2(Hit.WorldPosition.X, Hit.WorldPosition.Z);
                Line(Batch, Screen(First, Hit.WorldPosition.Y, Pane, View, Lens), Screen(End, Hit.WorldPosition.Y, Pane, View, Lens), Color.Gold);
            }
        }
    }
}

