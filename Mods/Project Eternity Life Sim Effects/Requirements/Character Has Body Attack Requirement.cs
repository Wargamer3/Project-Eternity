using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character has an attack of its body with one of these names, as horns to charge with.
    public sealed class CharacterHasBodyAttackRequirement : LifeSimRequirement
    {
        private string _AttackNames = "Jaws";

        public CharacterHasBodyAttackRequirement()
            : this(null)
        {
        }

        public CharacterHasBodyAttackRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Body Attack", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_AttackNames);
        }

        public override bool CanActivatePassive()
        {
            foreach (Weapon BodyAttack in Params.BattleContext.Self.UnarmedAttacks.GetWeapons())
            {
                foreach (string AttackName in _AttackNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    if (string.Equals(BodyAttack.Name, AttackName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHasBodyAttackRequirement NewRequirement = new CharacterHasBodyAttackRequirement(Params);
            NewRequirement._AttackNames = _AttackNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHasBodyAttackRequirement CopyRequirement = (CharacterHasBodyAttackRequirement)Copy;
            _AttackNames = CopyRequirement._AttackNames;
        }

        #region Properties

        [Category("Character")]
        [Description("The names of the attacks, separated by |, such as Claw|Claws.")]
        [DefaultValue("Jaws")]
        public string AttackNames
        {
            get
            {
                return _AttackNames;
            }

            set
            {
                _AttackNames = value;
            }
        }

        #endregion
    }
}
