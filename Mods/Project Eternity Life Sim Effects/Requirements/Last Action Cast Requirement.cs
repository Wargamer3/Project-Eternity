using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last thing the character did this turn was to cast a spell, before the action the requirement belongs to.
    public sealed class LastActionCastRequirement : LifeSimRequirement
    {
        private string _SourceName = "";

        public LastActionCastRequirement()
            : this(null)
        {
        }

        public LastActionCastRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Last Action Cast", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SourceName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SourceName);
        }

        public override bool CanActivatePassive()
        {
            CastableSpell LastCast = Params.SpellCastContext.LastingSpell.SourceCastableSpell.Opening.FollowedCast;
            return LastCast != null && (_SourceName.Length == 0 || string.Equals(LastCast.GetSourceName(), _SourceName, StringComparison.OrdinalIgnoreCase));
        }

        public override BaseSkillRequirement Copy()
        {
            LastActionCastRequirement NewRequirement = new LastActionCastRequirement(Params);
            NewRequirement._SourceName = _SourceName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastActionCastRequirement CopyRequirement = (LastActionCastRequirement)Copy;
            _SourceName = CopyRequirement._SourceName;
        }

        #region Properties

        [Category("Spell")]
        [Description("The spellcasting source of the spell, such as Warden Spells. Empty for any.")]
        [DefaultValue("")]
        public string SourceName
        {
            get
            {
                return _SourceName;
            }
            set
            {
                _SourceName = value;
            }
        }

        #endregion
    }
}
