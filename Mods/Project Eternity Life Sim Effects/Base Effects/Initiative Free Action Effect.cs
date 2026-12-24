using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can use the action for free as it rolls initiative, as a rage that comes at once. Runs at the Rolls Initiative moment.
    public sealed class InitiativeFreeActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Initiative Free Action";

        private string _ActionPath = "";
        private Spell LoadedAction;

        public InitiativeFreeActionEffect()
            : base(Name, false)
        {
        }

        public InitiativeFreeActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            LoadedAction = new Spell(_ActionPath);
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.InitiativeContext.ListFreeAction.Add(LoadedAction);
            return "Free action " + LoadedAction.Name;
        }

        protected override BaseEffect DoCopy()
        {
            InitiativeFreeActionEffect NewEffect = new InitiativeFreeActionEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect.LoadedAction = LoadedAction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            InitiativeFreeActionEffect CopyEffect = (InitiativeFreeActionEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            LoadedAction = CopyEffect.LoadedAction;
        }

        #region Properties

        [Category("Initiative")]
        [Description("Path of the action under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }
            set
            {
                _ActionPath = value;
            }
        }

        #endregion
    }
}
