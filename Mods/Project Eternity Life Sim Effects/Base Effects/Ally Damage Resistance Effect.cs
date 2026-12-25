using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature the character protects resists the damage it is about to take, by an amount and a part of the level of the character, as a champion shields an ally. The
    // others near the character can resist the same damage. Added at the Would Take Damage moment, where the requirements say which creature and which damage.
    public sealed class AllyDamageResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Ally Damage Resistance";

        private string _DamageTypes = "All";
        private int _Amount = 2;
        private int _LevelsPerPoint = 1;
        private int _SharedFeet = 0;
        private int _SharedReduction = 2;

        public AllyDamageResistanceEffect()
            : base(Name, false)
        {
        }

        public AllyDamageResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
            _LevelsPerPoint = BR.ReadInt32();
            _SharedFeet = BR.ReadInt32();
            _SharedReduction = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
            BW.Write(_LevelsPerPoint);
            BW.Write(_SharedFeet);
            BW.Write(_SharedReduction);
        }

        public override bool CanActivate()
        {
            return true;
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Protector = Params.BattleContext.Self;
            PlayerCharacter ProtectedCreature = Params.BattleContext.ThreatenedCreature;
            int Resistance = _Amount;
            if (_LevelsPerPoint > 0)
            {
                Resistance += Protector.Level / _LevelsPerPoint;
            }

            Params.DamageContext.Reactions.ListProtection.Add(new DamageProtection(ProtectedCreature, _DamageTypes, Resistance));
            if (_SharedFeet > 0)
            {
                foreach (PlayerCharacter Combatant in Params.BattleContext.Fight.Bodies)
                {
                    if (Combatant != ProtectedCreature && IsReached(Protector, Combatant))
                    {
                        Params.DamageContext.Reactions.ListProtection.Add(new DamageProtection(Combatant, _DamageTypes, Resistance - _SharedReduction));
                    }
                }
            }

            return "Resistance " + Resistance + " to " + _DamageTypes;
        }

        private bool IsReached(PlayerCharacter Protector, PlayerCharacter Combatant)
        {
            if (Combatant == Protector)
            {
                return true;
            }

            return Params.BattleContext.Fight.Relations.IsAllied(Protector, Combatant)
                && CombatFrame.Distance(Protector, Combatant) <= OverworldEncounter.GetReachUnits(Protector, Combatant, _SharedFeet);
        }

        protected override BaseEffect DoCopy()
        {
            AllyDamageResistanceEffect NewEffect = new AllyDamageResistanceEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            NewEffect._LevelsPerPoint = _LevelsPerPoint;
            NewEffect._SharedFeet = _SharedFeet;
            NewEffect._SharedReduction = _SharedReduction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AllyDamageResistanceEffect CopyEffect = (AllyDamageResistanceEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
            _LevelsPerPoint = CopyEffect._LevelsPerPoint;
            _SharedFeet = CopyEffect._SharedFeet;
            _SharedReduction = CopyEffect._SharedReduction;
        }

        #region Properties

        [Category("Resistance")]
        [Description("Damage types resisted, separated by |, such as Physical or All.")]
        [DefaultValue("All")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Resistance")]
        [Description("Amount the level of the character is added to.")]
        [DefaultValue(2)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        [Category("Resistance")]
        [Description("How many levels of the character add 1 to the amount: 1 for its whole level. 0 when its level does not count.")]
        [DefaultValue(1)]
        public int LevelsPerPoint
        {
            get
            {
                return _LevelsPerPoint;
            }

            set
            {
                _LevelsPerPoint = value;
            }
        }

        [Category("Resistance")]
        [Description("Distance within which the character and its other allies resist the same damage, when it reaches them too. 0 for none.")]
        [DefaultValue(0)]
        public int SharedFeet
        {
            get
            {
                return _SharedFeet;
            }

            set
            {
                _SharedFeet = value;
            }
        }

        [Category("Resistance")]
        [Description("How much less the character and its other allies resist.")]
        [DefaultValue(2)]
        public int SharedReduction
        {
            get
            {
                return _SharedReduction;
            }

            set
            {
                _SharedReduction = value;
            }
        }

        #endregion
    }
}
