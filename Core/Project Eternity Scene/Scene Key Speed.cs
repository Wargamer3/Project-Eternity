using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The speeds of one key as a scene file stores them, on the frame of its key and after it. Keys whose speed comes from the keys around them don't have one.
    /// </summary>
    public sealed class SceneKeySpeed : SceneKeySetting
    {
        private string ArrivalSpeed;
        private string DepartureSpeed;

        public SceneKeySpeed()
            : this(0, string.Empty, 0, string.Empty, string.Empty)
        {
        }

        public SceneKeySpeed(int Frame, string KeyType, int KeyIndex, string ArrivalSpeed, string DepartureSpeed)
            : base("KeySpeed", Frame, KeyType, KeyIndex)
        {
            this.ArrivalSpeed = ArrivalSpeed;
            this.DepartureSpeed = DepartureSpeed;
        }

        public override void Load(BinaryReader BR)
        {
            KeyType = BR.ReadString();
            KeyIndex = BR.ReadInt32();
            ArrivalSpeed = BR.ReadString();
            DepartureSpeed = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(KeyType);
            BW.Write(KeyIndex);
            BW.Write(ArrivalSpeed);
            BW.Write(DepartureSpeed);
        }

        public override SceneEvent Copy()
        {
            return new SceneKeySpeed();
        }

        public override void GiveToKey(SceneMovingKey MovingKey)
        {
            MovingKey.ArrivalSpeed = ArrivalSpeed;
            MovingKey.DepartureSpeed = DepartureSpeed;
        }
    }
}
