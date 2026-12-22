using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the effect saved against has both a critical success and a critical failure outcome, as a basic
    // save, or lacks one of them when HasAllDegrees is false.
    public sealed class SaveEffectHasAllDegreesRequirement : LifeSimRequirement
    {
        private bool _HasAllDegrees = true;

        public SaveEffectHasAllDegreesRequirement()
            : this(null)
        {
        }

        public SaveEffectHasAllDegreesRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Effect Has All Degrees", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HasAllDegrees = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_HasAllDegrees);
        }

        public override bool CanActivatePassive()
        {
            return Params.SaveContext.Save.Effect.HasAllDegrees == _HasAllDegrees;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveEffectHasAllDegreesRequirement NewRequirement = new SaveEffectHasAllDegreesRequirement(Params);

            NewRequirement._HasAllDegrees = _HasAllDegrees;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveEffectHasAllDegreesRequirement CopyRequirement = (SaveEffectHasAllDegreesRequirement)Copy;

            _HasAllDegrees = CopyRequirement._HasAllDegrees;
        }

        #region Properties

        [Category("Save")]
        [Description("True when the effect must have both a critical success and a critical failure outcome.")]
        [DefaultValue(true)]
        public bool HasAllDegrees
        {
            get
            {
                return _HasAllDegrees;
            }
            set
            {
                _HasAllDegrees = value;
            }
        }

        #endregion
    }
}
