namespace Tartarus.Domain.Entities
{
    public enum PlayerStance
    {
        Stand,
        Crouch,
        Prone
    }

    public readonly struct StanceModifier
    {
        public float SpeedMultiplier { get; }
        public float ColliderHeight { get; }
        public float CameraHeight { get; }
        public float SpreadMultiplier { get; }

        public StanceModifier(float speedMultiplier, float colliderHeight, float cameraHeight, float spreadMultiplier)
        {
            SpeedMultiplier = speedMultiplier;
            ColliderHeight = colliderHeight;
            CameraHeight = cameraHeight;
            SpreadMultiplier = spreadMultiplier;
        }

        public static StanceModifier For(PlayerStance stance)
        {
            switch (stance)
            {
                case PlayerStance.Crouch:
                    return new StanceModifier(0.52f, 1.0f, 0.95f, 0.65f);
                case PlayerStance.Prone:
                    return new StanceModifier(0.22f, 0.55f, 0.45f, 0.40f);
                default:
                    return new StanceModifier(1.0f, 1.8f, 1.6f, 1.0f);
            }
        }
    }
}
