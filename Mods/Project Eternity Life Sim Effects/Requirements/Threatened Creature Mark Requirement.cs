using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the creature the trigger is about, as the one that would take damage, has a mark of the lasting spell, as the one a guardian protects.
    public sealed class ThreatenedCreatureMarkRequirement : LifeSimRequirement
    {
        private string _MarkName = "Marked";
        private bool _Excluded = false;

        public ThreatenedCreatureMarkRequirement()
            : this(null)
        {
        }

        public ThreatenedCreatureMarkRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Threatened Creature Mark", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MarkName = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MarkName);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.LastingSpell.HasMark(Params.BattleContext.ThreatenedCreature, _MarkName) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            ThreatenedCreatureMarkRequirement NewRequirement = new ThreatenedCreatureMarkRequirement(Params);
            NewRequirement._MarkName = _MarkName;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ThreatenedCreatureMarkRequirement CopyRequirement = (ThreatenedCreatureMarkRequirement)Copy;
            _MarkName = CopyRequirement._MarkName;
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
        [Description("True for a creature without it.")]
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
