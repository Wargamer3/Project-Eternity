using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell has a trait instead of others while the spell lasts, as a hunter that hunts in another way than its own. Runs at the Spell Cast moment.
    public sealed class SpellTraitSwapEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Trait Swap";

        private string _GainedTraitPath = "";
        private string _ReplacedTraitPaths = "";
        // Loaded the first time the effect runs. Null until then.
        private Trait GainedTrait;

        public SpellTraitSwapEffect()
            : base(Name, false)
        {
        }

        public SpellTraitSwapEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GainedTraitPath = BR.ReadString();
            _ReplacedTraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GainedTraitPath);
            BW.Write(_ReplacedTraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (GainedTrait == null)
            {
                GainedTrait = new Trait(_GainedTraitPath);
            }

            List<string> ListReplacedTraitPath = new List<string>(_ReplacedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Params.SpellCastContext.LastingSpell.TraitSwap = new SpellTraitSwap(GainedTrait, ListReplacedTraitPath);
            Params.SpellCastContext.LastingSpell.ChangesUserPassiveBonuses = true;
            return "Has " + GainedTrait.Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellTraitSwapEffect NewEffect = new SpellTraitSwapEffect(Params);
            NewEffect._GainedTraitPath = _GainedTraitPath;
            NewEffect._ReplacedTraitPaths = _ReplacedTraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTraitSwapEffect CopyEffect = (SpellTraitSwapEffect)Copy;
            _GainedTraitPath = CopyEffect._GainedTraitPath;
            _ReplacedTraitPaths = CopyEffect._ReplacedTraitPaths;
        }

        #region Properties

        [Category("Trait")]
        [Description("Path of the trait under Life Sim/Traits the spell user has, without the extension.")]
        [DefaultValue("")]
        public string GainedTraitPath
        {
            get
            {
                return _GainedTraitPath;
            }
            set
            {
                _GainedTraitPath = value;
            }
        }

        [Category("Trait")]
        [Description("Paths of the traits that no longer act, separated by |.")]
        [DefaultValue("")]
        public string ReplacedTraitPaths
        {
            get
            {
                return _ReplacedTraitPaths;
            }
            set
            {
                _ReplacedTraitPaths = value;
            }
        }

        #endregion
    }
}
