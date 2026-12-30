using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects have a resistance that some damage goes through, as a body of shadow that resists everything but force. Added at the Spell Cast
    // moment.
    public sealed class SpellExceptedResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Excepted Resistance";

        private string _DamageTypes = "All";
        private int _Amount = 5;
        private string _Exceptions = "";
        private bool _DoubledAgainstNonmagical = false;

        public SpellExceptedResistanceEffect()
            : base(Name, false)
        {
        }

        public SpellExceptedResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
            _Exceptions = BR.ReadString();
            _DoubledAgainstNonmagical = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
            BW.Write(_Exceptions);
            BW.Write(_DoubledAgainstNonmagical);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<string> ListDamageType = new List<string>(_DamageTypes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Params.SpellCastContext.LastingSpell.ListResistance.Add(new ActiveSpellResistance(ListDamageType, _Amount, _Exceptions, _DoubledAgainstNonmagical));
            return "Resistance " + _Amount + " to " + _DamageTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellExceptedResistanceEffect NewEffect = new SpellExceptedResistanceEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            NewEffect._Exceptions = _Exceptions;
            NewEffect._DoubledAgainstNonmagical = _DoubledAgainstNonmagical;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellExceptedResistanceEffect CopyEffect = (SpellExceptedResistanceEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
            _Exceptions = CopyEffect._Exceptions;
            _DoubledAgainstNonmagical = CopyEffect._DoubledAgainstNonmagical;
        }

        #region Properties

        [Category("Resistance")]
        [Description("Damage types resisted, separated by commas, or All.")]
        [DefaultValue("All")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Resistance")]
        [Description("The resistance.")]
        [DefaultValue(5)]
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

        [Category("Resistance")]
        [Description("The damage types and the traits of damage it doesn't count against, separated by |, as Force|Ghost Touch.")]
        [DefaultValue("")]
        public string Exceptions
        {
            get
            {
                return _Exceptions;
            }

            set
            {
                _Exceptions = value;
            }
        }

        [Category("Resistance")]
        [Description("True when it counts twice against damage that isn't magical.")]
        [DefaultValue(false)]
        public bool DoubledAgainstNonmagical
        {
            get
            {
                return _DoubledAgainstNonmagical;
            }

            set
            {
                _DoubledAgainstNonmagical = value;
            }
        }

        #endregion
    }
}
