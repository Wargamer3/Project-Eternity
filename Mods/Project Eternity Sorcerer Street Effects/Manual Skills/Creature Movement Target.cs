using ProjectEternity.Core.Skill;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetCreatureMovementTarget : SorcererStreetTerrainSpellTarget
    {
        public static string Name = "Sorcerer Street CreatureMovement Target";


        private byte _MinimumDistance;
        private byte _MaximumDistance;
        private bool _OwnCreaturesOnly;

        public SorcererStreetCreatureMovementTarget()
            : this(null)
        {
        }

        public SorcererStreetCreatureMovementTarget(SorcererStreetBattleParams Params)
            : this(Name, Params)
        {
        }

        protected SorcererStreetCreatureMovementTarget(string TargetName, SorcererStreetBattleParams Params)
            : base(TargetName, Params)
        {
            MinimumDistance = 1;
            MaximumDistance = 1;
        }

        protected override void Load(BinaryReader BR)
        {
            base.Load(BR);
            MinimumDistance = BR.ReadByte();
            MaximumDistance = BR.ReadByte();
            OwnCreaturesOnly = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            base.DoSave(BW);
            BW.Write(MinimumDistance);
            BW.Write(MaximumDistance);
            BW.Write(OwnCreaturesOnly);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            base.CopyMembers(Copy);
            SorcererStreetCreatureMovementTarget Source = (SorcererStreetCreatureMovementTarget)Copy;
            MinimumDistance = Source.MinimumDistance;
            MaximumDistance = Source.MaximumDistance;
            OwnCreaturesOnly = Source.OwnCreaturesOnly;
        }

        public override IEnumerable<TerrainSorcererStreet> EligibleTerrains(Player Target)
        {
            foreach (TerrainSorcererStreet ActiveTerritory in Params.Map.ListSummonedCreature)
            {
                if (CanChooseSourceTerritory(ActiveTerritory, Target))
                {
                    yield return ActiveTerritory;
                }
            }
        }

        protected override bool CanTargetPlayer(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (SpellContext.Target != SpellContext.SpellUser)
            {
                return false;
            }

            foreach (TerrainSorcererStreet MovableTerritory in GetMovableTerritories(Spell, SpellContext.SpellUser, SpellContext.SpellType))
            {
                return true;
            }
            return false;
        }

        public IEnumerable<TerrainSorcererStreet> GetMovableTerritories(ManualSkill Spell, Player SpellUser, SpellCard.SpellTypes SpellType)
        {
            foreach (TerrainSorcererStreet AllowedTerritory in AllowedTerritories(Spell, SpellUser, SpellType, EligibleTerrains(SpellUser)))
            {
                foreach (TerrainSorcererStreet DestinationTerritory in GetDestinationTerritories(Spell, AllowedTerritory, SpellUser, SpellType))
                {
                    yield return AllowedTerritory;
                    break;
                }
            }
        }

        protected bool CanChooseSourceTerritory(TerrainSorcererStreet SourceTerritory, Player SpellUser)
        {
            return SourceTerritory.DefendingCreature != null && SourceTerritory.PlayerOwner != null && (!OwnCreaturesOnly || SourceTerritory.PlayerOwner == SpellUser);
        }

        public IEnumerable<TerrainSorcererStreet> GetDestinationTerritories(ManualSkill Spell, TerrainSorcererStreet SourceTerritory, Player SpellUser, SpellCard.SpellTypes SpellType)
        {
            SorcererStreetMap Map = Params.Map;
            Player CreatureOwner = SourceTerritory.PlayerOwner;
            bool CanInvade = !SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).InvasionLimit;

            foreach (TerrainSorcererStreet DestinationTerritory in Map.GetTerritoriesWithinCreatureMovementRange(SourceTerritory, MinimumDistance, MaximumDistance))
            {
                if (DestinationTerritory.TerrainTypeIndex >= Map.TerrainHolder.ListTerrainType.Count || !SorcererStreetMap.IsCreatureLand(
                    Map.TerrainHolder.ListTerrainType[DestinationTerritory.TerrainTypeIndex]))
                {
                    continue;
                }

                CreatureCard Defender = DestinationTerritory.DefendingCreature;
                if ((Defender == null || CanInvade && DestinationTerritory.PlayerOwner.TeamIndex != CreatureOwner.TeamIndex
                    && !Defender.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).InvasionProtection)
                    && Map.AllowsTerrainSpell(Spell, DestinationTerritory, SpellType, IsSingleTarget))
                {
                    yield return DestinationTerritory;
                }
            }
        }

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            RandomPlayer = false;
            List<SpellActivationContext> ListChoice = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet Source in GetMovableTerritories(Spell, SpellContext.SpellUser, SpellContext.SpellType))
            {
                foreach (TerrainSorcererStreet Destination in GetDestinationTerritories(Spell, Source, SpellContext.SpellUser, SpellContext.SpellType))
                {
                    ListChoice.Add(new SpellActivationContext(SpellContext, SpellContext.SpellUser, null, SpellContext.Location, Source, Destination));
                }
            }
            return ListChoice;
        }

        public override void ChooseTarget(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            if (SpellTargets.Terrain == null)
            {
                ActionPanelSpellTargetChoice.ChooseTerritory(Params.Map, this, Spell, SpellTargets, GetMovableTerritories(Spell, SpellTargets.SpellUser, SpellTargets.SpellType));
            }
            else if (SpellTargets.SecondaryTerrain == null)
            {
                ActionPanelSpellTargetChoice.ChooseSecondTerritory(Params.Map, this, Spell, SpellTargets, GetDestinationTerritories(Spell, SpellTargets.Terrain, SpellTargets.SpellUser, SpellTargets.SpellType));
            }
            else
            {
                ConfirmTerritoryTarget(Spell, SpellTargets);
            }
        }

        public override SpellActivationContext GetTargetsForCast(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            Player SpellUser = SpellTargets.SpellUser;
            TerrainSorcererStreet Source = SpellTargets.Terrain;
            SpellCard.SpellTypes SpellType = SpellTargets.SpellType;
            if (SpellTargets.Target != SpellUser || !CanChoosePlayer(SpellUser, SpellUser) || !ContainsTerritory(Source, AllowedTerritories(Spell, SpellUser, SpellType, EligibleTerrains(SpellUser)))
                || !ContainsTerritory(SpellTargets.SecondaryTerrain, GetDestinationTerritories(Spell, Source, SpellUser, SpellType)))
            {
                return null;
            }

            return SpellTargets;
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetCreatureMovementTarget NewTarget = new SorcererStreetCreatureMovementTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }

        #region Properties

        [CategoryAttribute("Target"),
        DescriptionAttribute("Fewest grid steps a creature can move."),
        DefaultValueAttribute((byte)1)]
        public byte MinimumDistance
        {
            get
            {
                return _MinimumDistance;
            }
            set
            {
                _MinimumDistance = value;
            }
        }

        [CategoryAttribute("Target"),
        DescriptionAttribute("Most grid steps a creature can move."),
        DefaultValueAttribute((byte)1)]
        public byte MaximumDistance
        {
            get
            {
                return _MaximumDistance;
            }
            set
            {
                _MaximumDistance = value;
            }
        }

        [CategoryAttribute("Target"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public bool OwnCreaturesOnly
        {
            get
            {
                return _OwnCreaturesOnly;
            }
            set
            {
                _OwnCreaturesOnly = value;
            }
        }

        #endregion
    }
}
