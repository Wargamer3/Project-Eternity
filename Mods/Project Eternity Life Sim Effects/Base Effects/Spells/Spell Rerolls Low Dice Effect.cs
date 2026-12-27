using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage dice the spell has so far that show a low number are rolled once more, and the new number counts. Put it after the damage. Runs at the Spell Cast moment
    // or at the Shapes Spell moment.
    public sealed class SpellRerollsLowDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Rerolls Low Dice";

        private int _HighestFace = 1;

        public SpellRerollsLowDiceEffect()
            : base(Name, false)
        {
        }

        public SpellRerollsLowDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HighestFace = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HighestFace);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (DamagePacket SpellDamage in Params.SpellCastContext.ListDamage)
            {
                SpellDamage.HighestRerolledFace = Math.Max(SpellDamage.HighestRerolledFace, _HighestFace);
            }

            return "Rolls again the dice that show " + _HighestFace + " or less";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRerollsLowDiceEffect NewEffect = new SpellRerollsLowDiceEffect(Params);
            NewEffect._HighestFace = _HighestFace;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRerollsLowDiceEffect CopyEffect = (SpellRerollsLowDiceEffect)Copy;
            _HighestFace = CopyEffect._HighestFace;
        }

        #region Properties

        [Category("Damage")]
        [Description("The highest number that is rolled again.")]
        [DefaultValue(1)]
        public int HighestFace
        {
            get
            {
                return _HighestFace;
            }

            set
            {
                _HighestFace = value;
            }
        }

        #endregion
    }
}
