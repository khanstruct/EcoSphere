using UnityEngine;
namespace EcoSphere
{
    // Checks of sphere mechanics on hand-built boards run on a world with no modifiers, so whatever a world happens to roll
    // (a Defense Grid drone in the shot's path, an Eclipse) never changes what they measure.
    public static class TestWorlds
    {
        public static WorldRecord Plain(int system, int slot, string check)
        {
            var record = WorldLevels.Get(system, slot);
            if (record.modifiers.Count > 0) Debug.Log(check + ": testing on world " + system + "-" + slot + " without its modifiers (" + string.Join(", ", record.modifiers) + ")");
            record.modifiers.Clear(); WorldModifierRules.Apply(record, WorldCatalog.Current);
            return record;
        }
    }
}
