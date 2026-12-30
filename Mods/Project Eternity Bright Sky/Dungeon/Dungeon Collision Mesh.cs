using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A collision mesh of the game (an _a.mds member of a map pack, as PT_COLS and DRANS_COLS name it), read as LoadCollisionFile reads it.
    /// An MDS holds objects of 112 bytes after a 16-byte header: each names its parent and its matrix, and points to an MDT whose mesh
    /// section is a list of collision triangles (MDT_COLLISION). Each triangle gives the indices of its three vertex positions and of its
    /// attribute record, 16 bytes in the MDT's info table (CCPolyInfo). The record's ignore mask names the query modes that pass through it,
    /// its foot sound the step sounds of the ground and its ground kind what the ground is made of.
    /// </summary>
    public class DungeonCollisionMesh
    {
        private const int ObjectCountOffset = 8;
        private const int FirstObjectOffset = 16;
        private const int ObjectSize = 112;
        private const int ObjectNameOffset = 8;
        private const int ObjectNameLength = 32;
        private const int ObjectDataOffset = 40;
        private const int ObjectParentOffset = 44;
        private const int ObjectMatrixOffset = 48;
        private const int VertexCountOffset = 12;
        private const int VertexTableOffset = 16;
        private const int MeshSectionOffset = 40;
        private const int InfoTableOffset = 56;
        private const int VertexSize = 16;
        private const int TriangleCountOffset = 20;
        private const int FirstTriangleOffset = 24;
        private const int TriangleSize = 20;
        private const int TriangleInfoOffset = 12;
        private const int InfoSize = 16;
        private const int InfoGroundKindOffset = 0;
        private const int InfoFootSoundOffset = 2;
        private const int InfoIgnoreMaskOffset = 6;
        private const string FunctionObjectPrefix = "func_";

        /// <summary>
        /// Every triangle as three positions in the mesh's space, each object moved by its matrix and its parents'.
        /// </summary>
        public readonly List<Vector3> ListTrianglePosition;

        /// <summary>
        /// For each triangle, the query modes that pass through it (0 when it has no attribute record).
        /// </summary>
        public readonly List<int> ListTriangleIgnoreMask;

        /// <summary>
        /// For each triangle, the step sounds of its ground (0 when it has no attribute record).
        /// </summary>
        public readonly List<int> ListTriangleFootSound;

        /// <summary>
        /// For each triangle, what its ground is made of (0 when it has no attribute record).
        /// </summary>
        public readonly List<int> ListTriangleGroundKind;

        /// <summary>
        /// For each triangle, the object it belongs to (its place in ListObjectName), and each object's name and parent (-1 for none), so the
        /// objects a script switches (_SET_DRAW_FLAG on a name ending in _a) can be cut out. Meshes built from lists have one unnamed object.
        /// </summary>
        public readonly List<int> ListTriangleObject;
        public readonly List<string> ListObjectName;
        public readonly List<int> ListObjectParent;

        /// <summary>
        /// Each object's place in the mesh, its parents' matrices applied (the frames event places are found at, such as out_2).
        /// </summary>
        public readonly List<Matrix> ListObjectWorld;

        public int TriangleCount
        {
            get
            {
                return ListTriangleIgnoreMask.Count;
            }
        }

        public DungeonCollisionMesh(List<Vector3> ListTrianglePosition, List<int> ListTriangleIgnoreMask, List<int> ListTriangleFootSound)
            : this(ListTrianglePosition, ListTriangleIgnoreMask, ListTriangleFootSound, new List<int>(new int[ListTriangleIgnoreMask.Count]))
        {
        }

        public DungeonCollisionMesh(List<Vector3> ListTrianglePosition, List<int> ListTriangleIgnoreMask, List<int> ListTriangleFootSound,
            List<int> ListTriangleGroundKind)
        {
            this.ListTrianglePosition = ListTrianglePosition;
            this.ListTriangleIgnoreMask = ListTriangleIgnoreMask;
            this.ListTriangleFootSound = ListTriangleFootSound;
            this.ListTriangleGroundKind = ListTriangleGroundKind;
            ListTriangleObject = new List<int>(new int[ListTriangleIgnoreMask.Count]);
            ListObjectName = new List<string>();
            ListObjectName.Add(string.Empty);
            ListObjectParent = new List<int>();
            ListObjectParent.Add(-1);
            ListObjectWorld = new List<Matrix>();
            ListObjectWorld.Add(Matrix.Identity);
        }

        public DungeonCollisionMesh(string CollisionMeshPath)
            : this(File.ReadAllBytes(CollisionMeshPath))
        {
        }

        /// <summary>
        /// A collision model from its own bytes, such as a town part's collision chunk in scene.scn (DungeonScenePart).
        /// </summary>
        public DungeonCollisionMesh(byte[] ArrayData)
        {
            ListTrianglePosition = new List<Vector3>();
            ListTriangleIgnoreMask = new List<int>();
            ListTriangleFootSound = new List<int>();
            ListTriangleGroundKind = new List<int>();
            ListTriangleObject = new List<int>();
            ListObjectName = new List<string>();
            ListObjectParent = new List<int>();
            ListObjectWorld = new List<Matrix>();
            int ObjectCount = BitConverter.ToInt32(ArrayData, ObjectCountOffset);
            Matrix[] ArrayObjectWorld = new Matrix[ObjectCount];

            for (int O = 0; O < ObjectCount; ++O)
            {
                int ObjectOffset = FirstObjectOffset + O * ObjectSize;
                int Parent = BitConverter.ToInt32(ArrayData, ObjectOffset + ObjectParentOffset);
                Matrix Local = ReadMatrix(ArrayData, ObjectOffset + ObjectMatrixOffset);

                ArrayObjectWorld[O] = Local;
                if (Parent >= 0 && Parent < O)
                {
                    ArrayObjectWorld[O] = Local * ArrayObjectWorld[Parent];
                }
                else
                {
                    Parent = -1;
                }

                string ObjectName = ReadName(ArrayData, ObjectOffset + ObjectNameOffset);
                ListObjectName.Add(ObjectName);
                ListObjectParent.Add(Parent);
                ListObjectWorld.Add(ArrayObjectWorld[O]);
                int DataOffset = BitConverter.ToInt32(ArrayData, ObjectOffset + ObjectDataOffset);
                if (DataOffset == 0 || ObjectName.StartsWith(FunctionObjectPrefix))
                {
                    continue;
                }

                AddObjectTriangles(ArrayData, DataOffset, ArrayObjectWorld[O], O);
            }
        }

        private void AddObjectTriangles(byte[] ArrayData, int MeshOffset, Matrix World, int ObjectIndex)
        {
            int VertexCount = BitConverter.ToInt32(ArrayData, MeshOffset + VertexCountOffset);
            int VertexOffset = MeshOffset + BitConverter.ToInt32(ArrayData, MeshOffset + VertexTableOffset);
            int SectionOffset = MeshOffset + BitConverter.ToInt32(ArrayData, MeshOffset + MeshSectionOffset);
            int InfoOffset = BitConverter.ToInt32(ArrayData, MeshOffset + InfoTableOffset);
            int TriangleCount = BitConverter.ToInt32(ArrayData, SectionOffset + TriangleCountOffset);

            for (int T = 0; T < TriangleCount; ++T)
            {
                int TriangleOffset = SectionOffset + FirstTriangleOffset + T * TriangleSize;

                for (int V = 0; V < 3; ++V)
                {
                    int VertexIndex = BitConverter.ToInt32(ArrayData, TriangleOffset + V * 4);
                    if (VertexIndex < 0 || VertexIndex >= VertexCount)
                    {
                        throw new InvalidDataException("A collision triangle points past the vertices of its mesh.");
                    }

                    int PositionOffset = VertexOffset + VertexIndex * VertexSize;
                    Vector3 Position = new Vector3(BitConverter.ToSingle(ArrayData, PositionOffset), BitConverter.ToSingle(ArrayData, PositionOffset + 4),
                        BitConverter.ToSingle(ArrayData, PositionOffset + 8));
                    ListTrianglePosition.Add(Vector3.Transform(Position, World));
                }

                int InfoIndex = BitConverter.ToInt32(ArrayData, TriangleOffset + TriangleInfoOffset);
                int IgnoreMask = 0;
                int FootSound = 0;
                int GroundKind = 0;
                // The floor inside the robot (s31) names attribute records its file does not have.
                if (InfoOffset != 0 && InfoIndex >= 0 && (long)MeshOffset + InfoOffset + (long)InfoIndex * InfoSize + InfoSize <= ArrayData.Length)
                {
                    IgnoreMask = BitConverter.ToInt16(ArrayData, MeshOffset + InfoOffset + InfoIndex * InfoSize + InfoIgnoreMaskOffset);
                    FootSound = BitConverter.ToInt16(ArrayData, MeshOffset + InfoOffset + InfoIndex * InfoSize + InfoFootSoundOffset);
                    GroundKind = BitConverter.ToInt16(ArrayData, MeshOffset + InfoOffset + InfoIndex * InfoSize + InfoGroundKindOffset);
                }

                ListTriangleIgnoreMask.Add(IgnoreMask);
                ListTriangleFootSound.Add(FootSound);
                ListTriangleGroundKind.Add(GroundKind);
                ListTriangleObject.Add(ObjectIndex);
            }
        }

        /// <summary>
        /// Whether a triangle belongs to the object named ObjectName or to one under it. A name is compared without what follows its first
        /// "__" (the exporter's suffix, as in me__a7f).
        /// </summary>
        /// <summary>
        /// The object named Name (its base name, without the exporter's suffix), or -1.
        /// </summary>
        public int FindObject(string Name)
        {
            for (int O = 0; O < ListObjectName.Count; ++O)
            {
                if (GetBaseName(ListObjectName[O]) == Name)
                {
                    return O;
                }
            }

            return -1;
        }

        public bool IsTriangleInObject(int Triangle, string ObjectName)
        {
            int ObjectIndex = ListTriangleObject[Triangle];
            while (ObjectIndex >= 0 && ObjectIndex < ListObjectName.Count)
            {
                if (GetBaseName(ListObjectName[ObjectIndex]) == ObjectName)
                {
                    return true;
                }

                ObjectIndex = ListObjectParent[ObjectIndex];
            }

            return false;
        }

        /// <summary>
        /// The triangles that belong to one of the objects named (IsInside), or to none of them, as a mesh of their own.
        /// </summary>
        public DungeonCollisionMesh GetObjectMesh(List<string> ListObjectNameWanted, bool IsInside)
        {
            List<Vector3> ListPosition = new List<Vector3>();
            List<int> ListIgnoreMask = new List<int>();
            List<int> ListFootSound = new List<int>();
            List<int> ListGroundKind = new List<int>();
            for (int T = 0; T < TriangleCount; ++T)
            {
                bool IsInObject = false;
                foreach (string WantedName in ListObjectNameWanted)
                {
                    if (IsTriangleInObject(T, WantedName))
                    {
                        IsInObject = true;
                    }
                }

                if (IsInObject != IsInside)
                {
                    continue;
                }

                ListPosition.Add(ListTrianglePosition[T * 3]);
                ListPosition.Add(ListTrianglePosition[T * 3 + 1]);
                ListPosition.Add(ListTrianglePosition[T * 3 + 2]);
                ListIgnoreMask.Add(ListTriangleIgnoreMask[T]);
                ListFootSound.Add(ListTriangleFootSound[T]);
                ListGroundKind.Add(ListTriangleGroundKind[T]);
            }

            return new DungeonCollisionMesh(ListPosition, ListIgnoreMask, ListFootSound, ListGroundKind);
        }

        /// <summary>
        /// The mesh with the frames DicFrame names (by their names before "__") where a script put them, those under them with them, and
        /// without the ones it hid. Only the first object of a name moves, as SearchFrame stops there.
        /// </summary>
        public DungeonCollisionMesh GetPosedMesh(Dictionary<string, DungeonMapPartFrame> DicFrame)
        {
            DungeonMapPartFrame[] ArrayFrame = new DungeonMapPartFrame[ListObjectName.Count];
            bool HasFrame = false;
            foreach (KeyValuePair<string, DungeonMapPartFrame> ActiveFrame in DicFrame)
            {
                int FoundObject = FindObject(ActiveFrame.Key);
                if (FoundObject >= 0)
                {
                    ArrayFrame[FoundObject] = ActiveFrame.Value;
                    HasFrame = true;
                }
            }

            if (!HasFrame)
            {
                return this;
            }

            bool[] ArrayHidden = new bool[ListObjectName.Count];
            Matrix[] ArrayWorld = new Matrix[ListObjectName.Count];
            Matrix[] ArrayMove = new Matrix[ListObjectName.Count];
            for (int O = 0; O < ListObjectName.Count; ++O)
            {
                int Parent = ListObjectParent[O];
                Matrix Local = ListObjectWorld[O];
                Matrix ParentWorld = Matrix.Identity;
                if (Parent >= 0)
                {
                    Local = Local * Matrix.Invert(ListObjectWorld[Parent]);
                    ParentWorld = ArrayWorld[Parent];
                    ArrayHidden[O] = ArrayHidden[Parent];
                }

                if (ArrayFrame[O] != null)
                {
                    Local = ArrayFrame[O].GetLocal(Local);
                    ArrayHidden[O] = ArrayHidden[O] || !ArrayFrame[O].IsShown;
                }

                ArrayWorld[O] = Local * ParentWorld;
                ArrayMove[O] = Matrix.Invert(ListObjectWorld[O]) * ArrayWorld[O];
            }

            List<Vector3> ListPosition = new List<Vector3>();
            List<int> ListIgnoreMask = new List<int>();
            List<int> ListFootSound = new List<int>();
            List<int> ListGroundKind = new List<int>();
            for (int T = 0; T < TriangleCount; ++T)
            {
                int ObjectIndex = ListTriangleObject[T];
                if (ArrayHidden[ObjectIndex])
                {
                    continue;
                }

                for (int V = 0; V < 3; ++V)
                {
                    ListPosition.Add(Vector3.Transform(ListTrianglePosition[T * 3 + V], ArrayMove[ObjectIndex]));
                }

                ListIgnoreMask.Add(ListTriangleIgnoreMask[T]);
                ListFootSound.Add(ListTriangleFootSound[T]);
                ListGroundKind.Add(ListTriangleGroundKind[T]);
            }

            return new DungeonCollisionMesh(ListPosition, ListIgnoreMask, ListFootSound, ListGroundKind);
        }

        /// <summary>
        /// Whether the codes after a node's "__" hold 'v', the frame starting hidden (draw_on 2 in the frame loader); 'a' takes two more
        /// characters (its blend or alpha code) and 'b' one (its billboard kind).
        /// </summary>
        public static bool HasStartHiddenCode(string Name)
        {
            if (Name == null)
            {
                return false;
            }

            int SuffixIndex = Name.IndexOf("__", StringComparison.Ordinal);
            if (SuffixIndex < 0)
            {
                return false;
            }

            for (int C = SuffixIndex + 2; C < Name.Length; ++C)
            {
                char Code = char.ToLowerInvariant(Name[C]);
                if (Code == 'v')
                {
                    return true;
                }

                if (Code == 'a')
                {
                    C += 2;
                }
                else if (Code == 'b')
                {
                    C += 1;
                }
            }

            return false;
        }

        /// <summary>
        /// A node or object name without what follows its first "__".
        /// </summary>
        public static string GetBaseName(string Name)
        {
            if (Name == null)
            {
                return string.Empty;
            }

            int SuffixIndex = Name.IndexOf("__", StringComparison.Ordinal);
            if (SuffixIndex < 0)
            {
                return Name;
            }

            return Name.Substring(0, SuffixIndex);
        }

        /// <summary>
        /// The game's matrices are row vectors like XNA's: three axis rows, then the translation.
        /// </summary>
        private static Matrix ReadMatrix(byte[] ArrayData, int Offset)
        {
            float[] ArrayValue = new float[16];
            for (int V = 0; V < 16; ++V)
            {
                ArrayValue[V] = BitConverter.ToSingle(ArrayData, Offset + V * 4);
            }

            return new Matrix(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3], ArrayValue[4], ArrayValue[5], ArrayValue[6], ArrayValue[7],
                ArrayValue[8], ArrayValue[9], ArrayValue[10], ArrayValue[11], ArrayValue[12], ArrayValue[13], ArrayValue[14], ArrayValue[15]);
        }

        private static string ReadName(byte[] ArrayData, int Offset)
        {
            int NameEnd = 0;
            while (NameEnd < ObjectNameLength && ArrayData[Offset + NameEnd] != 0)
            {
                ++NameEnd;
            }

            return Encoding.ASCII.GetString(ArrayData, Offset, NameEnd);
        }
    }
}
