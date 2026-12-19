using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the target of the Strike has the creature trait.
    public sealed class StrikeTargetTraitRequirement : LifeSimRequirement
    {
        private string _CreatureTrait = "";

        public StrikeTargetTraitRequirement()
            : this(null)
        {
        }

        public StrikeTargetTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Target Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CreatureTrait = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_CreatureTrait);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.TargetTrait == _CreatureTrait;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeTargetTraitRequirement NewRequirement = new StrikeTargetTraitRequirement(Params);

            NewRequirement._CreatureTrait = _CreatureTrait;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeTargetTraitRequirement CopyRequirement = (StrikeTargetTraitRequirement)Copy;

            _CreatureTrait = CopyRequirement._CreatureTrait;
        }

        #region Properties

        [Category("Strike")]
        [Description("Creature trait the target of the Strike must have.")]
        [DefaultValue("")]
        public string CreatureTrait
        {
            get
            {
                return _CreatureTrait;
            }
            set
            {
                _CreatureTrait = value;
            }
        }

        #endregion
    }
}
