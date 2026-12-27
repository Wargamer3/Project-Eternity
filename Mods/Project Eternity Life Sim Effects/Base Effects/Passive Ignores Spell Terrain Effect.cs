using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The difficult terrain some spells make doesn't slow the character, as thorns before a dryad. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveIgnoresSpellTerrainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Ignores Spell Terrain";

        private string _TraitPaths = "";

        public PassiveIgnoresSpellTerrainEffect()
            : base(Name, false)
        {
        }

        public PassiveIgnoresSpellTerrainEffect(LifeSimCharacterParams Params)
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
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.ListIgnoredTerrainTraitPath.AddRange(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Ignores the terrain of some spells";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveIgnoresSpellTerrainEffect NewEffect = new PassiveIgnoresSpellTerrainEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveIgnoresSpellTerrainEffect CopyEffect = (PassiveIgnoresSpellTerrainEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Terrain")]
        [Description("The traits of those spells, separated by |, under Life Sim/Traits.")]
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
