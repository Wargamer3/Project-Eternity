using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The unarmed attacks the spell gives have the runes of a weapon its user carries: the one it holds with the most of them, or one it put away when what it holds has none.
    // Runs at the Spell Cast moment, after the attacks are given.
    public sealed class SpellAttackWeaponRunesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Weapon Runes";

        private string _RuneTraitFolder = "Pathfinder 2e/Runes/";

        public SpellAttackWeaponRunesEffect()
            : base(Name, false)
        {
        }

        public SpellAttackWeaponRunesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RuneTraitFolder = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RuneTraitFolder);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            List<string> ListRunePath = GetMostRunes(SpellUser.Combat.GetHeldWeapons());
            if (ListRunePath.Count == 0)
            {
                ListRunePath = GetMostRunes(CarriedWeapons.GetPutAwayWeapons(SpellUser));
            }

            foreach (GivenUnarmedAttack GivenAttack in Params.SpellCastContext.LastingSpell.ListUnarmedAttack)
            {
                foreach (string RunePath in ListRunePath)
                {
                    GivenAttack.AttackWeapon.AddTrait(RunePath);
                }
            }

            return "Runes";
        }

        private List<string> GetMostRunes(List<Weapon> ListWeapon)
        {
            List<string> ListMostRunePath = new List<string>();
            foreach (Weapon CarriedWeapon in ListWeapon)
            {
                List<string> ListRunePath = new List<string>();
                foreach (string TraitPath in CarriedWeapon.ListTraitsRelativePath)
                {
                    if (TraitPath.StartsWith(_RuneTraitFolder, StringComparison.OrdinalIgnoreCase))
                    {
                        ListRunePath.Add(TraitPath);
                    }
                }

                if (ListRunePath.Count > ListMostRunePath.Count)
                {
                    ListMostRunePath = ListRunePath;
                }
            }

            return ListMostRunePath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackWeaponRunesEffect NewEffect = new SpellAttackWeaponRunesEffect(Params);
            NewEffect._RuneTraitFolder = _RuneTraitFolder;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackWeaponRunesEffect CopyEffect = (SpellAttackWeaponRunesEffect)Copy;
            _RuneTraitFolder = CopyEffect._RuneTraitFolder;
        }

        #region Properties

        [Category("Runes")]
        [Description("The folder of the traits that are runes, under Life Sim/Traits.")]
        [DefaultValue("Pathfinder 2e/Runes/")]
        public string RuneTraitFolder
        {
            get
            {
                return _RuneTraitFolder;
            }
            set
            {
                _RuneTraitFolder = value;
            }
        }

        #endregion
    }
}
