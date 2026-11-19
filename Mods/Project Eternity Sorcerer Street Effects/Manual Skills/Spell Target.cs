using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class SorcererStreetSpellTarget : SorcererStreetTarget
    {

        private PlayerTargets _PlayerTarget;
        public enum PlayerTargets { Self, Any, Enemy, RandomEnemy, Other }

        protected SorcererStreetSpellTarget(string Name, SorcererStreetBattleParams Params)
            : base(Name, true, true, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            LoadPlayerScope(BR);
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)PlayerTarget);
        }

        protected void LoadPlayerScope(BinaryReader BR)
        {
            PlayerTarget = (PlayerTargets)BR.ReadByte();
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetSpellTarget Source = (SorcererStreetSpellTarget)Copy;
            PlayerTarget = Source.PlayerTarget;
        }

        protected virtual bool CanTargetPlayer(ManualSkill Spell)
        {
            return AllowsPlayerSpell(Spell) && Params.Map.MeetsSpellRequirements(Spell, Params.GlobalSpellContext) && CanActivateSpellEffects(Spell);
        }

        private bool IsEligiblePlayer(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            SpellActivationContext PreviousSpell = Params.GlobalSpellContext;
            Params.GlobalSpellContext = SpellTargets;
            try
            {
                return CanChoosePlayer(SpellTargets.SpellUser, SpellTargets.Target) && CanTargetPlayer(Spell);
            }
            finally
            {
                Params.GlobalSpellContext = PreviousSpell;
            }
        }

        protected bool CanChoosePlayer(Player SpellUser, Player TargetPlayer)
        {
            if (TargetPlayer.Inventory == null || TargetPlayer.TeamIndex < 0 || (PlayerTarget == PlayerTargets.Self && TargetPlayer != SpellUser) || (PlayerTarget == PlayerTargets.Other
                && TargetPlayer == SpellUser) || ((PlayerTarget == PlayerTargets.Enemy || PlayerTarget == PlayerTargets.RandomEnemy) && TargetPlayer.TeamIndex == SpellUser.TeamIndex))
            {
                return false;
            }

            return true;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (SpellContext.Target != null)
            {
                return IsEligiblePlayer(Spell, SpellContext);
            }
            return HasEligiblePlayer(Spell, SpellContext);
        }

        private bool HasEligiblePlayer(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            foreach (Player TargetPlayer in Params.Map.ListPlayer)
            {
                if (IsEligiblePlayer(Spell, new SpellActivationContext(SpellContext, TargetPlayer)))
                {
                    return true;
                }
            }
            return false;
        }

        public List<Player> GetEligiblePlayers(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<Player> ListEligiblePlayer = new List<Player>();
            foreach (Player TargetPlayer in Params.Map.ListPlayer)
            {
                if (IsEligiblePlayer(Spell, new SpellActivationContext(SpellContext, TargetPlayer)))
                {
                    ListEligiblePlayer.Add(TargetPlayer);
                }
            }
            return ListEligiblePlayer;
        }

        public override void ActivateSkillFromMenu(ManualSkill ActiveSkill)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            BeginTargetSelection(ActiveSkill, SpellContext);
        }

        protected void BeginTargetSelection(ManualSkill ActiveSkill, SpellActivationContext SpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            if (Map.IsOnlineClient || Map.OnlineServer != null)
            {
                return;
            }

            Player SpellUser = SpellContext.SpellUser;
            List<Player> ListEligiblePlayer = GetEligiblePlayers(ActiveSkill, SpellContext);
            if (ListEligiblePlayer.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
                return;
            }

            if (PlayerTarget == PlayerTargets.RandomEnemy)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelConfirmSpellTarget(Map, this, ActiveSkill, SpellContext, "Cast on a random enemy Cepter?"));
            }
            else if (PlayerTarget == PlayerTargets.Self)
            {
                ChooseTarget(ActiveSkill, SpellContext);
            }
            else
            {
                ActionPanelSpellTargetChoice.ChoosePlayer(Map, this, ActiveSkill, SpellContext, ListEligiblePlayer);
            }
        }

        public virtual void ChooseTarget(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            ConfirmPlayerTarget(Spell, SpellTargets);
        }

        public void ConfirmPlayerTarget(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            ShowConfirmation(Spell, SpellTargets, null);
        }

        protected void ConfirmTerritoryTarget(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            ShowConfirmation(Spell, SpellTargets, SpellTargets.Terrain);
        }

        private void ShowConfirmation(ManualSkill Spell, SpellActivationContext SpellTargets, TerrainSorcererStreet CastTerritory)
        {
            string TargetName = SpellTargets.Target.Name;
            if (SpellTargets.SelectedCardType != null)
            {
                TargetName = SpellTargets.SelectedCardType;
            }
            else if (SpellTargets.SelectedCard != null)
            {
                TargetName = SpellTargets.SelectedCard.Name;
            }
            else if (SpellTargets.Terrain != null && SpellTargets.Terrain.DefendingCreature != null)
            {
                TargetName = SpellTargets.Terrain.DefendingCreature.Name;
            }

            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelConfirmSpellTarget(Params.Map, this, Spell, SpellTargets, "Cast on " + TargetName + "?", CastTerritory));
        }

        public virtual SpellActivationContext GetTargetsForCast(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            if (!CanUsePlayerTarget(Spell, SpellTargets))
            {
                return null;
            }

            return SpellTargets;
        }

        protected bool CanUsePlayerTarget(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            return IsEligiblePlayer(Spell, SpellTargets);
        }

        protected static bool ContainsTerritory(TerrainSorcererStreet SelectedTerritory, IEnumerable<TerrainSorcererStreet> ListEligibleTerritory)
        {
            foreach (TerrainSorcererStreet Territory in ListEligibleTerritory)
            {
                if (Territory == SelectedTerritory)
                {
                    return true;
                }
            }

            return false;
        }

        protected static bool ContainsCard(Card SelectedCard, IEnumerable<Card> ListEligibleCard)
        {
            foreach (Card EligibleCard in ListEligibleCard)
            {
                if (EligibleCard == SelectedCard)
                {
                    return true;
                }
            }

            return false;
        }

        #region Properties

        [CategoryAttribute("Target"),
        DescriptionAttribute("Which players the spell can target."),
        DefaultValueAttribute(PlayerTargets.Self)]
        public PlayerTargets PlayerTarget
        {
            get
            {
                return _PlayerTarget;
            }
            set
            {
                _PlayerTarget = value;
            }
        }

        #endregion
    }

    public abstract class SorcererStreetTerrainSpellTarget : SorcererStreetSpellTarget
    {
        protected SorcererStreetTerrainSpellTarget(string Name, SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }

        public abstract IEnumerable<TerrainSorcererStreet> EligibleTerrains(Player TargetPlayer);

        protected override bool CanTargetPlayer(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            foreach (TerrainSorcererStreet Territory in AllowedTerritories(Spell, SpellContext.SpellUser, SpellContext.SpellType, EligibleTerrains(SpellContext.Target)))
            {
                return true;
            }
            return false;
        }

        protected IEnumerable<TerrainSorcererStreet> AllowedTerritories(ManualSkill Spell, Player SpellUser, SpellCard.SpellTypes SpellType,
            IEnumerable<TerrainSorcererStreet> ListSpellTargetTerritory)
        {
            foreach (TerrainSorcererStreet Territory in ListSpellTargetTerritory)
            {
                if (Params.Map.AllowsTerrainSpell(Spell, Territory, SpellType, IsSingleTarget) && Params.Map.MeetsSpellRequirements(Spell, SpellUser, Territory.PlayerOwner, Territory))
                {
                    yield return Territory;
                }
            }
        }

        public override SpellActivationContext GetTargetsForCast(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            if (!CanUsePlayerAndTerritoryTargets(Spell, SpellTargets))
            {
                return null;
            }

            return SpellTargets;
        }

        protected bool CanUsePlayerAndTerritoryTargets(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            return CanUsePlayerTarget(Spell, SpellTargets) && ContainsTerritory(SpellTargets.Terrain, AllowedTerritories(Spell, SpellTargets.SpellUser, SpellTargets.SpellType,
                EligibleTerrains(SpellTargets.Target)));
        }
    }
}
