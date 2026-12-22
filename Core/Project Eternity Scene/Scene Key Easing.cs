using System;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The easing of one key as a scene file stores it, on the frame of its key and after it. Keys moving at a constant speed don't have one.
    /// </summary>
    public sealed class SceneKeyEasing : SceneKeySetting
    {
        public enum Easings { Linear, EaseIn, EaseOut, EaseInOut, Smooth }

        private Easings Easing;

        public SceneKeyEasing()
            : this(0, string.Empty, 0, Easings.Linear)
        {
        }

        public SceneKeyEasing(int Frame, string KeyType, int KeyIndex, Easings Easing)
            : base("KeyEasing", Frame, KeyType, KeyIndex)
        {
            this.Easing = Easing;
        }

        /// <summary>
        /// How far along the movement is once part of its time has passed, both from 0 to 1. A smooth movement also depends on the keys around it:
        /// the tracks sample it themselves.
        /// </summary>
        public static float GetProgress(Easings Easing, float ElapsedTime)
        {
            switch (Easing)
            {
                case Easings.EaseIn:
                    return ElapsedTime * ElapsedTime;

                case Easings.EaseOut:
                    return ElapsedTime * (2 - ElapsedTime);

                case Easings.EaseInOut:
                    return ElapsedTime * ElapsedTime * (3 - 2 * ElapsedTime);

                default:
                    return ElapsedTime;
            }
        }

        /// <summary>
        /// The speed a movement starts at, compared to its average speed.
        /// </summary>
        public static float GetStartSpeed(Easings Easing)
        {
            switch (Easing)
            {
                case Easings.EaseIn:
                case Easings.EaseInOut:
                    return 0;

                case Easings.EaseOut:
                    return 2;

                default:
                    return 1;
            }
        }

        /// <summary>
        /// The speed a movement ends at, compared to its average speed.
        /// </summary>
        public static float GetEndSpeed(Easings Easing)
        {
            switch (Easing)
            {
                case Easings.EaseOut:
                case Easings.EaseInOut:
                    return 0;

                case Easings.EaseIn:
                    return 2;

                default:
                    return 1;
            }
        }

        public override void Load(BinaryReader BR)
        {
            KeyType = BR.ReadString();
            KeyIndex = BR.ReadInt32();
            Easing = Enum.Parse<Easings>(BR.ReadString());
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(KeyType);
            BW.Write(KeyIndex);
            BW.Write(Easing.ToString());
        }

        public override SceneEvent Copy()
        {
            return new SceneKeyEasing();
        }

        public override void GiveToKey(SceneMovingKey MovingKey)
        {
            MovingKey.Easing = Easing;
        }
    }
}
