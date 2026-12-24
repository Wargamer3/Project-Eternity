using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can use an action as a reaction, when what triggers it happens. Added at the Refresh Passive Bonuses moment.
    public sealed class PassiveReactionActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Reaction Action";

        private string _SpellPath = "";
        private Spell LoadedAction;

        public PassiveReactionActionEffect()
            : base(Name, false)
        {
        }

        public PassiveReactionActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            LoadedAction = new Spell(_SpellPath);
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.GrantedReactions.Grant(LoadedAction);
            return "Reaction";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveReactionActionEffect NewEffect = new PassiveReactionActionEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect.LoadedAction = LoadedAction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveReactionActionEffect CopyEffect = (PassiveReactionActionEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            LoadedAction = CopyEffect.LoadedAction;
        }

        #region Properties

        [Category("Reaction")]
        [Description("Path of the action under Life Sim/Spells, without the extension. Its casting time is a reaction.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        #endregion
    }
}
