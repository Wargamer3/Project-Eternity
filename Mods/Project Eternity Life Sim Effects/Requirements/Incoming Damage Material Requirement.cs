using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the Strike that deals the damage is made with one of the materials, as adamantine.
    public sealed class IncomingDamageMaterialRequirement : LifeSimRequirement
    {
        private string _Materials = "Adamantine";
        private bool _Excluded = false;

        public IncomingDamageMaterialRequirement()
            : this(null)
        {
        }

        public IncomingDamageMaterialRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Incoming Damage Material", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Materials = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Materials);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            bool HasMaterial = false;
            foreach (string Material in _Materials.Split('|'))
            {
                HasMaterial = HasMaterial || (Roll != null && Roll.HasStrikeMaterial(Material.Trim()));
            }

            return HasMaterial != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            IncomingDamageMaterialRequirement NewRequirement = new IncomingDamageMaterialRequirement(Params);
            NewRequirement._Materials = _Materials;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            IncomingDamageMaterialRequirement CopyRequirement = (IncomingDamageMaterialRequirement)Copy;
            _Materials = CopyRequirement._Materials;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Damage")]
        [Description("The materials, separated by |.")]
        [DefaultValue("Adamantine")]
        public string Materials
        {
            get
            {
                return _Materials;
            }

            set
            {
                _Materials = value;
            }
        }

        [Category("Damage")]
        [Description("True for damage without any of them.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
