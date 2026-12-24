using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last Strike of the spell takes a penalty to its attack roll, unless its weapon has one of the spared traits, as the second blow of a pair with a weapon that isn't
    // agile. Runs at the Spell Cast moment, after the Strike.
    public sealed class SpellStrikeRollPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Roll Penalty";

        private int _Penalty = 2;
        private string _SparedTraitPaths = "";

        public SpellStrikeRollPenaltyEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeRollPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Penalty = BR.ReadInt32();
            _SparedTraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Penalty);
            BW.Write(_SparedTraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count > 0)
            {
                SpellStrikeRules LastStrikeRules = ListStrike[ListStrike.Count - 1];
                LastStrikeRules.RollPenalty = _Penalty;
                LastStrikeRules.ListSparedTraitPath.AddRange(_SparedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            }

            return "-" + _Penalty + " to the attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeRollPenaltyEffect NewEffect = new SpellStrikeRollPenaltyEffect(Params);
            NewEffect._Penalty = _Penalty;
            NewEffect._SparedTraitPaths = _SparedTraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeRollPenaltyEffect CopyEffect = (SpellStrikeRollPenaltyEffect)Copy;
            _Penalty = CopyEffect._Penalty;
            _SparedTraitPaths = CopyEffect._SparedTraitPaths;
        }

        #region Properties

        [Category("Strike")]
        [Description("The penalty to the attack roll.")]
        [DefaultValue(2)]
        public int Penalty
        {
            get
            {
                return _Penalty;
            }
            set
            {
                _Penalty = value;
            }
        }

        [Category("Strike")]
        [Description("Paths of the weapon traits that take no penalty, separated by |, relative to Life Sim/Traits and without the extension. Empty when every weapon takes it.")]
        [DefaultValue("")]
        public string SparedTraitPaths
        {
            get
            {
                return _SparedTraitPaths;
            }
            set
            {
                _SparedTraitPaths = value;
            }
        }

        #endregion
    }
}
