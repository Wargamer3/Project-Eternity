using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell opens its two openings once its moves are over and its area is placed (SpellLinkedOpenings).
    public sealed class SpellLinkedOpeningsFollowUp : SpellFollowUp
    {
        // PlacedAreas: in the middle of the two areas the spell was cast at. EndsOfMove: where its user stood as it cast it, and where it stands after its move. SpellUserAndArea:
        // beside its user, on the side of the area, and in the middle of the area.
        public enum Places : byte { PlacedAreas, EndsOfMove, SpellUserAndArea }

        private const float SpaceFeet = 5f;

        private readonly Places Place;
        private readonly bool IsOneWay;
        private readonly bool SendsSpellUser;

        public SpellLinkedOpeningsFollowUp(Places Place, bool IsOneWay, bool SendsSpellUser)
        {
            this.Place = Place;
            this.IsOneWay = IsOneWay;
            this.SendsSpellUser = SendsSpellUser;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            List<SpellDamageArea> ListOpening = GetOpenings(LastingSpell, SpellUser);
            if (ListOpening.Count == 2 && SpellUser.ActiveSpells.IsLasting(LastingSpell))
            {
                SpellZone OpeningZone = new SpellZone(LastingSpell, new SpellDamageArea(ListOpening), 0, 0, 0, new SpellZoneRules(0, false, false, SpellZone.EntryLimits.OncePerRound, false));
                OpeningZone.Openings = new SpellLinkedOpenings(IsOneWay);
                LastingSpell.ListZone.Add(OpeningZone);
                OpeningZone.AddCreaturesInside(Fight);
                if (!SendsSpellUser)
                {
                    OpeningZone.Openings.NoteStandingCreatures(Fight, OpeningZone);
                }

                Fight.ReportOutcome(new CombatLogLine().AddText("Two openings now lead to each other."));
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        private List<SpellDamageArea> GetOpenings(ActiveSpell LastingSpell, PlayerCharacter SpellUser)
        {
            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            List<Vector3> ListCenter = new List<Vector3>();
            switch (Place)
            {
                case Places.EndsOfMove:
                    ListCenter.Add(LastingSpell.UserPlaceAtCast.GetPointFor(SpellUser));
                    ListCenter.Add(SpellUser.Position);
                    break;

                case Places.SpellUserAndArea:
                    if (LastingSpell.CastArea != null)
                    {
                        Vector3 FarCenter = LastingSpell.CastArea.InFrame(Frame).Origin;
                        ListCenter.Add(GetNearCenter(SpellUser, FarCenter));
                        ListCenter.Add(FarCenter);
                    }

                    break;

                default:
                    if (LastingSpell.CastArea != null)
                    {
                        foreach (SpellDamageArea PlacedPiece in LastingSpell.CastArea.InFrame(Frame).GetPieces())
                        {
                            ListCenter.Add(PlacedPiece.Origin);
                        }
                    }

                    break;
            }

            List<SpellDamageArea> ListOpening = new List<SpellDamageArea>();
            foreach (Vector3 OpeningCenter in ListCenter)
            {
                ListOpening.Add(new SpellDamageArea(Frame, OpeningCenter, PracticeMath.ToUnits(SpaceFeet * .5f)));
            }

            return ListOpening;
        }

        // In the space of the user of the spell when it goes through at once, beside it otherwise.
        private Vector3 GetNearCenter(PlayerCharacter SpellUser, Vector3 FarCenter)
        {
            Vector3 Toward = FarCenter - SpellUser.Position;
            Toward.Z = 0f;
            if (SendsSpellUser || Toward.LengthSquared() < 1f)
            {
                return SpellUser.Position;
            }

            Toward.Normalize();
            return SpellUser.Position + Toward * PracticeMath.ToUnits(SpaceFeet);
        }
    }
}
