using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The traits a version of the spell adds to the spell's own, in the activation of its number of actions, such as concentrate for the two-action Heal.
    // They ask their flat checks when the spell is cast, and a version whose traits a condition forbids can't be cast.
    public sealed class SpellActionTraitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action Traits";

        private string _TraitPaths = "";

        public SpellActionTraitsEffect()
            : base(Name, false)
        {
        }

        public SpellActionTraitsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.SpellCastContext.ListActionTraitPath.Add(TraitPath);
            }

            return "Traits " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionTraitsEffect NewEffect = new SpellActionTraitsEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionTraitsEffect CopyEffect = (SpellActionTraitsEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Traits")]
        [Description("The paths of the traits this version adds, separated by |, such as Pathfinder 2e/Traits/Concentrate [0973d23c4b].")]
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

        #endregion
    }
}
