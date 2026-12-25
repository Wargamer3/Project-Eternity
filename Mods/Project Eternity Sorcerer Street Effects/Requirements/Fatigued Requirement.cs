using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature is fatigued, or is not.
    /// </summary>
    public sealed class FatiguedRequirement : SorcererStreetRequirement
    {
        private bool _IsFatigued = true;

        public FatiguedRequirement()
            : this(null)
        {
        }

        public FatiguedRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Fatigued", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IsFatigued = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_IsFatigued);
        }

        public override bool CanActivatePassive()
        {
            return Params.GlobalContext.SelfCreature.Creature.IsFatigued == _IsFatigued;
        }

        public override BaseSkillRequirement Copy()
        {
            FatiguedRequirement NewRequirement = new FatiguedRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            FatiguedRequirement Source = (FatiguedRequirement)Copy;
            _IsFatigued = Source._IsFatigued;
        }

        #region Properties

        [Category("Requirement")]
        [Description("True for a fatigued creature, false for a creature that is not.")]
        [DefaultValue(true)]
        public bool IsFatigued
        {
            get
            {
                return _IsFatigued;
            }
            set
            {
                _IsFatigued = value;
            }
        }

        #endregion
    }
}
