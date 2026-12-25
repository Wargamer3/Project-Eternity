using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Sustain one of its spells without spending an action this turn. Runs at the Starts Turn moment.
    public sealed class FreeSustainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Free Sustain";

        private int _Count = 1;

        public FreeSustainEffect()
            : base(Name, false)
        {
        }

        public FreeSustainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Count = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Count);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.FreeSustainsLeft += _Count;
            return "Free Sustain";
        }

        protected override BaseEffect DoCopy()
        {
            FreeSustainEffect NewEffect = new FreeSustainEffect(Params);
            NewEffect._Count = _Count;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            FreeSustainEffect CopyEffect = (FreeSustainEffect)Copy;
            _Count = CopyEffect._Count;
        }

        #region Properties

        [Category("Sustain")]
        [Description("How many times it can.")]
        [DefaultValue(1)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        #endregion
    }
}
