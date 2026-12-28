using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the spell brings nobody to 0 Hit Points, its user uses an action on itself and on every creature of the area the action can target, as death that turns back
    // hungry.
    // Added at the Spell Cast moment.
    public sealed class SpellBacklashWithoutKillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Backlash Without Kill";

        private string _ActionPath = "";

        public SpellBacklashWithoutKillEffect()
            : base(Name, false)
        {
        }

        public SpellBacklashWithoutKillEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellBacklashFollowUp(_ActionPath));
            return "Turns back with " + _ActionPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellBacklashWithoutKillEffect NewEffect = new SpellBacklashWithoutKillEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBacklashWithoutKillEffect CopyEffect = (SpellBacklashWithoutKillEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Action")]
        [Description("The path of the action.")]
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
