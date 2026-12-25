using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action, at the rank of the spell, on one creature in its area that a spell of the other side affects: an ally under a spell of
    // a foe, or a foe under a spell of its own side.
    public sealed class SpellActionOnBespelledCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action On Bespelled Creature";

        private string _TraitPaths = "";
        private string _ActionPath = "";

        public SpellActionOnBespelledCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellActionOnBespelledCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _ActionPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_ActionPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellBespelledActionFollowUp(_TraitPaths, _ActionPath));
            return "Goes on with an action on a bespelled creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionOnBespelledCreatureEffect NewEffect = new SpellActionOnBespelledCreatureEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionOnBespelledCreatureEffect CopyEffect = (SpellActionOnBespelledCreatureEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Follow Up")]
        [Description("Paths of the traits the affecting spell needs one of, its tradition included, relative to Life Sim/Traits, separated by |. Empty for any spell.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Follow Up")]
        [Description("The action used, a spell of type Action, relative to Life Sim/Spells, without the file extension.")]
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
