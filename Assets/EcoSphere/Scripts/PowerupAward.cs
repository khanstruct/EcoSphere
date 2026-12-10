namespace EcoSphere
{
    // One power-up a level awarded, in the order it was awarded, and whether storage took it (ProfileService.GrantPowerup:
    // false when storage was full, and the power-up was lost). The level keeps them all and hands them to Results (WorldResult).
    public readonly struct PowerupAward
    {
        public readonly PowerupDefinition powerup;
        public readonly bool stored;
        public PowerupAward(PowerupDefinition powerup, bool stored) { this.powerup = powerup; this.stored = stored; }
    }
}
