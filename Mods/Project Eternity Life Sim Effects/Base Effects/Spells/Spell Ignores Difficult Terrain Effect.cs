using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects ignore difficult terrain while it lasts.
    public sealed class SpellIgnoresDifficultTerrainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ignores Difficult Terrain";

        private int _IgnoredMoveCost = 1;

        public SpellIgnoresDifficultTerrainEffect()
            : base(Name, false)
        {
        }

        public SpellIgnoresDifficultTerrainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IgnoredMoveCost = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IgnoredMoveCost);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.IgnoredMoveCost = _IgnoredMoveCost;

            return "Ignores difficult terrain";
        }

        protected override BaseEffect DoCopy()
        {
            SpellIgnoresDifficultTerrainEffect NewEffect = new SpellIgnoresDifficultTerrainEffect(Params);
            NewEffect._IgnoredMoveCost = _IgnoredMoveCost;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellIgnoresDifficultTerrainEffect CopyEffect = (SpellIgnoresDifficultTerrainEffect)Copy;
            _IgnoredMoveCost = CopyEffect._IgnoredMoveCost;
        }

        #region Properties

        [Category("Ground")]
        [Description("The extra feet per foot that difficult terrain does not cost: 1 for difficult terrain, 2 for greater difficult terrain too.")]
        [DefaultValue(1)]
        public int IgnoredMoveCost
        {
            get
            {
                return _IgnoredMoveCost;
            }
            set
            {
                _IgnoredMoveCost = value;
            }
        }

        #endregion
    }
}
