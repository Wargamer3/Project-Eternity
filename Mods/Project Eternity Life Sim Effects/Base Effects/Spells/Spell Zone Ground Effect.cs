using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone added to the spell only covers some kinds of ground, as water that makes stone slippery. Added after the Spell Zone effect.
    public sealed class SpellZoneGroundEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Ground";

        private string _Ground = "Grass|Dirt";

        public SpellZoneGroundEffect()
            : base(Name, false)
        {
        }

        public SpellZoneGroundEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Ground = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Ground);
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
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].Ground = new SpellZoneGround(_Ground);
            }

            return "Zone ground";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneGroundEffect NewEffect = new SpellZoneGroundEffect(Params);

            NewEffect._Ground = _Ground;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneGroundEffect CopyEffect = (SpellZoneGroundEffect)Copy;

            _Ground = CopyEffect._Ground;
        }

        #region Properties

        [Category("Zone")]
        [Description("The kinds of ground the zone covers, separated by |: Grass, Dirt, Rock, Snow or Water. The floor of a built place is Rock.")]
        [DefaultValue("Grass|Dirt")]
        public string Ground
        {
            get
            {
                return _Ground;
            }
            set
            {
                _Ground = value;
            }
        }

        #endregion
    }
}
