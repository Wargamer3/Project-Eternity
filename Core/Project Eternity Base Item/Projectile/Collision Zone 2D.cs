using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core
{
    public class CollisionZone2D<T> where T : class, ICollisionObjectHolder2D<T>
    {
        public LinkedList<T> ListObjectInZoneAndOverlappingParents;

        public CollisionZone2D<T>[] ArraySubZone;

        int ZoneX;
        int ZoneY;
        int SubdivisionSize;

        public CollisionZone2D(int Size, int NumberOfSubdivisions, int ZoneX, int ZoneY)
        {
            this.ZoneX = ZoneX;
            this.ZoneY = ZoneY;

            ListObjectInZoneAndOverlappingParents = new LinkedList<T>();
            ArraySubZone = new CollisionZone2D<T>[NumberOfSubdivisions * NumberOfSubdivisions];
            if (NumberOfSubdivisions > 0)
            {
                SubdivisionSize = Size / NumberOfSubdivisions;

                for (int X = 0; X < NumberOfSubdivisions; ++X)
                {
                    for (int Y = 0; Y < NumberOfSubdivisions; ++Y)
                    {
                        ArraySubZone[X + Y * NumberOfSubdivisions] = new CollisionZone2D<T>(SubdivisionSize, 0, ZoneX + X * NumberOfSubdivisions, ZoneY + Y * NumberOfSubdivisions);
                    }
                }
            }
        }

        private int[] GetKeysFromCircle(Vector2 Position, float Radius)
        {
            int RelativeX = (int)Position.X - ZoneX;
            int RelativeY = (int)Position.Y - ZoneY;
            int MinX = (int)(RelativeX - Radius) / SubdivisionSize;
            int MaxX = (int)(RelativeX + Radius) / SubdivisionSize;
            int MinY = (int)(RelativeY - Radius) / SubdivisionSize;
            int MaxY = (int)(RelativeY + Radius) / SubdivisionSize;

            if (MinX == MaxX && MinY == MaxY)
            {
                return new int[1] { MinX };
            }


            int LineWidth = SubdivisionSize;
            int XDiff = MaxX - MinX + 1;
            int ArraySize = XDiff * (MaxY - MinY + 1);
            int[] ArrayReturnValue = new int[ArraySize];
            int Index = 0;
            int Value = MinX;
            for (int I = 0; I < ArraySize; ++I)
            {
                ArrayReturnValue[Index++] = Value++;
                if (Value > MaxX)
                {
                    Value += LineWidth - XDiff;
                    MaxX += LineWidth;
                }
            }


            return ArrayReturnValue;
        }

        public void AddToZone(T NewObject)
        {
            NewObject.Collision.ListParent.AddLast(this);

            if (ArraySubZone.Length > 0)
            {
                int[] ArrayKeys = GetKeysFromCircle(NewObject.Collision.Position, NewObject.Collision.Radius);

                for (int K = 0; K < ArrayKeys.Length; ++K)
                {
                    if (ArrayKeys[K] >= 0 && ArrayKeys[K] < ArraySubZone.Length)
                    {
                        ArraySubZone[ArrayKeys[K]].AddToZone(NewObject);
                    }
                }
            }

            ListObjectInZoneAndOverlappingParents.AddLast(NewObject);
        }

        public void Move(T ObjectToMove, Vector2 Offset)
        {
            ObjectToMove.Collision.Position += Offset;
            CollisionZone2D<T> Root = ObjectToMove.Collision.ListParent.First.Value;

            foreach (CollisionZone2D<T> ActiveParent in ObjectToMove.Collision.ListParent)
            {
                ActiveParent.ListObjectInZoneAndOverlappingParents.Remove(ObjectToMove);
            }
            ObjectToMove.Collision.ListParent.Clear();
            Root.AddToZone(ObjectToMove);
        }

        public void Remove(T ObjectToRemove)
        {
            foreach (CollisionZone2D<T> ActiveParent in ObjectToRemove.Collision.ListParent)
            {
                ActiveParent.ListObjectInZoneAndOverlappingParents.Remove(ObjectToRemove);
            }
            ObjectToRemove.Collision.ListParent.Clear();
        }

        public void Clear()
        {
            LinkedListNode<T> ActiveObject = ListObjectInZoneAndOverlappingParents.First;
            while (ActiveObject != null)
            {
                LinkedListNode<T> NextObject = ActiveObject.Next;
                Remove(ActiveObject.Value);
                ActiveObject = NextObject;
            }
        }

        public HashSet<T> GetCollidableObjects(T ActiveObject)
        {
            HashSet<T> SetUniqueObject = new HashSet<T>();
            //Remove duplicates.
            foreach (CollisionZone2D<T> ActiveParent in ActiveObject.Collision.ListParent)
            {
                foreach (T ActiveParentObject in ActiveParent.ListObjectInZoneAndOverlappingParents)
                {
                    if (ActiveObject != ActiveParentObject)
                    {
                        SetUniqueObject.Add(ActiveParentObject);
                    }
                }
            }

            return SetUniqueObject;
        }

        public HashSet<T> GetCollidableObjects<V>(CollisionObject2D<V> CollisionBox)
            where V : class, ICollisionObjectHolder2D<V>
        {
            HashSet<T> SetUniqueObject = new HashSet<T>();
            int[] ArrayKeys = GetKeysFromCircle(CollisionBox.Position, CollisionBox.Radius);
            for (int K = 0; K < ArrayKeys.Length; ++K)
            {
                if (ArrayKeys[K] >= 0)
                {
                    foreach (T ActiveObstacle in ArraySubZone[ArrayKeys[K]].ListObjectInZoneAndOverlappingParents)
                    {
                        SetUniqueObject.Add(ActiveObstacle);
                    }
                }
            }

            return SetUniqueObject;
        }
    }
}
