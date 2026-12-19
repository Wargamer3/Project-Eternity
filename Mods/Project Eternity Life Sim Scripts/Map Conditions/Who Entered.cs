using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Checks who set off the event: the player, any other character, or one character in particular.
    public class WhoEnteredCondition : WorldCondition
    {
        public enum Visitors { Player, AnyNpc, SpecificNpc }

        private Visitors _Visitor;
        private WorldPersonReference _Person;

        public WhoEnteredCondition(WorldLogic Logic)
            : base(Logic, "Who entered", new string[] { "Check" }, new string[] { "Yes", "No" })
        {
            _Visitor = Visitors.Player;
            _Person = new WorldPersonReference(string.Empty, string.Empty);
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(System.Convert.ToByte(_Visitor));
            _Person.Write(BW);
        }

        public override void Load(BinaryReader BR)
        {
            _Visitor = System.Enum.GetValues<Visitors>()[BR.ReadByte()];
            _Person = new WorldPersonReference(BR);
        }

        public override void Update(int Index)
        {
            if (IsVisitor(Logic.EventCharacter))
            {
                Logic.ExecuteFollowingScripts(this, 0);
            }
            else
            {
                Logic.ExecuteFollowingScripts(this, 1);
            }
        }

        bool IsVisitor(PlayerCharacter Person)
        {
            if (Person == null)
            {
                return false;
            }
            switch (_Visitor)
            {
                case Visitors.Player:
                    return Logic.IsPlayer(Person);

                case Visitors.AnyNpc:
                    return !Logic.IsPlayer(Person);

                default:
                    return _Person.IsPerson(Person);
            }
        }

        public override MapScript CopyScript()
        {
            WhoEnteredCondition NewCondition = new WhoEnteredCondition(Logic);
            NewCondition._Visitor = _Visitor;
            NewCondition._Person = _Person;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Visitor"),
        DescriptionAttribute("Who the event's character must be: the player, any other character, or the character set below."),
        DefaultValueAttribute(Visitors.Player)]
        public Visitors Visitor
        {
            get
            {
                return _Visitor;
            }
            set
            {
                _Visitor = value;
            }
        }

        [CategoryAttribute("Visitor"),
        DescriptionAttribute("The character to check for when Visitor is SpecificNpc.")]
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

        #endregion
    }
}
