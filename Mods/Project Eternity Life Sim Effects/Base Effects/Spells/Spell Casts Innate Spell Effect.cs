using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user goes on by casting on itself a spell it knows from a pool of innate spells (Innate Spell Pool), at the rank of the pool, which spends a use of it.
    public sealed class SpellCastsInnateSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Casts Innate Spell";

        private string _PoolName = "";
        private string _SpellPath = "";

        public SpellCastsInnateSpellEffect()
            : base(Name, false)
        {
        }

        public SpellCastsInnateSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PoolName = BR.ReadString();
            _SpellPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_PoolName);
            BW.Write(_SpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellInnateCastFollowUp(_PoolName, _SpellPath));
            return "Goes on by casting a spell of " + _PoolName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCastsInnateSpellEffect NewEffect = new SpellCastsInnateSpellEffect(Params);
            NewEffect._PoolName = _PoolName;
            NewEffect._SpellPath = _SpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCastsInnateSpellEffect CopyEffect = (SpellCastsInnateSpellEffect)Copy;
            _PoolName = CopyEffect._PoolName;
            _SpellPath = CopyEffect._SpellPath;
        }

        #region Properties

        [Category("Innate Spell")]
        [Description("The name of the pool.")]
        [DefaultValue("")]
        public string PoolName
        {
            get
            {
                return _PoolName;
            }

            set
            {
                _PoolName = value;
            }
        }

        [Category("Innate Spell")]
        [Description("The spell it casts, under Life Sim/Spells.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }

            set
            {
                _SpellPath = value;
            }
        }

        #endregion
    }
}
