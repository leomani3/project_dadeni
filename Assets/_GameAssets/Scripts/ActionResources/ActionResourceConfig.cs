using Deckbuilder.Text;
using Deckbuilder.UI;
using Sirenix.OdinInspector;
using Stats;
using UnityEngine;

namespace Deckbuilder.ActionResources
{
    [CreateAssetMenu(fileName = "NewActionResource", menuName = "Deckbuilder/Action Resource")]
    public class ActionResourceConfig : ScriptableObject
    {
        [SerializeField] private string m_id;
        [SerializeField] private string m_displayName;
        [SerializeField] private string m_shortName;
        [SerializeField, TextArea] private string m_description;
        [SerializeField] private Color m_color = Color.white;
        [SerializeField, Required] private Sprite m_badgeFace;
        [SerializeField, Required] private Sprite m_badgeBack;
        [SerializeField, Tooltip("From the middle of the badge, as a portion of its size.")] private Vector2 m_badgeNumberOffset;
        [SerializeField, Tooltip("How far the back layer travels, as a portion of the badge's size.")] private Vector2 m_badgeBackSlide;
        [SerializeField, Tooltip("How much the back layer grows, 0.1 being 10%.")] private float m_badgeBackGrowth;
        [SerializeField] private StatType m_maxStat;
        [SerializeField] private bool m_startsCombatFull = true;
        [SerializeField] private bool m_refillsOnTurnStart = true;
        [SerializeField, Min(0), Tooltip("Never goes above the max.")] private int m_gainOnTurnEnd;
        [SerializeField, Tooltip("Whether cards and effects can give more of it than the max.")] private bool m_canExceedMax;

        public string Id => m_id;
        public string DisplayName => m_displayName;
        public string ShortName => m_shortName;
        public Color Color => m_color;
        public Sprite BadgeFace => m_badgeFace;
        public Sprite BadgeBack => m_badgeBack;
        public Vector2 BadgeNumberOffset => m_badgeNumberOffset;
        public Vector2 BadgeBackSlide => m_badgeBackSlide;
        public float BadgeBackGrowth => m_badgeBackGrowth;
        public StatType MaxStat => m_maxStat;
        public bool StartsCombatFull => m_startsCombatFull;
        public bool RefillsOnTurnStart => m_refillsOnTurnStart;
        public int GainOnTurnEnd => m_gainOnTurnEnd;
        public bool CanExceedMax => m_canExceedMax;

        public int LimitGain(int _amount, int _remaining, int _max)
        {
            return m_canExceedMax ? _amount : LimitGainToMax(_amount, _remaining, _max);
        }

        public static int LimitGainToMax(int _amount, int _remaining, int _max)
        {
            return Mathf.Min(_amount, Mathf.Max(0, _max - _remaining));
        }

        public string BuildIcons(int _count)
        {
            return AccentWordMatcher.TagIcons(m_displayName, _count);
        }

        public string BuildDescription()
        {
            return TooltipContent.FormatBody(m_description, m_gainOnTurnEnd);
        }
    }
}
