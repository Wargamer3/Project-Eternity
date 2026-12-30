using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone added to the spell evens out its ground: the difficult terrain of the place is normal ground in it, and so is that of the spells it counteracts there.
    // Added after the Spell Zone effect.
    public sealed class SpellZoneLevelingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Leveling";

        private string _CounteractedTrait = "";

        public SpellZoneLevelingEffect()
            : base(Name, false)
        {
        }

        public SpellZoneLevelingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CounteractedTrait = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CounteractedTrait);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count > 0)
            {
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].Leveling = new SpellZoneLeveling(_CounteractedTrait);
            }

            return "Zone leveling";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneLevelingEffect NewEffect = new SpellZoneLevelingEffect(Params);

            NewEffect._CounteractedTrait = _CounteractedTrait;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneLevelingEffect CopyEffect = (SpellZoneLevelingEffect)Copy;

            _CounteractedTrait = CopyEffect._CounteractedTrait;
        }

        #region Properties

        [Category("Zone")]
        [Description("Path of the trait of the spells whose difficult terrain the cast attempts to counteract, as Earth. Any for those of any spell. Empty for none.")]
        [DefaultValue("")]
        public string CounteractedTrait
        {
            get
            {
                return _CounteractedTrait;
            }
            set
            {
                _CounteractedTrait = value;
            }
        }

        #endregion
    }
}
