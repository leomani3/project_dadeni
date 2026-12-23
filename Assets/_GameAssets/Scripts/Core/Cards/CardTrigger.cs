namespace Deckbuilder.Cards
{
    public enum CardTrigger
    {
        None = -1,
        OwnerTurnStart = 0,
        OwnerTurnEnd = 1,
        UnitDeath = 2,
        OwnerPlaysCard = 3,
        OwnerDeath = 4
    }
}
