using System.Collections.Generic;
using System.Linq;
using Deckbuilder.StatusEffects;
using Deckbuilder.Text;
using Deckbuilder.UI;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.Effects
{
    [CreateAssetMenu(fileName = "NewEffect", menuName = "Deckbuilder/Effect")]
    public class EffectConfig : ScriptableObject
    {
        public const string RESOURCES_FOLDER = "Effects";

        [SerializeField] private string m_id;
        [SerializeField] private string m_displayName;
        [SerializeField, Tooltip("Other ways texts write the name, such as a plural or an abbreviation.")] private List<string> m_otherSpellings = new List<string>();
        [SerializeField, Required] private Sprite m_icon;
        [SerializeField, Tooltip("None for an effect that only names a triggered effect or a power.")] private StatusEffectType m_type = StatusEffectType.None;
        [SerializeField, TextArea] private string m_description;
        [SerializeField, TextArea] private string m_generalDescription;
        [SerializeField] private StatusEffectDecayTiming m_decayTiming;
        [SerializeField] private bool m_isDebuff;
        [SerializeField] private float m_potency;

        public string Id => m_id;
        public StatusEffectType Type => m_type;
        public string DisplayName => m_displayName;
        public List<string> Spellings => m_otherSpellings.Prepend(m_displayName).ToList();
        public Sprite Icon => m_icon;
        public StatusEffectDecayTiming DecayTiming => m_decayTiming;
        public bool IsDebuff => m_isDebuff;
        public float Potency => m_potency;

        public string BuildDescription(int _stacks)
        {
            return TooltipContent.FormatBody(m_description, _stacks, m_potency, _stacks * m_potency);
        }

        public string BuildGeneralDescription()
        {
            return TooltipContent.FormatBody(m_generalDescription, m_potency);
        }

        public static EffectConfig[] LoadAll()
        {
            return Resources.LoadAll<EffectConfig>(RESOURCES_FOLDER);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall -= AccentWordLibrary.RefreshWords;
            UnityEditor.EditorApplication.delayCall += AccentWordLibrary.RefreshWords;
        }
#endif
    }
}
