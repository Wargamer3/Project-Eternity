using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction lets the character Step before it takes the damage of the area.
    // It then resists that damage by its level, plus its Dexterity modifier when the Step took it out of the area.
    public sealed class AreaDamageStepEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Area Damage Step";

        private int _MinimumSpeedFeet = 10;
        private int _DistanceFeet = 5;

        public AreaDamageStepEffect()
            : base(Name, false)
        {
        }

        public AreaDamageStepEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumSpeedFeet = BR.ReadInt32();
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumSpeedFeet);
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            AreaDamageStepChoice OfferedStep = Params.AreaDamageContext.OfferedStep;
            OfferedStep.Step = new StepDistance(_MinimumSpeedFeet, _DistanceFeet);
            OfferedStep.ResistanceInsideArea = TraitOwner.Level;
            OfferedStep.ResistanceOutsideArea = Math.Max(0, TraitOwner.Level + TraitOwner.DEX);

            return "Step offered";
        }

        protected override BaseEffect DoCopy()
        {
            AreaDamageStepEffect NewEffect = new AreaDamageStepEffect(Params);

            NewEffect._MinimumSpeedFeet = _MinimumSpeedFeet;
            NewEffect._DistanceFeet = _DistanceFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AreaDamageStepEffect CopyEffect = (AreaDamageStepEffect)Copy;

            _MinimumSpeedFeet = CopyEffect._MinimumSpeedFeet;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Movement")]
        [Description("Minimum land Speed in feet needed to Step out of the area.")]
        [DefaultValue(10)]
        public int MinimumSpeedFeet
        {
            get
            {
                return _MinimumSpeedFeet;
            }
            set
            {
                _MinimumSpeedFeet = value;
            }
        }

        [Category("Movement")]
        [Description("Maximum distance in feet of the Step out of the area.")]
        [DefaultValue(5)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
