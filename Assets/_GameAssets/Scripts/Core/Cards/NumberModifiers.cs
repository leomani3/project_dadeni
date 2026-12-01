namespace Deckbuilder.Cards
{
    public class NumberModifiers
    {
        private float m_added;
        private float m_multiplier = 1f;

        public void Add(float _value)
        {
            m_added += _value;
        }

        public void AddPercent(float _percent)
        {
            m_multiplier *= 1f + _percent / 100f;
        }

        public float Apply(float _number)
        {
            return (_number + m_added) * m_multiplier;
        }
    }
}
