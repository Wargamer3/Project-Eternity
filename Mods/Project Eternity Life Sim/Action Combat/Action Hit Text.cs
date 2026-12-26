using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a blow did, shown a moment over the creature it touched: its damage, or how it was avoided.
    public sealed class ActionHitText
    {
        public enum Kinds { Damage, Critical, Glancing, Defense, Healing }

        public const double ShownSeconds = .9d;

        public readonly PlayerCharacter Target;
        public readonly string Text;
        public readonly Kinds Kind;
        // To one side or the other, so blows that land together don't hide each other.
        public readonly float SideShare;
        public double ElapsedSeconds;

        public ActionHitText(PlayerCharacter Target, string Text, Kinds Kind, float SideShare)
        {
            this.Target = Target;
            this.Text = Text;
            this.Kind = Kind;
            this.SideShare = SideShare;
        }

        public float GetProgress()
        {
            return MathHelper.Clamp((float)(ElapsedSeconds / ShownSeconds), 0f, 1f);
        }
    }
}
