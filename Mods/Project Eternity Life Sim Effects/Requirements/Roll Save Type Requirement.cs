using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the roll of the moment asks for the saving throw.
    public sealed class RollSaveTypeRequirement : LifeSimRequirement
    {
        private string _SaveName = "Reflex";

        public RollSaveTypeRequirement()
            : this(null)
        {
        }

        public RollSaveTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Roll Save Type", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SaveName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SaveName);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.Save == _SaveName;
        }

        public override BaseSkillRequirement Copy()
        {
            RollSaveTypeRequirement NewRequirement = new RollSaveTypeRequirement(Params);

            NewRequirement._SaveName = _SaveName;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            RollSaveTypeRequirement CopyRequirement = (RollSaveTypeRequirement)Copy;

            _SaveName = CopyRequirement._SaveName;
        }

        #region Properties

        [Category("Roll")]
        [Description("Name of the saving throw the roll must ask for.")]
        [DefaultValue("Reflex")]
        public string SaveName
        {
            get
            {
                return _SaveName;
            }
            set
            {
                _SaveName = value;
            }
        }

        #endregion
    }
}
