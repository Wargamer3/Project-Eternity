using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target takes less damage from the triggering attack once its defenses applied, by an amount that grows with the level of the character.
    public sealed class TargetedAttackLevelDamageReductionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Level Damage Reduction";

        private int _Amount = 2;
        private int _LevelsPerPoint = 1;

        public TargetedAttackLevelDamageReductionEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackLevelDamageReductionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
            _LevelsPerPoint = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
            BW.Write(_LevelsPerPoint);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            int Reduction = _Amount;
            if (_LevelsPerPoint > 0)
            {
                Reduction += Params.BattleContext.Self.Level / _LevelsPerPoint;
            }

            UsedReaction.DamageReduction = Math.Max(UsedReaction.DamageReduction, Reduction);
            return "Damage reduction " + Reduction;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackLevelDamageReductionEffect NewEffect = new TargetedAttackLevelDamageReductionEffect(Params);
            NewEffect._Amount = _Amount;
            NewEffect._LevelsPerPoint = _LevelsPerPoint;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TargetedAttackLevelDamageReductionEffect CopyEffect = (TargetedAttackLevelDamageReductionEffect)Copy;
            _Amount = CopyEffect._Amount;
            _LevelsPerPoint = CopyEffect._LevelsPerPoint;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The damage taken off at any level.")]
        [DefaultValue(2)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        [Category("Reaction")]
        [Description("How many levels take 1 more damage off. 0 for none.")]
        [DefaultValue(1)]
        public int LevelsPerPoint
        {
            get
            {
                return _LevelsPerPoint;
            }

            set
            {
                _LevelsPerPoint = value;
            }
        }

        #endregion
    }
}
