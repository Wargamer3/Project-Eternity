using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user takes another action on the target right before the Strike that delivers the spell, as a Feint. Runs at the Shapes Spell moment.
    public sealed class SpellStrikeOpeningActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Opening Action";

        private string _ActionPath = "";

        public SpellStrikeOpeningActionEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeOpeningActionEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.StrikeDelivery.OpeningActionPath = _ActionPath;
            return "Opens with an action";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeOpeningActionEffect NewEffect = new SpellStrikeOpeningActionEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeOpeningActionEffect CopyEffect = (SpellStrikeOpeningActionEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Delivery")]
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
