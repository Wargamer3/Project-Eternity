using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell talks with those it knows, wherever they are in the world. Without a number, it chooses one of them by its name.
    public sealed class SpellReachesAcquaintancesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Reaches Acquaintances";

        private int _SocialRelief = 25;
        private int _LeastLeft = 0;
        private int _Closeness = 8;
        private int _ListenerCount = 0;

        public SpellReachesAcquaintancesEffect()
            : base(Name, false)
        {
        }

        public SpellReachesAcquaintancesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SocialRelief = BR.ReadInt32();
            _LeastLeft = BR.ReadInt32();
            _Closeness = BR.ReadInt32();
            _ListenerCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SocialRelief);
            BW.Write(_LeastLeft);
            BW.Write(_Closeness);
            BW.Write(_ListenerCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (_ListenerCount == 0)
            {
                Params.SpellCastContext.NeedsCastChoice = true;
                Params.SpellCastContext.ListCastChoice.AddRange(SpellAcquaintances.GetNames(LastingSpell.SpellUser));
            }

            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellFarWords(new SpellWords(_SocialRelief, _LeastLeft, _Closeness), _ListenerCount));
            return "Reaches acquaintances";
        }

        protected override BaseEffect DoCopy()
        {
            SpellReachesAcquaintancesEffect NewEffect = new SpellReachesAcquaintancesEffect(Params);
            NewEffect._SocialRelief = _SocialRelief;
            NewEffect._LeastLeft = _LeastLeft;
            NewEffect._Closeness = _Closeness;
            NewEffect._ListenerCount = _ListenerCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellReachesAcquaintancesEffect CopyEffect = (SpellReachesAcquaintancesEffect)Copy;
            _SocialRelief = CopyEffect._SocialRelief;
            _LeastLeft = CopyEffect._LeastLeft;
            _Closeness = CopyEffect._Closeness;
            _ListenerCount = CopyEffect._ListenerCount;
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

        [Category("Words")]
        [Description("How many it reaches, the closest to its heart first. 0 for one it chooses as it casts the spell.")]
        [DefaultValue(0)]
        public int ListenerCount
        {
            get
            {
                return _ListenerCount;
            }

            set
            {
                _ListenerCount = value;
            }
        }

        #endregion
    }
}
