using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon the user of the spell chose among its own (Spell Offers Own Items) and the one in the hand of the creature trade places.
    public sealed class SpellTradesWeaponsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Trades Weapons";

        private string _When = "Failure";
        private float _MaximumBulk = 0.1f;

        public SpellTradesWeaponsEffect()
            : base(Name, false)
        {
        }

        public SpellTradesWeaponsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _MaximumBulk = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_MaximumBulk);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.NeedsResult = true;
            Params.SpellCastContext.ListFollowUp.Add(new SpellItemTradeFollowUp(_When, Convert.ToInt64(_MaximumBulk * 10f)));
            return "Trades weapons";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTradesWeaponsEffect NewEffect = new SpellTradesWeaponsEffect(Params);
            NewEffect._When = _When;
            NewEffect._MaximumBulk = _MaximumBulk;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTradesWeaponsEffect CopyEffect = (SpellTradesWeaponsEffect)Copy;
            _When = CopyEffect._When;
            _MaximumBulk = CopyEffect._MaximumBulk;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees at which it happens, separated by |, as Failure for a failure or worse, FailureOnly or Success.")]
        [DefaultValue("Failure")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        [Category("Item")]
        [Description("The most Bulk the weapon of the creature can have: 0.1 for a light one.")]
        [DefaultValue(0.1f)]
        public float MaximumBulk
        {
            get
            {
                return _MaximumBulk;
            }

            set
            {
                _MaximumBulk = value;
            }
        }

        #endregion
    }
}
