using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the effect saved against damages an area, as a fireball, or doesn't when DamagesArea is false.
    public sealed class SaveEffectDamagesAreaRequirement : LifeSimRequirement
    {
        private bool _DamagesArea = true;

        public SaveEffectDamagesAreaRequirement()
            : this(null)
        {
        }

        public SaveEffectDamagesAreaRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Effect Damages Area", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamagesArea = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DamagesArea);
        }

        public override bool CanActivatePassive()
        {
            return Params.SaveContext.Save.Effect.DamagesArea == _DamagesArea;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveEffectDamagesAreaRequirement NewRequirement = new SaveEffectDamagesAreaRequirement(Params);

            NewRequirement._DamagesArea = _DamagesArea;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveEffectDamagesAreaRequirement CopyRequirement = (SaveEffectDamagesAreaRequirement)Copy;

            _DamagesArea = CopyRequirement._DamagesArea;
        }

        #region Properties

        [Category("Save")]
        [Description("True when the effect must damage an area, false when it must not.")]
        [DefaultValue(true)]
        public bool DamagesArea
        {
            get
            {
                return _DamagesArea;
            }
            set
            {
                _DamagesArea = value;
            }
        }

        #endregion
    }
}
