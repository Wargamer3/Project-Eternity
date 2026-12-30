using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character is in water deep enough to swim, as for a breath of fire that boils the water around it.
    public sealed class CharacterSwimmingRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public CharacterSwimmingRequirement()
            : this(null)
        {
        }

        public CharacterSwimmingRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Swimming", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return EncounterWater.IsInWater(Params.BattleContext.Self) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterSwimmingRequirement NewRequirement = new CharacterSwimmingRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterSwimmingRequirement CopyRequirement = (CharacterSwimmingRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Character")]
        [Description("True for a character out of the water instead.")]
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
