using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the spell is cast with its amp, or while it is cast without it, for what the amp replaces, such as the damage of a psi cantrip.
    public sealed class SpellAmpedRequirement : LifeSimRequirement
    {
        private bool _Amped = true;

        public SpellAmpedRequirement()
            : this(null)
        {
        }

        public SpellAmpedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Amped", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amped = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Amped);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.Amped == _Amped;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellAmpedRequirement NewRequirement = new SpellAmpedRequirement(Params);
            NewRequirement._Amped = _Amped;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellAmpedRequirement CopyRequirement = (SpellAmpedRequirement)Copy;
            _Amped = CopyRequirement._Amped;
        }

        #region Properties

        [Category("Spell")]
        [Description("True for what the spell's amp does, valid only for an amped cast. False for what the amp replaces, valid only for a cast without it.")]
        [DefaultValue(true)]
        public bool Amped
        {
            get
            {
                return _Amped;
            }
            set
            {
                _Amped = value;
            }
        }

        #endregion
    }
}
