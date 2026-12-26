using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The care someone gives the character against its afflictions does more, once it helps at all.
    public sealed class PassiveAfflictionCareEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Affliction Care";

        private string _AfflictionTypes = "Disease|Poison";
        private int _CircumstanceBonus = 4;
        private bool _ImprovesSuccess = true;

        public PassiveAfflictionCareEffect()
            : base(Name, false)
        {
        }

        public PassiveAfflictionCareEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionTypes = BR.ReadString();
            _CircumstanceBonus = BR.ReadInt32();
            _ImprovesSuccess = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AfflictionTypes);
            BW.Write(_CircumstanceBonus);
            BW.Write(_ImprovesSuccess);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListPatientCare.Add(new AfflictionCare(_AfflictionTypes, _CircumstanceBonus, _ImprovesSuccess, false, 0));
            return "Care does more";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAfflictionCareEffect NewEffect = new PassiveAfflictionCareEffect(Params);
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._CircumstanceBonus = _CircumstanceBonus;
            NewEffect._ImprovesSuccess = _ImprovesSuccess;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAfflictionCareEffect CopyEffect = (PassiveAfflictionCareEffect)Copy;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
            _CircumstanceBonus = CopyEffect._CircumstanceBonus;
            _ImprovesSuccess = CopyEffect._ImprovesSuccess;
        }

        #region Properties

        [Category("Care")]
        [Description("The types of affliction, separated by |: Curse, Disease or Poison.")]
        [DefaultValue("Disease|Poison")]
        public string AfflictionTypes
        {
            get
            {
                return _AfflictionTypes;
            }

            set
            {
                _AfflictionTypes = value;
            }
        }

        [Category("Care")]
        [Description("The circumstance bonus to its save under such care.")]
        [DefaultValue(4)]
        public int CircumstanceBonus
        {
            get
            {
                return _CircumstanceBonus;
            }

            set
            {
                _CircumstanceBonus = value;
            }
        }

        [Category("Care")]
        [Description("A success of that save is a critical success.")]
        [DefaultValue(true)]
        public bool ImprovesSuccess
        {
            get
            {
                return _ImprovesSuccess;
            }

            set
            {
                _ImprovesSuccess = value;
            }
        }

        #endregion
    }
}
