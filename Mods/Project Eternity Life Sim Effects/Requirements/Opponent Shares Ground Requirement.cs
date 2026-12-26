using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character and the opponent both stand on the ground, in one of the terrains, as on the stone of a mountain.
    public sealed class OpponentSharesGroundRequirement : LifeSimRequirement
    {
        private string _Terrains = "Mountain|Underground|Desert";

        public OpponentSharesGroundRequirement()
            : this(null)
        {
        }

        public OpponentSharesGroundRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Shares Ground", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Terrains = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Terrains);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Character = Params.BattleContext.Self;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (!Character.Movement.IsGroundedForCombat() || !Opponent.Movement.IsGroundedForCombat())
            {
                return false;
            }

            foreach (string TerrainName in _Terrains.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                NaturalSurroundings.Terrains Terrain = Enum.Parse<NaturalSurroundings.Terrains>(TerrainName);
                if (Character.Combat.WildSkills.Surroundings.IsIn(Terrain) && Opponent.Combat.WildSkills.Surroundings.IsIn(Terrain))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSharesGroundRequirement NewRequirement = new OpponentSharesGroundRequirement(Params);
            NewRequirement._Terrains = _Terrains;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentSharesGroundRequirement CopyRequirement = (OpponentSharesGroundRequirement)Copy;
            _Terrains = CopyRequirement._Terrains;
        }

        #region Properties

        [Category("Terrain")]
        [Description("The terrains, separated by |, as Mountain|Underground.")]
        [DefaultValue("Mountain|Underground|Desert")]
        public string Terrains
        {
            get
            {
                return _Terrains;
            }

            set
            {
                _Terrains = value;
            }
        }

        #endregion
    }
}
