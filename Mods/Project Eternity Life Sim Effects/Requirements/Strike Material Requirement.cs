using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike counts as one of the materials, from its weapon or projectile or from what is added to it, as a metal blade a field of magnetism repels.
    public sealed class StrikeMaterialRequirement : LifeSimRequirement
    {
        private string _Materials = "";

        public StrikeMaterialRequirement()
            : this(null)
        {
        }

        public StrikeMaterialRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Material", Params)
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
            foreach (string Material in _Materials.Split('|'))
            {
                if (Roll.HasStrikeMaterial(Material))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeMaterialRequirement NewRequirement = new StrikeMaterialRequirement(Params);

            NewRequirement._Materials = _Materials;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeMaterialRequirement CopyRequirement = (StrikeMaterialRequirement)Copy;

            _Materials = CopyRequirement._Materials;
        }

        #region Properties

        [Category("Strike")]
        [Description("The materials, separated by |, one of which the Strike must count as, such as Steel|Iron|Cold Iron|Silver for metal.")]
        [DefaultValue("")]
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
