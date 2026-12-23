using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the creature the moment acts on has the mark of the spell (Spell Marks Creature), or its user.
    public sealed class SpellCreatureMarkRequirement : LifeSimRequirement
    {
        private string _MarkName = "Marked";
        private bool _OnSpellUser = false;
        private bool _Excluded = false;

        public SpellCreatureMarkRequirement()
            : this(null)
        {
        }

        public SpellCreatureMarkRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Creature Mark", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MarkName = BR.ReadString();
            _OnSpellUser = BR.ReadBoolean();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MarkName);
            BW.Write(_OnSpellUser);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            PlayerCharacter MarkedCreature = Params.BattleContext.Opponent;
            if (_OnSpellUser)
            {
                MarkedCreature = LastingSpell.SpellUser;
            }

            return LastingSpell.HasMark(MarkedCreature, _MarkName) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCreatureMarkRequirement NewRequirement = new SpellCreatureMarkRequirement(Params);
            NewRequirement._MarkName = _MarkName;
            NewRequirement._OnSpellUser = _OnSpellUser;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCreatureMarkRequirement CopyRequirement = (SpellCreatureMarkRequirement)Copy;
            _MarkName = CopyRequirement._MarkName;
            _OnSpellUser = CopyRequirement._OnSpellUser;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Mark")]
        [Description("The name of the mark.")]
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
        [Description("The mark is on the spell user instead of the opponent.")]
        [DefaultValue(false)]
        public bool OnSpellUser
        {
            get
            {
                return _OnSpellUser;
            }
            set
            {
                _OnSpellUser = value;
            }
        }

        [Category("Mark")]
        [Description("Valid when the creature doesn't have it instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
