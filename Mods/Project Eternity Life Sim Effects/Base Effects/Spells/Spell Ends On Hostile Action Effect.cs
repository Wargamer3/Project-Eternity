using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends once a creature it affects completes a hostile action, as invisibility. A later activation can set it back, as a heightened version that doesn't end.
    // Added at the Spell Cast moment.
    public sealed class SpellEndsOnHostileActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends On Hostile Action";

        private bool _Ends = true;

        public SpellEndsOnHostileActionEffect()
            : base(Name, false)
        {
        }

        public SpellEndsOnHostileActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Ends = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Ends);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.EndsOnHostileAction = _Ends;
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsOnHostileActionEffect NewEffect = new SpellEndsOnHostileActionEffect(Params);
            NewEffect._Ends = _Ends;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEndsOnHostileActionEffect CopyEffect = (SpellEndsOnHostileActionEffect)Copy;
            _Ends = CopyEffect._Ends;
        }

        #region Properties

        [Category("Duration")]
        [Description("True: the spell ends after a creature it affects completes a hostile action. False: it doesn't, as the heightened version of a spell that otherwise would.")]
        [DefaultValue(true)]
        public bool Ends
        {
            get
            {
                return _Ends;
            }
            set
            {
                _Ends = value;
            }
        }

        #endregion
    }
}
