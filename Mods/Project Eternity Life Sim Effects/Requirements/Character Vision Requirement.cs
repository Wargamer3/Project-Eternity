using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the vision of the character, without its spells, is at least this good, as low-light vision.
    public sealed class CharacterVisionRequirement : LifeSimRequirement
    {
        private CreatureVision.Visions _MinimumVision = CreatureVision.Visions.LowLightVision;

        public CharacterVisionRequirement()
            : this(null)
        {
        }

        public CharacterVisionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Vision", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumVision = (CreatureVision.Visions)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_MinimumVision);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.Vision >= _MinimumVision;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterVisionRequirement NewRequirement = new CharacterVisionRequirement(Params);
            NewRequirement._MinimumVision = _MinimumVision;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterVisionRequirement CopyRequirement = (CharacterVisionRequirement)Copy;
            _MinimumVision = CopyRequirement._MinimumVision;
        }

        #region Properties

        [Category("Vision")]
        [Description("The least good vision that is enough.")]
        [DefaultValue(CreatureVision.Visions.LowLightVision)]
        public CreatureVision.Visions MinimumVision
        {
            get
            {
                return _MinimumVision;
            }
            set
            {
                _MinimumVision = value;
            }
        }

        #endregion
    }
}
