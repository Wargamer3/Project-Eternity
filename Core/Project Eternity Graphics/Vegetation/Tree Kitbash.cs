using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // Builds a new tree from the parts of scanned trees of one species: the trunk of one, a selection of its limbs turned, tilted
    // and scaled, and limbs taken from the other trees of the species, at every detail level the trunk's tree has.
    public static class TreeKitbash
    {
        // How many spots a limb draws before it is left out, and how far apart two limbs' attaches stay, in the sum of their radii.
        const int SpotDraws = 8;
        const float LimbSpacing = 1.5f;
        // A limb this thick against its trunk is a fork that carries the crown on: it needs no clear spot and does not sink.
        const float ForkRadius = 0.75f;

        // Builds the graph's tree: its trunk, then each Limbs node in order, so a later node's limbs find the spots of the earlier ones
        // taken. Each Limbs node draws from its own sequence, so changing one leaves the limbs of the others as they were.
        public static TreeAssembly Build(TreeSpecies Species, TreeGraph Graph, float TargetHeight)
        {
            TreeTrunkNode Trunk = Graph.Trunk;
            TreePartSource TrunkSource = Species.GetSource(Trunk.Source);
            Random Choice = new Random(Graph.Seed);
            // Leaf cards draw from their own sequence, so the density does not change which limbs are chosen.
            Random LeafChoice = new Random(Graph.Seed * 7919 + 17);
            // So do the wind phases of the limbs and the cards.
            Random WindChoice = new Random(Graph.Seed * 104729 + 29);
            // So do the new spots of limbs whose first spot was taken, so a limb that moves leaves the limbs after it as they were.
            Random SpotChoice = new Random(Graph.Seed * 15485863 + 41);
            TreeAssembly Assembly = new TreeAssembly(TrunkSource.LevelCount);

            float Spin = GetUniform(Choice, 0f, MathHelper.TwoPi);
            float BendDirection = GetUniform(Choice, 0f, MathHelper.TwoPi);
            float LeanDirection = GetUniform(Choice, 0f, MathHelper.TwoPi);
            Vector3 Foot = TrunkSource.GetTrunkCenter(TrunkSource.FootY);
            TreeShape Shape = new TreeShape(Foot, TrunkSource.Height, Trunk.Girth, Trunk.Height, Spin, Trunk.Bend, BendDirection, Trunk.Lean, LeanDirection);

            float TrunkLeafDensity = Graph.GetLeafDensity(TreeLeavesNode.TrunkParent);
            for (int L = 0; L < TrunkSource.LevelCount; L++)
            {
                foreach (TreeMeshPiece TrunkPiece in TrunkSource.ArrayTrunkLevels[L])
                {
                    AddPiece(Assembly, L, TrunkPiece, Matrix.Identity, Matrix.Identity, Shape, LeafChoice, TrunkLeafDensity, -1, Vector3.Zero, 0f, WindChoice);
                    if (L == 0 && !TrunkPiece.IsLeaf)
                    {
                        foreach (Vector3 Position in TrunkPiece.ArrayPositions)
                        {
                            Assembly.ListTrunkPoints.Add(Shape.GetPosition(Position));
                        }
                    }
                }
            }

            List<TreeLimbSpot> ListSpots = new List<TreeLimbSpot>();
            for (int N = 0; N < Graph.ListLimbs.Count; N++)
            {
                TreeLimbsNode LimbsNode = Graph.ListLimbs[N];
                Random LimbChoice = new Random(Graph.Seed * 31 + (N + 1) * 1000003);
                TreeLimbPlacement Placement = new TreeLimbPlacement(LimbsNode.Scale, LimbsNode.Turn, Graph.GetLeafDensity(N));
                if (LimbsNode.Origin == TreeLimbsNode.Origins.Trunk)
                {
                    foreach (TreeLimb SourceLimb in TrunkSource.ListLimbs)
                    {
                        bool Kept = LimbChoice.NextDouble() < LimbsNode.Share;
                        if (Kept && LimbsNode.IsInBand(GetRise(TrunkSource, SourceLimb)))
                        {
                            AddLimb(Assembly, TrunkSource, TrunkSource, SourceLimb, false, Placement, LimbChoice, SpotChoice, LeafChoice, WindChoice, Shape, ListSpots);
                        }
                    }
                    continue;
                }

                List<TreeLimb> ListBandLimbs = new List<TreeLimb>();
                List<TreePartSource> ListBandSources = new List<TreePartSource>();
                foreach (TreePartSource LimbSource in Species.ListSources)
                {
                    if (LimbsNode.Origin == TreeLimbsNode.Origins.Tree && LimbSource.Name != LimbsNode.TreeName)
                    {
                        continue;
                    }

                    foreach (TreeLimb SourceLimb in LimbSource.ListLimbs)
                    {
                        if (LimbsNode.IsInBand(GetRise(LimbSource, SourceLimb)))
                        {
                            ListBandLimbs.Add(SourceLimb);
                            ListBandSources.Add(LimbSource);
                        }
                    }
                }
                if (ListBandLimbs.Count == 0)
                {
                    continue;
                }

                int LimbCount = Convert.ToInt32(MathF.Round(TrunkSource.ListLimbs.Count * LimbsNode.Share));
                for (int C = 0; C < LimbCount; C++)
                {
                    int Drawn = LimbChoice.Next(ListBandLimbs.Count);
                    AddLimb(Assembly, TrunkSource, ListBandSources[Drawn], ListBandLimbs[Drawn], true, Placement, LimbChoice, SpotChoice, LeafChoice, WindChoice, Shape, ListSpots);
                }
            }

            // The ground is at the origin of the trunk's tree, and the shape measures from its lowest root.
            Assembly.Normalize(TargetHeight, -TrunkSource.FootY * Trunk.Height);
            return Assembly;
        }

        // Rebuilds a scanned tree as it stands: its trunk and every limb in place, every leaf card, at its own size, with the limb wind
        // of a kitbashed tree, so it gets the card levels too.
        public static TreeAssembly BuildScan(TreePartSource Source)
        {
            Random LeafChoice = new Random(17);
            Random WindChoice = new Random(29);
            TreeAssembly Assembly = new TreeAssembly(Source.LevelCount);
            TreeShape Shape = new TreeShape(Source.GetTrunkCenter(Source.FootY), Source.Height, 1f, 1f, 0f, 0f, 0f, 0f, 0f);
            for (int L = 0; L < Source.LevelCount; L++)
            {
                foreach (TreeMeshPiece TrunkPiece in Source.ArrayTrunkLevels[L])
                {
                    AddPiece(Assembly, L, TrunkPiece, Matrix.Identity, Matrix.Identity, Shape, LeafChoice, 1f, -1, Vector3.Zero, 0f, WindChoice);
                    if (L == 0 && !TrunkPiece.IsLeaf)
                    {
                        foreach (Vector3 Position in TrunkPiece.ArrayPositions)
                        {
                            Assembly.ListTrunkPoints.Add(Shape.GetPosition(Position));
                        }
                    }
                }
            }

            foreach (TreeLimb SourceLimb in Source.ListLimbs)
            {
                Vector3 ShapedAttach = Shape.GetPosition(SourceLimb.Attach);
                float LimbPhase = Convert.ToSingle(WindChoice.NextDouble());
                int Limb = Assembly.PlacedLimbs;
                Assembly.PlacedLimbs++;
                for (int L = 0; L < Source.LevelCount; L++)
                {
                    int SourceLevel = Math.Min(L, SourceLimb.ArrayLevelPieces.Length - 1);
                    foreach (TreeMeshPiece LimbPiece in SourceLimb.ArrayLevelPieces[SourceLevel])
                    {
                        AddPiece(Assembly, L, LimbPiece, Matrix.Identity, Matrix.Identity, Shape, LeafChoice, 1f, Limb, ShapedAttach, LimbPhase, WindChoice);
                    }
                }
            }

            Assembly.Normalize(Source.Height, -Source.FootY);
            return Assembly;
        }

        // Where the limb meets its trunk, as a share of its tree's height.
        static float GetRise(TreePartSource LimbSource, TreeLimb SourceLimb)
        {
            return (SourceLimb.Attach.Y - LimbSource.FootY) / LimbSource.Height;
        }

        // Moves the limb to the same share of the new trunk's height, at the new trunk's surface: a kept limb turns a little around
        // the trunk, a limb added from any tree of the species anywhere around it. The spot must stay clear of the limbs already
        // placed; a limb that draws no such spot is left out. The limb then sinks into the trunk until its bark enters it. A fork
        // takes its first spot and keeps it.
        static void AddLimb(TreeAssembly Assembly, TreePartSource TrunkSource, TreePartSource LimbSource, TreeLimb SourceLimb, bool Added, TreeLimbPlacement LimbPlacement,
            Random Choice, Random SpotChoice, Random LeafChoice, Random WindChoice, TreeShape Shape, List<TreeLimbSpot> ListSpots)
        {
            float Scale = LimbPlacement.Scale * GetUniform(Choice, 0.85f, 1.15f);
            float Tilt = GetNormal(Choice) * 0.12f;
            float LimbRadius = SourceLimb.Radius * Scale;

            float TopRise = (TrunkSource.TrunkTop - TrunkSource.FootY) / TrunkSource.Height;
            Vector3 OldCenter = LimbSource.GetTrunkCenter(SourceLimb.Attach.Y);
            Vector3 Outward = SourceLimb.Attach - OldCenter;
            Outward.Y = 0f;
            if (Outward.LengthSquared() < 1e-12f)
            {
                Outward = Vector3.UnitX * LimbSource.GetTrunkRadius(SourceLimb.Attach.Y);
            }

            bool Placed = false;
            bool IsFork = false;
            Matrix TurnMatrix = Matrix.Identity;
            Vector3 NewCenter = Vector3.Zero;
            Vector3 NewAttach = Vector3.Zero;
            for (int D = 0; D < SpotDraws; D++)
            {
                Random DrawChoice = Choice;
                if (D > 0)
                {
                    DrawChoice = SpotChoice;
                }

                float Turn;
                float Lift;
                if (Added)
                {
                    Turn = GetUniform(DrawChoice, 0.6f, 1.4f) * MathHelper.Pi;
                    if (DrawChoice.NextDouble() < 0.5)
                    {
                        Turn = -Turn;
                    }
                    Lift = GetUniform(DrawChoice, -0.07f, 0.07f);
                }
                else
                {
                    Turn = GetNormal(DrawChoice) * LimbPlacement.Turn;
                    Lift = GetNormal(DrawChoice) * 0.02f;
                }

                float Rise = Math.Clamp(GetRise(LimbSource, SourceLimb) + Lift, 0.08f, Math.Max(0.08f, TopRise - 0.03f));
                float NewY = TrunkSource.FootY + Rise * TrunkSource.Height;
                float RadiusRatio = TrunkSource.GetTrunkRadius(NewY) / LimbSource.GetTrunkRadius(SourceLimb.Attach.Y);
                TurnMatrix = Matrix.CreateRotationY(Turn);
                NewCenter = TrunkSource.GetTrunkCenter(NewY);
                NewAttach = NewCenter + Vector3.Transform(Outward * RadiusRatio, TurnMatrix);
                IsFork = LimbRadius >= TrunkSource.GetTrunkRadius(NewY) * ForkRadius;
                if (IsFork || IsSpotClear(ListSpots, NewAttach, LimbRadius))
                {
                    Placed = true;
                    break;
                }
            }

            if (!Placed)
            {
                return;
            }

            if (!IsFork)
            {
                ListSpots.Add(new TreeLimbSpot(NewAttach, LimbRadius));
            }

            Vector3 TiltAxis = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, Outward));
            Matrix Rotation = Matrix.CreateFromAxisAngle(TiltAxis, Tilt) * TurnMatrix;
            Matrix Placement = Matrix.CreateTranslation(-SourceLimb.Attach) * Matrix.CreateScale(Scale) * Rotation * Matrix.CreateTranslation(NewAttach);
            Vector3 Inward = NewCenter - NewAttach;
            Inward.Y = 0f;
            if (!IsFork && Inward.LengthSquared() > 1e-12f)
            {
                Inward.Normalize();
                float AttachRadius = TrunkSource.GetTrunkRadius(NewAttach.Y);
                float Sink = GetSink(TrunkSource, SourceLimb, Placement, Math.Min(LimbRadius, AttachRadius * 0.35f), AttachRadius * 1.5f);
                Placement = Placement * Matrix.CreateTranslation(Inward * Sink);
            }

            Vector3 ShapedAttach = Shape.GetPosition(Vector3.Transform(SourceLimb.Attach, Placement));
            float LimbPhase = Convert.ToSingle(WindChoice.NextDouble());
            int Limb = Assembly.PlacedLimbs;
            Assembly.PlacedLimbs++;

            for (int L = 0; L < TrunkSource.LevelCount; L++)
            {
                int SourceLevel = Math.Min(L, SourceLimb.ArrayLevelPieces.Length - 1);
                foreach (TreeMeshPiece LimbPiece in SourceLimb.ArrayLevelPieces[SourceLevel])
                {
                    AddPiece(Assembly, L, LimbPiece, Placement, Rotation, Shape, LeafChoice, LimbPlacement.LeafDensity, Limb, ShapedAttach, LimbPhase, WindChoice);
                }
            }
        }

        static bool IsSpotClear(List<TreeLimbSpot> ListSpots, Vector3 Attach, float LimbRadius)
        {
            foreach (TreeLimbSpot PlacedSpot in ListSpots)
            {
                if (Vector3.Distance(PlacedSpot.Attach, Attach) < (PlacedSpot.Radius + LimbRadius) * LimbSpacing)
                {
                    return false;
                }
            }
            return true;
        }

        // How far the placed limb moves toward the trunk's middle so its deepest bark sits Depth inside the trunk. A limb deep enough
        // already stays, and so does one that clears the trunk by more than MostGap: it does not grow from the trunk's side.
        static float GetSink(TreePartSource TrunkSource, TreeLimb SourceLimb, Matrix Placement, float Depth, float MostGap)
        {
            float Clearance = float.MaxValue;
            foreach (TreeMeshPiece LimbPiece in SourceLimb.ArrayLevelPieces[0])
            {
                if (LimbPiece.IsLeaf)
                {
                    continue;
                }

                foreach (Vector3 Position in LimbPiece.ArrayPositions)
                {
                    Vector3 PlacedPosition = Vector3.Transform(Position, Placement);
                    if (PlacedPosition.Y < TrunkSource.TrunkLow || PlacedPosition.Y > TrunkSource.TrunkTop)
                    {
                        continue;
                    }

                    Vector3 Center = TrunkSource.GetTrunkCenter(PlacedPosition.Y);
                    float Gap = new Vector2(PlacedPosition.X - Center.X, PlacedPosition.Z - Center.Z).Length() - TrunkSource.GetTrunkRadius(PlacedPosition.Y);
                    Clearance = Math.Min(Clearance, Gap);
                }
            }

            if (Clearance > MostGap || Clearance + Depth <= 0f)
            {
                return 0f;
            }
            return Clearance + Depth;
        }

        // A piece on a limb, numbered Limb, carries the limb's attach and phase for the wind. Trunk pieces, at Limb -1, stay at the limb
        // distance 0. The first level's pieces are also kept whole for the card level.
        static void AddPiece(TreeAssembly Assembly, int Level, TreeMeshPiece Piece, Matrix Placement, Matrix Rotation, TreeShape Shape, Random LeafChoice, float LeafDensity,
            int Limb, Vector3 ShapedAttach, float LimbPhase, Random WindChoice)
        {
            if (Piece.IsLeaf && LeafChoice.NextDouble() >= LeafDensity)
            {
                return;
            }

            Vector3 ShapedCenter = Shape.GetPosition(Vector3.Transform(Piece.Center, Placement));
            float CardPhase = 0f;
            if (Piece.IsLeaf)
            {
                CardPhase = Convert.ToSingle(WindChoice.NextDouble());
            }

            TreeMaterialMesh Target = Assembly.GetMesh(Level, Piece.MaterialName);
            int FirstVertex = Target.ListPositions.Count;
            int VertexCount = Piece.ArrayPositions.Length;
            Vector3[] ArrayPositions = new Vector3[VertexCount];
            Vector3[] ArrayNormals = new Vector3[VertexCount];
            Vector4[] ArrayWind = new Vector4[VertexCount];
            for (int V = 0; V < VertexCount; V++)
            {
                Vector3 ShapedPosition = Shape.GetPosition(Vector3.Transform(Piece.ArrayPositions[V], Placement));
                Vector3 ShapedNormal = Shape.GetNormal(Vector3.TransformNormal(Piece.ArrayNormals[V], Rotation));
                Target.ListPositions.Add(ShapedPosition);
                ArrayPositions[V] = ShapedPosition;
                ArrayNormals[V] = ShapedNormal;
                Vector4 Wind = Vector4.Zero;
                if (Limb >= 0)
                {
                    Wind.X = Vector3.Distance(ShapedPosition, ShapedAttach);
                    Wind.Y = LimbPhase;
                }
                if (Piece.IsLeaf)
                {
                    Wind.Z = Vector3.Distance(ShapedPosition, ShapedCenter);
                    Wind.W = CardPhase;
                }
                Target.ListWind.Add(Wind);
                ArrayWind[V] = Wind;
                Target.ListNormals.Add(ShapedNormal);
                Target.ListTexcoords.Add(Piece.ArrayTexcoords[V]);
            }
            foreach (int Index in Piece.ArrayIndices)
            {
                Target.ListIndices.Add(FirstVertex + Index);
            }

            if (Level == 0)
            {
                Vector2[] ArrayTexcoords = new Vector2[VertexCount];
                Array.Copy(Piece.ArrayTexcoords, ArrayTexcoords, VertexCount);
                int[] ArrayIndices = new int[Piece.ArrayIndices.Length];
                Array.Copy(Piece.ArrayIndices, ArrayIndices, ArrayIndices.Length);
                Assembly.ListBakePieces.Add(new TreeBakePiece(Piece.MaterialName, Piece.IsLeaf, ArrayPositions, ArrayNormals, ArrayTexcoords, ArrayWind, ArrayIndices, Limb,
                    ShapedAttach, LimbPhase));
            }
        }

        static float GetUniform(Random Choice, float Least, float Most)
        {
            return Least + Convert.ToSingle(Choice.NextDouble()) * (Most - Least);
        }

        // A draw from the standard normal distribution.
        static float GetNormal(Random Choice)
        {
            double First = 1.0 - Choice.NextDouble();
            double Second = Choice.NextDouble();
            return Convert.ToSingle(Math.Sqrt(-2.0 * Math.Log(First)) * Math.Cos(2.0 * Math.PI * Second));
        }
    }
}
