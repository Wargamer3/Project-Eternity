using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's battle form has these Speeds instead of the creature's. Added at the Spell Cast moment, usually for one of the spell's choices. A fly Speed needs a Spell Flight effect too.
    public sealed class SpellBattleFormSpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Battle Form Speed";

        private int _LandSpeedFeet = 25;
        private int _FlySpeedFeet = 0;

        public SpellBattleFormSpeedEffect()
            : base(Name, false)
        {
        }

        public SpellBattleFormSpeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LandSpeedFeet = BR.ReadInt32();
            _FlySpeedFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LandSpeedFeet);
            BW.Write(_FlySpeedFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.Form == null)
            {
                LastingSpell.Form = new BattleForm();
            }

            LastingSpell.Form.LandSpeedFeet = _LandSpeedFeet;
            LastingSpell.Form.FlySpeedFeet = _FlySpeedFeet;
            return "Battle Form Speed";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBattleFormSpeedEffect NewEffect = new SpellBattleFormSpeedEffect(Params);
            NewEffect._LandSpeedFeet = _LandSpeedFeet;
            NewEffect._FlySpeedFeet = _FlySpeedFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBattleFormSpeedEffect CopyEffect = (SpellBattleFormSpeedEffect)Copy;
            _LandSpeedFeet = CopyEffect._LandSpeedFeet;
            _FlySpeedFeet = CopyEffect._FlySpeedFeet;
        }

        #region Properties

        [Category("Battle Form")]
        [Description("Land Speed of the form. 0 for a form without one, such as a shark.")]
        [DefaultValue(25)]
        public int LandSpeedFeet
        {
            get
            {
                return _LandSpeedFeet;
            }
            set
            {
                _LandSpeedFeet = value;
            }
        }

        [Category("Battle Form")]
        [Description("Fly Speed of the form. 0 for none.")]
        [DefaultValue(0)]
        public int FlySpeedFeet
        {
            get
            {
                return _FlySpeedFeet;
            }
            set
            {
                _FlySpeedFeet = value;
            }
        }

        #endregion
    }
}
