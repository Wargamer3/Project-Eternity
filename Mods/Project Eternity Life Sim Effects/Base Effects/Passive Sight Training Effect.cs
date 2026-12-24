using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character fights those it can hardly see better, as one that learned to fight blind. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveSightTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Sight Training";

        private bool _IgnoresConcealment = true;
        private int _HiddenDifficulty = 5;
        private bool _LocatesAdjacentCreatures = true;

        public PassiveSightTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveSightTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IgnoresConcealment = BR.ReadBoolean();
            _HiddenDifficulty = BR.ReadInt32();
            _LocatesAdjacentCreatures = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IgnoresConcealment);
            BW.Write(_HiddenDifficulty);
            BW.Write(_LocatesAdjacentCreatures);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SightTraining Training = Params.BattleContext.Self.Combat.SightTraining;
            Training.IgnoresConcealment |= _IgnoresConcealment;
            Training.HiddenDifficulty = Math.Min(Training.HiddenDifficulty, _HiddenDifficulty);
            Training.LocatesAdjacentCreatures |= _LocatesAdjacentCreatures;
            return "Fights the unseen";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSightTrainingEffect NewEffect = new PassiveSightTrainingEffect(Params);
            NewEffect._IgnoresConcealment = _IgnoresConcealment;
            NewEffect._HiddenDifficulty = _HiddenDifficulty;
            NewEffect._LocatesAdjacentCreatures = _LocatesAdjacentCreatures;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSightTrainingEffect CopyEffect = (PassiveSightTrainingEffect)Copy;
            _IgnoresConcealment = CopyEffect._IgnoresConcealment;
            _HiddenDifficulty = CopyEffect._HiddenDifficulty;
            _LocatesAdjacentCreatures = CopyEffect._LocatesAdjacentCreatures;
        }

        #region Properties

        [Category("Sight")]
        [Description("The character needs no flat check to target a concealed creature.")]
        [DefaultValue(true)]
        public bool IgnoresConcealment
        {
            get
            {
                return _IgnoresConcealment;
            }
            set
            {
                _IgnoresConcealment = value;
            }
        }

        [Category("Sight")]
        [Description("The DC of its flat check to target a hidden creature, 11 for the usual one. With a lower one, it isn't off-guard to that creature for being hidden.")]
        [DefaultValue(5)]
        public int HiddenDifficulty
        {
            get
            {
                return _HiddenDifficulty;
            }
            set
            {
                _HiddenDifficulty = value;
            }
        }

        [Category("Sight")]
        [Description("A creature of its level or lower beside it that it doesn't detect is only hidden from it.")]
        [DefaultValue(true)]
        public bool LocatesAdjacentCreatures
        {
            get
            {
                return _LocatesAdjacentCreatures;
            }
            set
            {
                _LocatesAdjacentCreatures = value;
            }
        }

        #endregion
    }
}
