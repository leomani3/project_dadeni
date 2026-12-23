using System;
using System.Collections.Generic;

[Flags]
public enum EntityType
{
    Player     = 1 << 0,
    Snakelet   = 1 << 1,
    Boss       = 1 << 2,
    GrimReaper = 1 << 3,
    Snake      = 1 << 4,
    Flame      = 1 << 5,
    Gloom      = 1 << 6,
    Wraith     = 1 << 7,
    SnakeNaga  = 1 << 8,
    Tracker        = 1 << 9,
    Prowler        = 1 << 10,
    Harpooner      = 1 << 11,
    Trapper        = 1 << 12,
    Huntsman       = 1 << 13,
    MasterHuntsman = 1 << 14,
    Spitter        = 1 << 15,
    Crawler        = 1 << 16,
    Plaguebearer   = 1 << 17,
    Bloated        = 1 << 18,
    Alchemist      = 1 << 19,
    PutridMother   = 1 << 20,
}

public static class EntityTypeExtensions
{
    public static List<EntityType> GetFlags(this EntityType entityType)
    {
        List<EntityType> flags = new List<EntityType>();
        foreach (EntityType value in Enum.GetValues(typeof(EntityType)))
        {
            if (value != 0 && (entityType & value) == value)
                flags.Add(value);
        }
        return flags;
    }
}
