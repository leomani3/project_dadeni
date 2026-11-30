using System;

namespace Deckbuilder.Cards
{
    public enum PowerTrigger
    {
        OwnerTurnStart = 0,
        OwnerTurnEnd = 1,
        UnitDeath = 2
    }

    public static class PowerTriggerExtensions
    {
        public static string GetDescriptionPrefix(this PowerTrigger _trigger)
        {
            switch (_trigger)
            {
                case PowerTrigger.OwnerTurnStart:
                    return "At the start of your turn, ";

                case PowerTrigger.OwnerTurnEnd:
                    return "At the end of your turn, ";

                case PowerTrigger.UnitDeath:
                    return "When a unit dies, ";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_trigger), _trigger, "This power trigger has no description.");
            }
        }
    }
}
