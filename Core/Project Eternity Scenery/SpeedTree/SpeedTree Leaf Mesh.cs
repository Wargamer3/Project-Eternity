using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A mesh drawn in place of the cards of leaf textures that ask for one (SpeedTreeRT's 0x3c-byte leaf mesh, block 71002 to 71014 of 71000):
    /// its name, vertices and triangle indices, sized for a leaf one unit wide.
    /// </summary>
    public sealed class SpeedTreeLeafMesh
    {
        public string Name;
        public readonly List<SpeedTreeLeafMeshVertex> ListVertex;
        public readonly List<int> ListIndex;

        public SpeedTreeLeafMesh()
        {
            Name = string.Empty;
            ListVertex = new List<SpeedTreeLeafMeshVertex>();
            ListIndex = new List<int>();
        }

        /// <summary>
        /// Reads the mesh's tokens until 71014 (8287F8A8): its name (71003), each vertex (71005) and each index (71013).
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 71014)
            {
                switch (Token)
                {
                    case 71003:
                        Name = Reader.GetString();
                        break;

                    case 71005:
                        SpeedTreeLeafMeshVertex NewVertex = new SpeedTreeLeafMeshVertex();
                        NewVertex.Read(Reader);
                        ListVertex.Add(NewVertex);
                        break;

                    case 71013:
                        ListIndex.Add(Reader.GetInteger());
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }
    }
}
