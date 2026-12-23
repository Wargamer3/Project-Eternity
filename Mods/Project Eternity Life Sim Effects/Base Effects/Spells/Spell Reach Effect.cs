using System.IO;
using System.ComponentModel;
using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects reach farther while it lasts: with every melee attack, as one that grew, or only with their hands and the unarmed attacks named. Runs at
    // the Spell Cast moment.
    public sealed class SpellReachEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Reach";

        private int _BonusFeet = 5;
        private int _TinyBonusFeet = 5;
        private string _AttackNames = "";

        public SpellReachEffect()
            : base(Name, false)
        {
        }

        public SpellReachEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BonusFeet = BR.ReadInt32();
            _TinyBonusFeet = BR.ReadInt32();
            _AttackNames = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BonusFeet);
            BW.Write(_TinyBonusFeet);
            BW.Write(_AttackNames);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<string> ListAttackName = new List<string>(_AttackNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Params.SpellCastContext.LastingSpell.ListReach.Add(new SpellReach(_BonusFeet, _TinyBonusFeet, ListAttackName));
            return "Reach +" + _BonusFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellReachEffect NewEffect = new SpellReachEffect(Params);
            NewEffect._BonusFeet = _BonusFeet;
            NewEffect._TinyBonusFeet = _TinyBonusFeet;
            NewEffect._AttackNames = _AttackNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellReachEffect CopyEffect = (SpellReachEffect)Copy;
            _BonusFeet = CopyEffect._BonusFeet;
            _TinyBonusFeet = CopyEffect._TinyBonusFeet;
            _AttackNames = CopyEffect._AttackNames;
        }

        #region Properties

        [Category("Reach")]
        [Description("How much farther the creatures reach, in feet.")]
        [DefaultValue(5)]
        public int BonusFeet
        {
            get
            {
                return _BonusFeet;
            }
            set
            {
                _BonusFeet = value;
            }
        }

        [Category("Reach")]
        [Description("The same for a creature that is Tiny without the spell, in feet.")]
        [DefaultValue(5)]
        public int TinyBonusFeet
        {
            get
            {
                return _TinyBonusFeet;
            }
            set
            {
                _TinyBonusFeet = value;
            }
        }

        [Category("Reach")]
        [Description("The unarmed attacks that reach farther, separated by |, such as Fist|Claw. A spell with a range of touch does too. Empty for every melee attack.")]
        [DefaultValue("")]
        public string AttackNames
        {
            get
            {
                return _AttackNames;
            }
            set
            {
                _AttackNames = value;
            }
        }

        #endregion
    }
}
