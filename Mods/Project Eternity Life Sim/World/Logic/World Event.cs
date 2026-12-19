using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An event without settings, such as World start.
    public class WorldEvent : MapEvent
    {
        public WorldEvent(string Name, string[] ArrayNameCondition)
            : base(140, 70, Name, new string[0], ArrayNameCondition)
        {
        }

        public override void Save(BinaryWriter BW)
        {
        }

        public override void Load(BinaryReader BR)
        {
        }

        public override bool IsValid()
        {
            return true;
        }

        public override MapScript CopyScript()
        {
            return new WorldEvent(Name, ArrayNameCondition);
        }
    }
}
