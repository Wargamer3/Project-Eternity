using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character is immune to the damage type, or is not when Immune is false, as a creature that can bleed.
    public sealed class SelfDamageImmunityRequirement : LifeSimRequirement
    {
        private string _DamageType = "Bleed";
        private bool _Immune = false;

        public SelfDamageImmunityRequirement()
            : this(null)
        {
        }

        public SelfDamageImmunityRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Self Damage Immunity", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _Immune = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_Immune);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.IsImmune(_DamageType) == _Immune;
        }

        public override BaseSkillRequirement Copy()
        {
            SelfDamageImmunityRequirement NewRequirement = new SelfDamageImmunityRequirement(Params);

            NewRequirement._DamageType = _DamageType;
            NewRequirement._Immune = _Immune;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SelfDamageImmunityRequirement CopyRequirement = (SelfDamageImmunityRequirement)Copy;

            _DamageType = CopyRequirement._DamageType;
            _Immune = CopyRequirement._Immune;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage type, such as Bleed.")]
        [DefaultValue("Bleed")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [Category("Damage")]
        [Description("True when the character must be immune to the type, false when it must not.")]
        [DefaultValue(false)]
        public bool Immune
        {
            get
            {
                return _Immune;
            }
            set
            {
                _Immune = value;
            }
        }

        #endregion
    }
}
