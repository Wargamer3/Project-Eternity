using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One vertex of a leaf mesh (SpeedTreeRT's 0x38-byte vertex, tokens 71005 to 71011): position, normal, binormal, tangent and texture coordinates.
    /// </summary>
    public sealed class SpeedTreeLeafMeshVertex
    {
        public Vector3 Position;
        public Vector3 Normal;
        public Vector3 Binormal;
        public Vector3 Tangent;
        public Vector2 Texcoord;

        /// <summary>
        /// Reads the vertex's tokens until 71011; a value the block leaves out stays 0.
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 71011)
            {
                switch (Token)
                {
                    case 71006:
                        Position = ReadVector(Reader);
                        break;

                    case 71007:
                        Normal = ReadVector(Reader);
                        break;

                    case 71008:
                        Binormal = ReadVector(Reader);
                        break;

                    case 71009:
                        Tangent = ReadVector(Reader);
                        break;

                    case 71010:
                        float U = Reader.GetSingle();
                        float V = Reader.GetSingle();
                        Texcoord = new Vector2(U, V);
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        private static Vector3 ReadVector(SpeedTreeTokenReader Reader)
        {
            float X = Reader.GetSingle();
            float Y = Reader.GetSingle();
            float Z = Reader.GetSingle();
            return new Vector3(X, Y, Z);
        }
    }
}
