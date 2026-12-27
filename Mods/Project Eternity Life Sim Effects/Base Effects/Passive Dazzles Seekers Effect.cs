using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When an enemy rolls a flat check to target the character because it is concealed, the character uses its reaction: the enemy rolls twice and keeps the worse result.
    public sealed class PassiveDazzlesSeekersEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Dazzles Seekers";

        private string _ReactionName = "Dazzle Seeker";

        public PassiveDazzlesSeekersEffect()
            : base(Name, false)
        {
        }

        public PassiveDazzlesSeekersEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReactionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ReactionName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.SeekerDazzleName = _ReactionName;
            return "Dazzles its seekers";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveDazzlesSeekersEffect NewEffect = new PassiveDazzlesSeekersEffect(Params);
            NewEffect._ReactionName = _ReactionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveDazzlesSeekersEffect CopyEffect = (PassiveDazzlesSeekersEffect)Copy;
            _ReactionName = CopyEffect._ReactionName;
        }

        #region Properties

        [Category("Senses")]
        [Description("The name of the reaction.")]
        [DefaultValue("Dazzle Seeker")]
        public string ReactionName
        {
            get
            {
                return _ReactionName;
            }

            set
            {
                _ReactionName = value;
            }
        }

        #endregion
    }
}
