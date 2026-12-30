using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell talks with each creature it reaches: they are less lonely for it, and they get closer.
    public sealed class SpellCarriesWordsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Carries Words";

        private int _SocialRelief = 25;
        private int _LeastLeft = 0;
        private int _Closeness = 8;

        public SpellCarriesWordsEffect()
            : base(Name, false)
        {
        }

        public SpellCarriesWordsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SocialRelief = BR.ReadInt32();
            _LeastLeft = BR.ReadInt32();
            _Closeness = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SocialRelief);
            BW.Write(_LeastLeft);
            BW.Write(_Closeness);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Words = new SpellWords(_SocialRelief, _LeastLeft, _Closeness);
            return "Carries words";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCarriesWordsEffect NewEffect = new SpellCarriesWordsEffect(Params);
            NewEffect._SocialRelief = _SocialRelief;
            NewEffect._LeastLeft = _LeastLeft;
            NewEffect._Closeness = _Closeness;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCarriesWordsEffect CopyEffect = (SpellCarriesWordsEffect)Copy;
            _SocialRelief = CopyEffect._SocialRelief;
            _LeastLeft = CopyEffect._LeastLeft;
            _Closeness = CopyEffect._Closeness;
        }

        #region Properties

        [Category("Words")]
        [Description("How much the need for company of both goes down. A talk face to face gives 25.")]
        [DefaultValue(25)]
        public int SocialRelief
        {
            get
            {
                return _SocialRelief;
            }

            set
            {
                _SocialRelief = value;
            }
        }

        [Category("Words")]
        [Description("What is left of it at best, for a few words. 0 to satisfy it.")]
        [DefaultValue(0)]
        public int LeastLeft
        {
            get
            {
                return _LeastLeft;
            }

            set
            {
                _LeastLeft = value;
            }
        }

        [Category("Words")]
        [Description("How much closer they get, out of 100. A talk face to face gives 8.")]
        [DefaultValue(8)]
        public int Closeness
        {
            get
            {
                return _Closeness;
            }

            set
            {
                _Closeness = value;
            }
        }

        #endregion
    }
}
