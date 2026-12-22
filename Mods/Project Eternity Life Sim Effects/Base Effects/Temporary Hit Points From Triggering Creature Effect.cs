using System.IO;
using System;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell gives temporary Hit Points equal to the level of the creature that triggered it, plus the spell user's spellcasting modifier, multiplied for a creature
    // with one of the traits, as for an undead destroyed. They last as long as the spell. Added at the Spell Cast moment.
    public sealed class TemporaryHitPointsFromTriggeringCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Temporary Hit Points From Triggering Creature";

        private bool _AddsSpellcastingModifier = true;
        private string _MultipliedTraitPaths = "";
        private int _TraitMultiplier = 2;

        public TemporaryHitPointsFromTriggeringCreatureEffect()
            : base(Name, false)
        {
        }

        public TemporaryHitPointsFromTriggeringCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AddsSpellcastingModifier = BR.ReadBoolean();
            _MultipliedTraitPaths = BR.ReadString();
            _TraitMultiplier = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AddsSpellcastingModifier);
            BW.Write(_MultipliedTraitPaths);
            BW.Write(_TraitMultiplier);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.TriggeringCreature != null;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            // A cast prepared before its trigger is known, as for its choices, has no creature to count yet.
            if (SpellCastContext.Trigger == null)
            {
                return Name;
            }

            PlayerCharacter TriggeringCreature = SpellCastContext.Trigger.TriggeringCreature;
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            int Amount = TriggeringCreature.Level;
            if (_AddsSpellcastingModifier)
            {
                Amount += SpellUser.GetAttributeModifier(SpellUser.Combat.GetSpellcastingSource(SpellCastContext.SourceName).Attribute);
            }

            foreach (string TraitPath in _MultipliedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (TriggeringCreature.HasCreatureTrait(TraitPath))
                {
                    Amount *= _TraitMultiplier;
                    break;
                }
            }

            // Temporary Hit Points do not add up: a higher amount given by the same spell replaces a lower one.
            SpellCastContext.LastingSpell.TemporaryHitPoints = Math.Max(SpellCastContext.LastingSpell.TemporaryHitPoints, Amount);

            return "Temporary Hit Points from triggering creature";
        }

        protected override BaseEffect DoCopy()
        {
            TemporaryHitPointsFromTriggeringCreatureEffect NewEffect = new TemporaryHitPointsFromTriggeringCreatureEffect(Params);

            NewEffect._AddsSpellcastingModifier = _AddsSpellcastingModifier;
            NewEffect._MultipliedTraitPaths = _MultipliedTraitPaths;
            NewEffect._TraitMultiplier = _TraitMultiplier;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TemporaryHitPointsFromTriggeringCreatureEffect CopyEffect = (TemporaryHitPointsFromTriggeringCreatureEffect)Copy;

            _AddsSpellcastingModifier = CopyEffect._AddsSpellcastingModifier;
            _MultipliedTraitPaths = CopyEffect._MultipliedTraitPaths;
            _TraitMultiplier = CopyEffect._TraitMultiplier;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("True when the spell user's spellcasting attribute modifier is added to the level.")]
        [DefaultValue(true)]
        public bool AddsSpellcastingModifier
        {
            get
            {
                return _AddsSpellcastingModifier;
            }
            set
            {
                _AddsSpellcastingModifier = value;
            }
        }

        [Category("Hit Points")]
        [Description("Creature traits, separated by |, for which the amount is multiplied, as Pathfinder 2e/Traits/Undead [857d82cc5c].")]
        [DefaultValue("")]
        public string MultipliedTraitPaths
        {
            get
            {
                return _MultipliedTraitPaths;
            }
            set
            {
                _MultipliedTraitPaths = value;
            }
        }

        [Category("Hit Points")]
        [Description("The multiplier for a creature with one of the traits.")]
        [DefaultValue(2)]
        public int TraitMultiplier
        {
            get
            {
                return _TraitMultiplier;
            }
            set
            {
                _TraitMultiplier = value;
            }
        }

        #endregion
    }
}
