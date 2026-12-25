using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character Dismisses at once, for free, a spell it cast on itself, as a battle form it sheds.
    public sealed class DismissesOwnSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Dismisses Own Spell";

        private string _TraitPaths = "";

        public DismissesOwnSpellEffect()
            : base(Name, false)
        {
        }

        public DismissesOwnSpellEffect(LifeSimCharacterParams Params)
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
            return GetDismissedSpell() != null;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            ActiveSpell EndedSpell = GetDismissedSpell();
            SpellUser.ActiveSpells.EndSpell(EndedSpell);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" Dismisses ").AddAction(EndedSpell.CastSpell.Name).AddText("."));
            return "Dismisses a spell";
        }

        // The AI uses a reaction that gives this whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        // The first of its spells it can Dismiss. Null when it has none.
        private ActiveSpell GetDismissedSpell()
        {
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            foreach (ActiveSpell DismissibleSpell in SpellUser.ActiveSpells.GetDismissibleSpells())
            {
                if (DismissibleSpell.ListAffected.Contains(SpellUser) && HasTrait(DismissibleSpell.CastSpell))
                {
                    return DismissibleSpell;
                }
            }

            return null;
        }

        private bool HasTrait(Spell DismissibleSpell)
        {
            string[] ArrayTraitPath = _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            foreach (string TraitPath in ArrayTraitPath)
            {
                if (DismissibleSpell.HasTrait(TraitPath))
                {
                    return true;
                }
            }

            return ArrayTraitPath.Length == 0;
        }

        protected override BaseEffect DoCopy()
        {
            DismissesOwnSpellEffect NewEffect = new DismissesOwnSpellEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DismissesOwnSpellEffect CopyEffect = (DismissesOwnSpellEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Spell")]
        [Description("Paths of the traits of the spell under Life Sim/Traits, separated by |. It has one of them. Empty for any spell.")]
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
