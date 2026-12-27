using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When a creature targets the character while dim light or darkness conceals or hides it, the character spends its reaction to make the flat check harder. Runs at the
    // Refresh Passive Bonuses moment.
    public sealed class PassiveDeepensShadowsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Deepens Shadows";

        private string _ReactionName = "Shadow Blending";
        private int _Amount = 2;

        public PassiveDeepensShadowsEffect()
            : base(Name, false)
        {
        }

        public PassiveDeepensShadowsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReactionName = BR.ReadString();
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ReactionName);
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.ShadowReactionName = _ReactionName;
            Combat.ShadowReactionAmount = _Amount;
            return "Deepens shadows";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveDeepensShadowsEffect NewEffect = new PassiveDeepensShadowsEffect(Params);
            NewEffect._ReactionName = _ReactionName;
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveDeepensShadowsEffect CopyEffect = (PassiveDeepensShadowsEffect)Copy;
            _ReactionName = CopyEffect._ReactionName;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Passive")]
        [Description("The name the reaction is spent and told under.")]
        [DefaultValue("Shadow Blending")]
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

        [Category("Passive")]
        [Description("How much harder the flat check is.")]
        [DefaultValue(2)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
