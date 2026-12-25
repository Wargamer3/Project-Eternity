using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell doesn't take effect as it is cast: an action keeps its place, as a seed in the ground, until the action lets it go on a creature that comes near (Life Sim
    // Spell Releases Waiting Cast). Added at the Shapes Spell moment.
    public sealed class SpellWaitsForCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Waits For Creature";

        private string _ActionPath = "";

        public SpellWaitsForCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellWaitsForCreatureEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.WaitingActionPath = _ActionPath;
            return "Waits for a creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWaitsForCreatureEffect NewEffect = new SpellWaitsForCreatureEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWaitsForCreatureEffect CopyEffect = (SpellWaitsForCreatureEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Action")]
        [Description("The path under Life Sim/Spells of the action that keeps the place of the spell, with a zone.")]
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
