using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell goes on with an action on its target once it counteracted an effect on it, as the blast of the magic it broke. Nothing happens after a failure. Added at
    // the Spell Cast moment.
    public sealed class SpellActsAfterCounteractEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Acts After Counteract";

        private string _ActionPath = "";

        public SpellActsAfterCounteractEffect()
            : base(Name, false)
        {
        }

        public SpellActsAfterCounteractEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.ListFollowUp.Add(new SpellAfterCounteractFollowUp(_ActionPath));
            return "Acts after counteracting";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActsAfterCounteractEffect NewEffect = new SpellActsAfterCounteractEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActsAfterCounteractEffect CopyEffect = (SpellActsAfterCounteractEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Action")]
        [Description("Path under Content/Life Sim/Spells of the action.")]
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
