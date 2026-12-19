using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Interrupts a character to walk them to a point, after which they return to their plans. Continues through Refused when
    // the character or the point is not loaded, the character is a player or no path reaches the point.
    public class SendPersonTrigger : WorldTrigger
    {
        public enum Walkers { EventCharacter, SpecificNpc }

        private Walkers _Walker;
        private WorldPersonReference _Person;
        private WorldPointReference _Destination;

        public SendPersonTrigger(WorldLogic Logic)
            : base(Logic, "Send NPC to a point", new string[] { "Run" }, new string[] { "Started", "Refused" })
        {
            _Walker = Walkers.SpecificNpc;
            _Person = new WorldPersonReference(string.Empty, string.Empty);
            _Destination = new WorldPointReference();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(System.Convert.ToByte(_Walker));
            _Person.Write(BW);
            _Destination.Write(BW);
        }

        public override void Load(BinaryReader BR)
        {
            _Walker = System.Enum.GetValues<Walkers>()[BR.ReadByte()];
            _Person = new WorldPersonReference(BR);
            _Destination = new WorldPointReference(BR);
        }

        public override void Update(int Index)
        {
            PlayerCharacter Walker = Logic.EventCharacter;
            if (_Walker == Walkers.SpecificNpc)
            {
                Walker = Logic.FindLoadedPerson(_Person);
            }
            if (Walker == null)
            {
                Logic.ExecuteRefusedScripts(this, 1, "Nobody to send is loaded.");
                return;
            }
            string Refusal;
            if (Logic.SendPerson(Walker, _Destination, out Refusal))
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
            SendPersonTrigger NewTrigger = new SendPersonTrigger(Logic);
            NewTrigger._Walker = _Walker;
            NewTrigger._Person = _Person;
            NewTrigger._Destination = _Destination;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Walker"),
        DescriptionAttribute("Who walks: the character who set off the event, or the character picked below."),
        DefaultValueAttribute(Walkers.SpecificNpc)]
        public Walkers Walker
        {
            get
            {
                return _Walker;
            }
            set
            {
                _Walker = value;
            }
        }

        [CategoryAttribute("Walker"),
        DescriptionAttribute("The character who walks when Walker is SpecificNpc. Pick them in the world.")]
        public WorldPersonReference Person
        {
            get
            {
                return _Person;
            }
            set
            {
                _Person = value;
            }
        }

        [CategoryAttribute("Destination"),
        DescriptionAttribute("The spot to walk to. Pick the ground or a building floor in the world.")]
        public WorldPointReference Destination
        {
            get
            {
                return _Destination;
            }
            set
            {
                _Destination = value;
            }
        }

        #endregion
    }
}
