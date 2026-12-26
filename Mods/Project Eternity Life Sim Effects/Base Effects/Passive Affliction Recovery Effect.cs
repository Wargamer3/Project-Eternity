using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The successes of the character against an affliction it already has bring it down faster, and a virulent one goes down at each of them.
    public sealed class PassiveAfflictionRecoveryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Affliction Recovery";

        private string _SaveName = "Fortitude";
        private string _AfflictionTypes = "Disease|Poison";
        private int _AddedStages = 1;

        public PassiveAfflictionRecoveryEffect()
            : base(Name, false)
        {
        }

        public PassiveAfflictionRecoveryEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SaveName = BR.ReadString();
            _AfflictionTypes = BR.ReadString();
            _AddedStages = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SaveName);
            BW.Write(_AfflictionTypes);
            BW.Write(_AddedStages);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Afflictions.ListRecovery.Add(new AfflictionRecovery(_SaveName, _AfflictionTypes, _AddedStages));
            return _AfflictionTypes + " go down " + _AddedStages + " more";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAfflictionRecoveryEffect NewEffect = new PassiveAfflictionRecoveryEffect(Params);
            NewEffect._SaveName = _SaveName;
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._AddedStages = _AddedStages;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAfflictionRecoveryEffect CopyEffect = (PassiveAfflictionRecoveryEffect)Copy;
            _SaveName = CopyEffect._SaveName;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
            _AddedStages = CopyEffect._AddedStages;
        }

        #region Properties

        [Category("Affliction")]
        [Description("The save the affliction asks for, such as Fortitude.")]
        [DefaultValue("Fortitude")]
        public string SaveName
        {
            get
            {
                return _SaveName;
            }

            set
            {
                _SaveName = value;
            }
        }

        [Category("Affliction")]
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

        [Category("Affliction")]
        [Description("How many more stages each success takes from it.")]
        [DefaultValue(1)]
        public int AddedStages
        {
            get
            {
                return _AddedStages;
            }

            set
            {
                _AddedStages = value;
            }
        }

        #endregion
    }
}
