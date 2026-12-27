using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True for the use of a shared granted action with that number, as the first hand laid on a beacon, which heals more than the next.
    public sealed class GrantedActionUseRequirement : LifeSimRequirement
    {
        private int _UseNumber = 1;

        public GrantedActionUseRequirement()
            : this(null)
        {
        }

        public GrantedActionUseRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Granted Action Use", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _UseNumber = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_UseNumber);
        }

        public override bool CanActivatePassive()
        {
            ActiveSpell GrantingSpell = Params.SpellCastContext.LastingSpell.SourceCastableSpell.GrantingSpell;
            return GrantingSpell != null && GrantingSpell.SharedGrant != null && GrantingSpell.SharedGrant.UseCount + 1 == _UseNumber;
        }

        public override BaseSkillRequirement Copy()
        {
            GrantedActionUseRequirement NewRequirement = new GrantedActionUseRequirement(Params);
            NewRequirement._UseNumber = _UseNumber;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            GrantedActionUseRequirement CopyRequirement = (GrantedActionUseRequirement)Copy;
            _UseNumber = CopyRequirement._UseNumber;
        }

        #region Properties

        [Category("Granted Action")]
        [Description("The number of the use, from 1.")]
        [DefaultValue(1)]
        public int UseNumber
        {
            get
            {
                return _UseNumber;
            }

            set
            {
                _UseNumber = value;
            }
        }

        #endregion
    }
}
