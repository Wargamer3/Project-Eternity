using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The water in the last zone of the spell, a line, flows along it. It is difficult terrain for those that swim against it.
    public sealed class SpellZoneCurrentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Current";

        private bool _FlowsTowardSpellUser = false;

        public SpellZoneCurrentEffect()
            : base(Name, false)
        {
        }

        public SpellZoneCurrentEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FlowsTowardSpellUser = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_FlowsTowardSpellUser);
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
                SpellZone LastZone = LastingSpell.ListZone[LastingSpell.ListZone.Count - 1];
                LastZone.Current = new SpellZoneCurrent(_FlowsTowardSpellUser);
            }

            return "Current";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneCurrentEffect NewEffect = new SpellZoneCurrentEffect(Params);
            NewEffect._FlowsTowardSpellUser = _FlowsTowardSpellUser;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneCurrentEffect CopyEffect = (SpellZoneCurrentEffect)Copy;
            _FlowsTowardSpellUser = CopyEffect._FlowsTowardSpellUser;
        }

        #region Properties

        [Category("Zone")]
        [Description("True for a current that comes to the user of the spell instead of going away from it.")]
        [DefaultValue(false)]
        public bool FlowsTowardSpellUser
        {
            get
            {
                return _FlowsTowardSpellUser;
            }

            set
            {
                _FlowsTowardSpellUser = value;
            }
        }

        #endregion
    }
}
