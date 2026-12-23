using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has one more reaction each round, only for the reaction named, back at the start of its turn. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveExtraReactionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Extra Reaction";

        private string _ReactionName = "Reactive Strike";

        public PassiveExtraReactionEffect()
            : base(Name, false)
        {
        }

        public PassiveExtraReactionEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.ExtraReactions.Grant(_ReactionName);
            return "Extra reaction";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveExtraReactionEffect NewEffect = new PassiveExtraReactionEffect(Params);
            NewEffect._ReactionName = _ReactionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveExtraReactionEffect CopyEffect = (PassiveExtraReactionEffect)Copy;
            _ReactionName = CopyEffect._ReactionName;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The name of the reaction it is for, as the fight offers it.")]
        [DefaultValue("Reactive Strike")]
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
