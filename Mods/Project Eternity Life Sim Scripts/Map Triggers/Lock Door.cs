using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Locks or unlocks a built door, with its partner leaf. A locked shut door keeps the player and NPCs out; Open or close door
    // still works on it. Continues through Refused when the door is not loaded or gone.
    public class LockDoorTrigger : WorldTrigger
    {
        private WorldDoorReference _Door;
        private bool _Locked;

        public LockDoorTrigger(WorldLogic Logic)
            : base(Logic, "Lock or unlock door", new string[] { "Run" }, new string[] { "Done", "Refused" })
        {
            _Door = new WorldDoorReference();
            _Locked = true;
        }

        public override void Save(BinaryWriter BW)
        {
            _Door.Write(BW);
            BW.Write(_Locked);
        }

        public override void Load(BinaryReader BR)
        {
            _Door = new WorldDoorReference(BR);
            _Locked = BR.ReadBoolean();
        }

        public override void Update(int Index)
        {
            string Refusal;
            if (_Door.SetLocked(Logic, _Locked, out Refusal))
            {
                Logic.ExecuteFollowingScripts(this, 0);
            }
            else
            {
                Logic.ExecuteRefusedScripts(this, 1, Refusal);
            }
        }

        public override MapScript CopyScript()
        {
            LockDoorTrigger NewTrigger = new LockDoorTrigger(Logic);
            NewTrigger._Door = _Door;
            NewTrigger._Locked = _Locked;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Door"),
        DescriptionAttribute("The door leaf to lock or unlock. Pick it in the world.")]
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

        [CategoryAttribute("Door"),
        DescriptionAttribute("True locks the door, false unlocks it."),
        DefaultValueAttribute(true)]
        public bool Locked
        {
            get
            {
                return _Locked;
            }
            set
            {
                _Locked = value;
            }
        }

        #endregion
    }
}
