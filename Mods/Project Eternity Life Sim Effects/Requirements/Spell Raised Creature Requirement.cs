using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for a creature the spell brought back to life, or one that another lasting spell of its user did.
    public sealed class SpellRaisedCreatureRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";
        private bool _Excluded = false;

        public SpellRaisedCreatureRequirement()
            : this(null)
        {
        }

        public SpellRaisedCreatureRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Raised Creature", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (_SpellPath.Length == 0)
            {
                return LastingSpell.ListRaisedCreature.Contains(Params.BattleContext.Opponent) != _Excluded;
            }

            bool IsRaised = false;
            foreach (ActiveSpell OwnSpell in LastingSpell.SpellUser.ActiveSpells.GetCastSpells())
            {
                IsRaised |= OwnSpell.CastSpell.RelativePath == _SpellPath && OwnSpell.ListRaisedCreature.Contains(Params.BattleContext.Opponent);
            }

            return IsRaised != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellRaisedCreatureRequirement NewRequirement = new SpellRaisedCreatureRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellRaisedCreatureRequirement CopyRequirement = (SpellRaisedCreatureRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Effects")]
        [Description("Path of that other spell, relative to the Spells folder and without its extension. Empty for the spell itself.")]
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

        [Category("Effects")]
        [Description("True for a creature that was alive instead.")]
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
