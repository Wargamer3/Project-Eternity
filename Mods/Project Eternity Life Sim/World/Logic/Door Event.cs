using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Door opened or Door closed: fires on the frame after a character or an action swings the chosen door.
    public class DoorEvent : MapEvent
    {
        readonly WorldLogic Logic;
        private WorldDoorReference _Door;

        public DoorEvent(WorldLogic Logic, string Name, string OutputName)
            : base(140, 70, Name, new string[0], new string[] { OutputName })
        {
            this.Logic = Logic;
            _Door = new WorldDoorReference();
        }

        public override void Save(BinaryWriter BW)
        {
            _Door.Write(BW);
        }

        public override void Load(BinaryReader BR)
        {
            _Door = new WorldDoorReference(BR);
        }

        public override bool IsValid()
        {
            return Logic.EventDoorLeaf != null && (_Door.IsLeaf(Logic.EventDoorLeaf) || (Logic.EventOtherDoorLeaf != null && _Door.IsLeaf(Logic.EventOtherDoorLeaf)));
        }

        public override MapScript CopyScript()
        {
            DoorEvent NewEvent = new DoorEvent(Logic, Name, ArrayNameCondition[0]);
            NewEvent._Door = _Door;
            return NewEvent;
        }

        #region Properties

        [CategoryAttribute("Door"),
        DescriptionAttribute("The door whose leaf swings. Either leaf of a double door counts.")]
        public WorldDoorReference Door
        {
            get
            {
                return _Door;
            }
            set
            {
                _Door = value;
            }
        }

        #endregion
    }
}
