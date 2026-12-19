using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public interface IBoundsRayVisitor
    {
        void Visit(int Item, ref float Best);
    }

    // Static bounding volume hierarchy. Rebuild it when the items move; it never tracks edits.
    public sealed class BoundsTree
    {
        const int LeafSize = 4;

        readonly BoundingBox[] NodeBounds;
        readonly int[] NodeStart;
        readonly int[] NodeCount;
        readonly int[] Order;
        int Nodes;

        public int Count => Order.Length;

        public BoundsTree(BoundingBox[] Items)
        {
            if (Items == null)
            {
                throw new ArgumentNullException(nameof(Items));
            }

            Order = new int[Items.Length];
            int Capacity = Math.Max(1, Items.Length * 2);
            NodeBounds = new BoundingBox[Capacity];
            NodeStart = new int[Capacity];
            NodeCount = new int[Capacity];
            if (Items.Length == 0)
            {
                return;
            }

            Vector3[] ArrayCenters = new Vector3[Items.Length];
            for (int I = 0; I < Items.Length; I++)
            {
                Order[I] = I;
                ArrayCenters[I] = (Items[I].Min + Items[I].Max) * 0.5f;
            }

            Nodes = 1;
            Split(0, 0, Items.Length, Items, ArrayCenters, new float[Items.Length]);
        }

        void Split(int Node, int Start, int Length, BoundingBox[] Items, Vector3[] Centers, float[] Keys)
        {
            BoundingBox Bounds = Items[Order[Start]];
            Vector3 Low = Centers[Order[Start]];
            Vector3 High = Low;
            for (int O = Start + 1; O < Start + Length; O++)
            {
                Bounds = BoundingBox.CreateMerged(Bounds, Items[Order[O]]);
                Low = Vector3.Min(Low, Centers[Order[O]]);
                High = Vector3.Max(High, Centers[Order[O]]);
            }

            NodeBounds[Node] = Bounds;
            if (Length <= LeafSize)
            {
                NodeStart[Node] = Start;
                NodeCount[Node] = Length;
                return;
            }

            Vector3 Extent = High - Low;
            int Axis;
            if (Extent.X >= Extent.Y && Extent.X >= Extent.Z)
            {
                Axis = 0;
            }
            else
 if (Extent.Y >= Extent.Z)
                {
                    Axis = 1;
                }
                else
                {
                    Axis = 2;
                }
            for (int O = Start; O < Start + Length; O++)
            {
                Vector3 Center = Centers[Order[O]];
                if (Axis == 0)
                {
                    Keys[O] = Center.X;
                }
                else
 if (Axis == 1)
                    {
                        Keys[O] = Center.Y;
                    }
                    else
                    {
                        Keys[O] = Center.Z;
                    }
            }

            Array.Sort(Keys, Order, Start, Length);
            int Left = Nodes;
            Nodes += 2;
            NodeStart[Node] = Left;
            NodeCount[Node] = 0;
            int Half = Length / 2;
            Split(Left, Start, Half, Items, Centers, Keys);
            Split(Left + 1, Start + Half, Length - Half, Items, Centers, Keys);
        }

        public bool TryBounds(out BoundingBox Bounds)
        {
            if (Nodes == 0)
            {
                Bounds = new BoundingBox();
            }
            else
            {
                Bounds = NodeBounds[0];
            }
            return Nodes > 0;
        }

        // Retain whole intersecting leaves so a collider crossing the edge is always included.
        internal void CollectOverlapping(BoundingBox Area, System.Collections.Generic.HashSet<int> SetItems)
        {
            if (Nodes > 0)
            {
                CollectNode(0, Area, SetItems);
            }
        }

        void CollectNode(int Node, BoundingBox Area, System.Collections.Generic.HashSet<int> SetItems)
        {
            if (!Area.Intersects(NodeBounds[Node]))
            {
                return;
            }
            if (NodeCount[Node] == 0)
            {
                CollectNode(NodeStart[Node], Area, SetItems);
                CollectNode(NodeStart[Node] + 1, Area, SetItems);
                return;
            }
            for (int O = NodeStart[Node]; O < NodeStart[Node] + NodeCount[Node]; O++)
            {
                SetItems.Add(Order[O]);
            }
        }

        // Visits every item whose bounds the ray enters no farther than Best; visitors shrink Best as they hit.
        public void Raycast<T>(Ray Ray, ref float Best, ref T Visitor) where T : struct, IBoundsRayVisitor
        {
            if (Nodes == 0)
            {
                return;
            }

            // Median splits keep depth near log2(Count), so 64 entries cover any array .NET can allocate.
            Span<int> Stack = stackalloc int[64];
            int Top = 0;
            Stack[Top++] = 0;
            while (Top > 0)
            {
                int Node = Stack[--Top];
                float? Entry = Ray.Intersects(NodeBounds[Node]);
                if (!Entry.HasValue || Entry.Value > Best)
                {
                    continue;
                }

                if (NodeCount[Node] > 0)
                {
                    for (int O = NodeStart[Node]; O < NodeStart[Node] + NodeCount[Node]; O++)
                    {
                        Visitor.Visit(Order[O], ref Best);
                    }

                    continue;
                }

                Stack[Top++] = NodeStart[Node] + 1;
                Stack[Top++] = NodeStart[Node];
            }
        }
    }
}
