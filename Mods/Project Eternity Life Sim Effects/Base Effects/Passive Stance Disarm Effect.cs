using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a circumstance bonus to Disarm and against it, and lets the character Disarm larger creatures, until it leaves its stance.
    public sealed class PassiveStanceDisarmEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Disarm";

        private int _DisarmBonus = 1;
        private int _DefenseBonus = 2;
        private int _SizeLimit = 2;

        public PassiveStanceDisarmEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceDisarmEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DisarmBonus = BR.ReadInt32();
            _DefenseBonus = BR.ReadInt32();
            _SizeLimit = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DisarmBonus);
            BW.Write(_DefenseBonus);
            BW.Write(_SizeLimit);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat StanceCombat = Params.BattleContext.Self.Combat;
            StanceCombat.StanceDisarmBonus = Math.Max(StanceCombat.StanceDisarmBonus, _DisarmBonus);
            StanceCombat.StanceDisarmDefenseBonus = Math.Max(StanceCombat.StanceDisarmDefenseBonus, _DefenseBonus);
            StanceCombat.StanceDisarmSizeLimit = Math.Max(StanceCombat.StanceDisarmSizeLimit, _SizeLimit);

            return "Disarm +" + _DisarmBonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceDisarmEffect NewEffect = new PassiveStanceDisarmEffect(Params);
            NewEffect._DisarmBonus = _DisarmBonus;
            NewEffect._DefenseBonus = _DefenseBonus;
            NewEffect._SizeLimit = _SizeLimit;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceDisarmEffect CopyEffect = (PassiveStanceDisarmEffect)Copy;
            _DisarmBonus = CopyEffect._DisarmBonus;
            _DefenseBonus = CopyEffect._DefenseBonus;
            _SizeLimit = CopyEffect._SizeLimit;
        }

        #region Properties

        [Category("Disarm")]
        [Description("Circumstance bonus to Athletics checks to Disarm while in the stance.")]
        [DefaultValue(1)]
        public int DisarmBonus
        {
            get
            {
                return _DisarmBonus;
            }
            set
            {
                _DisarmBonus = value;
            }
        }

        [Category("Disarm")]
        [Description("Circumstance bonus to the Reflex DC of the character against checks to Disarm it while in the stance.")]
        [DefaultValue(2)]
        public int DefenseBonus
        {
            get
            {
                return _DefenseBonus;
            }
            set
            {
                _DefenseBonus = value;
            }
        }

        [Category("Disarm")]
        [Description("Number of sizes larger than the character a creature can be and still be Disarmed by it while in the stance.")]
        [DefaultValue(2)]
        public int SizeLimit
        {
            get
            {
                return _SizeLimit;
            }
            set
            {
                _SizeLimit = value;
            }
        }

        #endregion
    }
}
