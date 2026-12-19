using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Opens or closes a built door at once, with its partner leaf. Continues through Refused when the door is not loaded, gone,
    // swinging or blocked by someone.
    public class SetDoorTrigger : WorldTrigger
    {
        private WorldDoorReference _Door;
        private bool _Open;

        public SetDoorTrigger(WorldLogic Logic)
            : base(Logic, "Open or close door", new string[] { "Run" }, new string[] { "Done", "Refused" })
        {
            _Door = new WorldDoorReference();
            _Open = true;
        }

        public override void Save(BinaryWriter BW)
        {
            _Door.Write(BW);
            BW.Write(_Open);
        }

        public override void Load(BinaryReader BR)
        {
            _Door = new WorldDoorReference(BR);
            _Open = BR.ReadBoolean();
        }

        public override void Update(int Index)
        {
            string Refusal;
            if (_Door.SetOpen(Logic, _Open, out Refusal))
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
            SetDoorTrigger NewTrigger = new SetDoorTrigger(Logic);
            NewTrigger._Door = _Door;
            NewTrigger._Open = _Open;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Door"),
        DescriptionAttribute("The door leaf to open or close. Pick it in the world.")]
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
        DescriptionAttribute("True opens the door, false closes it."),
        DefaultValueAttribute(true)]
        public bool Open
        {
            get
            {
                return _Open;
            }
            set
            {
                _Open = value;
            }
        }

        #endregion
    }
}
