using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for damage that no Strike with a weapon of some materials deals, as what a resistance does not protect from.
    public sealed class DamageNotFromMaterialRequirement : LifeSimRequirement
    {
        private string _Materials = "Adamantine";

        public DamageNotFromMaterialRequirement()
            : this(null)
        {
        }

        public DamageNotFromMaterialRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Damage Not From Material", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Materials = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Materials);
        }

        public override bool CanActivatePassive()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (Roll == null)
            {
                return true;
            }

            foreach (string Material in _Materials.Split('|'))
            {
                if (Roll.HasStrikeMaterial(Material))
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            DamageNotFromMaterialRequirement NewRequirement = new DamageNotFromMaterialRequirement(Params);
            NewRequirement._Materials = _Materials;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            DamageNotFromMaterialRequirement CopyRequirement = (DamageNotFromMaterialRequirement)Copy;
            _Materials = CopyRequirement._Materials;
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

        #endregion
    }
}
