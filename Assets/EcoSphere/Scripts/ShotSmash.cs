namespace EcoSphere
{
    // Shared rule for a smashing shot (SphereDefinition.smashesOnImpact, e.g. Brick): it smashes the first sphere it hits and takes
    // its cell, unless that is the core, an infested sphere (its alien is knocked off as usual instead) or a sphere that resists
    // smashing (Brick, Metal). A snowball has lost its type, so it always smashes, whatever it was.
    public static class ShotSmash
    {
        public static bool Smashes(SphereDefinition shot, SphereDefinition target, bool isCore, bool infested, bool snowball)
        {
            if (!shot || !shot.smashesOnImpact || isCore || infested) return false;
            return snowball || (target && !target.resistsSmash);
        }
    }
}
