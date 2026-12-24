using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// SV_CONFIG_OPTION: the choice made for each line of the Options page, 0 for its first button.
    /// </summary>
    public class DarkCloud2Options
    {
        public enum Lines { CursorMemory, Vibration, MessageSpeed, Sound, TimeSpeed, Map, DamagePoints, EnemyLife, AngerCounter, CharacterName, MonsterName, Blur, Captions,
            Pause, CameraPitch, CameraRotation }

        public const int LineCount = 16;
        private const int MapChoiceCount = 3;
        private const int SmallMap = 1;

        private readonly int[] ArrayChoice;

        public DarkCloud2Options()
        {
            ArrayChoice = new int[LineCount];
            Reset();
        }

        /// <summary>
        /// InitSV_CONFIG_OPTION: every first button, and the small map.
        /// </summary>
        public void Reset()
        {
            for (int C = 0; C < ArrayChoice.Length; ++C)
            {
                ArrayChoice[C] = 0;
            }

            ArrayChoice[(int)Lines.Map] = SmallMap;
        }

        public void Copy(DarkCloud2Options Source)
        {
            Source.ArrayChoice.CopyTo(ArrayChoice, 0);
        }

        public static int GetChoiceCount(Lines Line)
        {
            if (Line == Lines.Map)
            {
                return MapChoiceCount;
            }

            return 2;
        }

        public int GetChoice(Lines Line)
        {
            return ArrayChoice[(int)Line];
        }

        /// <summary>
        /// Without the monsters' life there is no rage counter either.
        /// </summary>
        public void SetChoice(Lines Line, int Choice)
        {
            if (Line == Lines.AngerCounter && GetChoice(Lines.EnemyLife) == 1)
            {
                return;
            }

            ArrayChoice[(int)Line] = Choice;
            if (Line == Lines.EnemyLife && Choice == 1)
            {
                ArrayChoice[(int)Lines.AngerCounter] = 1;
            }
        }

        public void Save(BinaryWriter BW)
        {
            foreach (int ActiveChoice in ArrayChoice)
            {
                BW.Write((byte)ActiveChoice);
            }
        }

        public void Load(BinaryReader BR)
        {
            for (int C = 0; C < ArrayChoice.Length; ++C)
            {
                ArrayChoice[C] = BR.ReadByte();
            }
        }
    }
}
