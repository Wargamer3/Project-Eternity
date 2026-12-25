using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user goes on with another action on itself once the spell took effect, without spending anything, as a barrier made of the energy of the spell. The action has the
    // rank of the spell. Added at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellActionOnUserEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action On User";

        private string _ActionPath = "";

        public SpellActionOnUserEffect()
            : base(Name, false)
        {
        }

        public SpellActionOnUserEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellUserActionFollowUp(_ActionPath));
            return "Goes on with an action on its user";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionOnUserEffect NewEffect = new SpellActionOnUserEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionOnUserEffect CopyEffect = (SpellActionOnUserEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Action")]
        [Description("The path of the action under Life Sim/Spells.")]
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
