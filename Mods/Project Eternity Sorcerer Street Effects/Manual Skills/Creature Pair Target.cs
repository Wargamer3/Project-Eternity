using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCreaturePairTarget : SorcererStreetSpellTarget
    {
        public static string Name = "Sorcerer Street CreaturePair Target";

        private FirstCreatureOwners _FirstCreatureOwner;
        public enum FirstCreatureOwners { SelectedPlayer, SpellUser }

        public SorcererStreetCreaturePairTarget()
            : this(null)
        {
        }

        public SorcererStreetCreaturePairTarget(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            base.Load(BR);
            _FirstCreatureOwner = (FirstCreatureOwners)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            base.DoSave(BW);
            BW.Write((byte)_FirstCreatureOwner);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            base.CopyMembers(Copy);
            SorcererStreetCreaturePairTarget CopyTarget = (SorcererStreetCreaturePairTarget)Copy;
            _FirstCreatureOwner = CopyTarget._FirstCreatureOwner;
        }

        private List<SpellActivationContext> GetCreaturePairs(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            Player FirstCreatureOwner = SpellContext.Target;
            if (_FirstCreatureOwner == FirstCreatureOwners.SpellUser)
            {
                FirstCreatureOwner = SpellContext.SpellUser;
            }

            List<SpellActivationContext> ListCreaturePair = new List<SpellActivationContext>();

            foreach (TerrainSorcererStreet FirstTerritory in FirstCreatureOwner.ListSummonedCreature)
            {
                if (SpellContext.Terrain != null && FirstTerritory != SpellContext.Terrain)
                {
                    continue;
                }

                foreach (TerrainSorcererStreet SecondTerritory in SpellContext.Target.ListSummonedCreature)
                {
                    if (FirstTerritory == SecondTerritory || SpellContext.SecondaryTerrain != null && SecondTerritory != SpellContext.SecondaryTerrain)
                    {
                        continue;
                    }

                    SpellActivationContext CreaturePair = new SpellActivationContext(SpellContext, SpellContext.Target, null, SpellContext.Location, FirstTerritory, SecondTerritory);
                    if (Params.Map.AllowsTerrainSpell(Spell, FirstTerritory, SpellContext.SpellType, IsSingleTarget)
                        && Params.Map.AllowsTerrainSpell(Spell, SecondTerritory, SpellContext.SpellType, IsSingleTarget) && Params.Map.MeetsSpellRequirements(Spell, CreaturePair))
                    {
                        ListCreaturePair.Add(CreaturePair);
                    }
                }
            }
            return ListCreaturePair;
        }

        protected override bool CanTargetPlayer(ManualSkill Spell)
        {
            if (_FirstCreatureOwner == FirstCreatureOwners.SpellUser && !AllowsPlayerSpell(Spell))
            {
                return false;
            }
            return GetCreaturePairs(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            RandomPlayer = false;

            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetEligiblePlayers(Spell, SpellContext))
            {
                ListSpellTargets.AddRange(GetCreaturePairs(Spell, new SpellActivationContext(SpellContext, TargetPlayer)));
            }

            return ListSpellTargets;
        }

        public override void ChooseTarget(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<SpellActivationContext> ListCreaturePair = GetCreaturePairs(Spell, SpellContext);
            List<TerrainSorcererStreet> ListTerritory = new List<TerrainSorcererStreet>();
            if (SpellContext.Terrain == null)
            {
                foreach (SpellActivationContext CreaturePair in ListCreaturePair)
                {
                    if (!ListTerritory.Contains(CreaturePair.Terrain))
                    {
                        ListTerritory.Add(CreaturePair.Terrain);
                    }
                }
                ActionPanelSpellTargetChoice.ChooseTerritory(Params.Map, this, Spell, SpellContext, ListTerritory);
            }
            else if (SpellContext.SecondaryTerrain == null)
            {
                foreach (SpellActivationContext CreaturePair in ListCreaturePair)
                {
                    ListTerritory.Add(CreaturePair.SecondaryTerrain);
                }
                ActionPanelSpellTargetChoice.ChooseSecondTerritory(Params.Map, this, Spell, SpellContext, ListTerritory);
            }
            else if (_FirstCreatureOwner == FirstCreatureOwners.SpellUser)
            {
                ConfirmPlayerTarget(Spell, SpellContext);
            }
            else
            {
                ConfirmTerritoryTarget(Spell, SpellContext);
            }
        }

        public override SpellActivationContext GetTargetsForCast(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            if (!CanUsePlayerTarget(Spell, SpellContext))
            {
                return null;
            }
            return SpellContext;
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetCreaturePairTarget NewTarget = new SorcererStreetCreaturePairTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }

        #region Properties

        [Category("Target"), Description("Whether the first creature belongs to the selected player or the player casting the spell."), DefaultValue(FirstCreatureOwners.SelectedPlayer)]
        public FirstCreatureOwners FirstCreatureOwner
        {
            get
            {
                return _FirstCreatureOwner;
            }
            set
            {
                _FirstCreatureOwner = value;
            }
        }

        #endregion
    }
}
