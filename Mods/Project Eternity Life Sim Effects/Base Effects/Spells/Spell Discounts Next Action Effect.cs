using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the spell is cast, the next capability of its user that has all the traits costs fewer actions, as a blessing that quickens the next spell. Runs at the Spell Cast
    // moment.
    public sealed class SpellDiscountsNextActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Discounts Next Action";

        private string _TraitPaths = "";
        private int _Actions = 1;

        public SpellDiscountsNextActionEffect()
            : base(Name, false)
        {
        }

        public SpellDiscountsNextActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _Actions = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_Actions);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellUserAftermath Aftermath = Params.SpellCastContext.Aftermath;
            Aftermath.ListDiscountedTraitPath.AddRange(GetTraitPaths());
            Aftermath.DiscountedActions = _Actions;
            return "The next action costs less";
        }

        private string[] GetTraitPaths()
        {
            return _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        }

        // Worth it for the AI when it has such a capability that costs at least two actions.
        public override bool PreviewForAI()
        {
            foreach (CharacterCapability KnownCapability in Params.BattleContext.Self.GetEncounterCapabilities())
            {
                if (KnownCapability.ActionCost >= 2 && HasEveryTrait(KnownCapability))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasEveryTrait(CharacterCapability KnownCapability)
        {
            foreach (string TraitPath in GetTraitPaths())
            {
                if (!KnownCapability.HasTraitAsset(TraitPath))
                {
                    return false;
                }
            }

            return true;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDiscountsNextActionEffect NewEffect = new SpellDiscountsNextActionEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._Actions = _Actions;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDiscountsNextActionEffect CopyEffect = (SpellDiscountsNextActionEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _Actions = CopyEffect._Actions;
        }

        #region Properties

        [Category("Action")]
        [Description("Paths of the traits under Life Sim/Traits, separated by |, that the capability must all have.")]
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

        [Category("Action")]
        [Description("How many fewer actions it costs.")]
        [DefaultValue(1)]
        public int Actions
        {
            get
            {
                return _Actions;
            }
            set
            {
                _Actions = value;
            }
        }

        #endregion
    }
}
