using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage ignores a part of each resistance of the creature that would take it, as in a place full of magic. Runs at the Would Take Damage moment.
    public sealed class DamageIgnoresResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Damage Ignores Resistance";

        private int _Amount = 0;
        private bool _AddsLevel = false;

        public DamageIgnoresResistanceEffect()
            : base(Name, false)
        {
        }

        public DamageIgnoresResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
            _AddsLevel = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
            BW.Write(_AddsLevel);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int IgnoredResistance = _Amount;
            if (_AddsLevel)
            {
                IgnoredResistance += Params.BattleContext.Self.Level;
            }

            Params.DamageContext.Reactions.IgnoreResistance(Params.BattleContext.ThreatenedCreature, IgnoredResistance);
            return "Ignores " + IgnoredResistance + " of the resistances";
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            DamageIgnoresResistanceEffect NewEffect = new DamageIgnoresResistanceEffect(Params);
            NewEffect._Amount = _Amount;
            NewEffect._AddsLevel = _AddsLevel;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DamageIgnoresResistanceEffect CopyEffect = (DamageIgnoresResistanceEffect)Copy;
            _Amount = CopyEffect._Amount;
            _AddsLevel = CopyEffect._AddsLevel;
        }

        #region Properties

        [Category("Effects")]
        [Description("How much of a resistance it ignores.")]
        [DefaultValue(0)]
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

        [Category("Effects")]
        [Description("True to add the level of the character whose skill or spell this is.")]
        [DefaultValue(false)]
        public bool AddsLevel
        {
            get
            {
                return _AddsLevel;
            }

            set
            {
                _AddsLevel = value;
            }
        }

        #endregion
    }
}
