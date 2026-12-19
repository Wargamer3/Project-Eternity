using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the character a vision while its passive bonuses last, such as the darkvision of a sense trait. The best vision it gets is kept.
    public sealed class PassiveVisionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Vision";

        private CreatureVision.Visions _Vision = CreatureVision.Visions.Darkvision;

        public PassiveVisionEffect()
            : base(Name, false)
        {
        }

        public PassiveVisionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Vision = (CreatureVision.Visions)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Vision);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            if (_Vision > TraitOwner.Combat.Vision)
            {
                TraitOwner.Combat.Vision = _Vision;
            }

            return "Vision " + _Vision;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveVisionEffect NewEffect = new PassiveVisionEffect(Params);
            NewEffect._Vision = _Vision;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveVisionEffect CopyEffect = (PassiveVisionEffect)Copy;
            _Vision = CopyEffect._Vision;
        }

        #region Properties

        [Category("Vision")]
        [Description("The vision the character gets: low-light vision sees in dim light as in bright light, darkvision in darkness too, greater darkvision through the magical darkness that conceals from darkvision.")]
        [DefaultValue(CreatureVision.Visions.Darkvision)]
        public CreatureVision.Visions Vision
        {
            get
            {
                return _Vision;
            }
            set
            {
                _Vision = value;
            }
        }

        #endregion
    }
}
