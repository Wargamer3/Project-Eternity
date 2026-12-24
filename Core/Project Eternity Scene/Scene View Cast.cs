using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What the world of a game gives the scene the Scene Workbench edits: its characters, the names the scene could ask it for there and how far its cameras see.
    /// </summary>
    public sealed class SceneViewCast
    {
        // Those of the ICinematicWorld.
        public float NearPlane { get; private set; }
        public float FarPlane { get; private set; }
        // The names a world model can have there, and who answers to each one.
        public readonly List<string> ListWorldName;
        public readonly List<string> ListWorldNameLabel;
        public readonly List<SceneViewCharacter> ListCharacter;

        public SceneViewCast()
        {
            ListWorldName = new List<string>();
            ListWorldNameLabel = new List<string>();
            ListCharacter = new List<SceneViewCharacter>();
        }

        public SceneViewCast(byte[] ArrayCastByte)
            : this()
        {
            using BinaryReader BR = new BinaryReader(new MemoryStream(ArrayCastByte));
            NearPlane = BR.ReadSingle();
            FarPlane = BR.ReadSingle();
            int WorldNameCount = BR.ReadInt32();
            for (int N = 0; N < WorldNameCount; N++)
            {
                ListWorldName.Add(BR.ReadString());
                ListWorldNameLabel.Add(BR.ReadString());
            }

            int CharacterCount = BR.ReadInt32();
            for (int C = 0; C < CharacterCount; C++)
            {
                ListCharacter.Add(new SceneViewCharacter(BR));
            }
        }

        public void AddWorldName(string WorldName, string Label)
        {
            ListWorldName.Add(WorldName);
            ListWorldNameLabel.Add(Label);
        }

        /// <summary>
        /// Takes the world as it is once the scene is loaded, before the first frame moves the characters it lends.
        /// </summary>
        public void ReadWorld(ICinematicWorld World, List<CinematicWorldCharacter> ListLentCharacter)
        {
            NearPlane = World.NearPlane;
            FarPlane = World.FarPlane;
            ListCharacter.Clear();
            foreach (CinematicWorldCharacter LentCharacter in ListLentCharacter)
            {
                ListCharacter.Add(new SceneViewCharacter(LentCharacter));
            }
        }

        public byte[] Write()
        {
            using MemoryStream CastStream = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(CastStream);
            BW.Write(NearPlane);
            BW.Write(FarPlane);
            BW.Write(ListWorldName.Count);
            for (int N = 0; N < ListWorldName.Count; N++)
            {
                BW.Write(ListWorldName[N]);
                BW.Write(ListWorldNameLabel[N]);
            }

            BW.Write(ListCharacter.Count);
            foreach (SceneViewCharacter CastCharacter in ListCharacter)
            {
                CastCharacter.Write(BW);
            }

            BW.Flush();
            return CastStream.ToArray();
        }
    }
}
