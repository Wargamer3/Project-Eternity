using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a lasting spell or action of the character, or one shared with it, keeps a mark on the opponent, as the weakness it found in a foe. A cast the AI weighs
    // counts as if it had succeeded.
    public sealed class OpponentMarkedRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";
        private string _MarkName = "Marked";
        private bool _IncludesSameKind = false;

        public OpponentMarkedRequirement()
            : this(null)
        {
        }

        public OpponentMarkedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Marked", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _MarkName = BR.ReadString();
            _IncludesSameKind = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_MarkName);
            BW.Write(_IncludesSameKind);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (Opponent == null)
            {
                return false;
            }

            foreach (PlayerCharacter MarkedCreature in MarkedCreatures.GetMarkedCreatures(Params.BattleContext, _SpellPath, _MarkName))
            {
                if (MarkedCreature == Opponent || (_IncludesSameKind && MarkedCreatures.IsSameKind(MarkedCreature, Opponent)))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentMarkedRequirement NewRequirement = new OpponentMarkedRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            NewRequirement._MarkName = _MarkName;
            NewRequirement._IncludesSameKind = _IncludesSameKind;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentMarkedRequirement CopyRequirement = (OpponentMarkedRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
            _MarkName = CopyRequirement._MarkName;
            _IncludesSameKind = CopyRequirement._IncludesSameKind;
        }

        #region Properties

        [Category("Mark")]
        [Description("Path of the spell or action that keeps the mark, under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }

            set
            {
                _SpellPath = value;
            }
        }

        [Category("Mark")]
        [Description("The name of the mark, as the effect that gives it says.")]
        [DefaultValue("Marked")]
        public string MarkName
        {
            get
            {
                return _MarkName;
            }

            set
            {
                _MarkName = value;
            }
        }

        [Category("Mark")]
        [Description("The other creatures of the same bestiary entry as the marked one count too.")]
        [DefaultValue(false)]
        public bool IncludesSameKind
        {
            get
            {
                return _IncludesSameKind;
            }

            set
            {
                _IncludesSameKind = value;
            }
        }

        #endregion
    }
}
