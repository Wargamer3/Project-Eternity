using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character spends its reaction, for what happens at a moment that asks nothing. Goes with the Character Has Reaction requirement.
    public sealed class SpendsReactionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spends Reaction";

        private string _ReactionName = "";

        public SpendsReactionEffect()
            : base(Name, false)
        {
        }

        public SpendsReactionEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Fight.SpendReaction(Params.BattleContext.Self, _ReactionName);
            return "Spends its reaction";
        }

        protected override BaseEffect DoCopy()
        {
            SpendsReactionEffect NewEffect = new SpendsReactionEffect(Params);
            NewEffect._ReactionName = _ReactionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpendsReactionEffect CopyEffect = (SpendsReactionEffect)Copy;
            _ReactionName = CopyEffect._ReactionName;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The name the reaction is spent under.")]
        [DefaultValue("")]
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
