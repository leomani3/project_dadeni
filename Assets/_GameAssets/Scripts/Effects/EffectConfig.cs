using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards;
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
        [SerializeField] private bool m_isDebuff;
        [SerializeField, Tooltip("Off: the unit has the effect or not, and applying it again does not add up.")] private bool m_usesAmount = true;
        [SerializeField, Tooltip("Only for an effect whose single behaviour reacts to an event. On: a card applying it to its caster writes the whole rule instead of the effect's name.")] private bool m_isSpelledOut;
        [SerializeReference] private List<EffectBehaviour> m_behaviours = new List<EffectBehaviour>();
        [SerializeField, TextArea, Tooltip("On a unit: {0} amount, {1} value of the first number change without its sign, {2} both multiplied. Empty: written from the rule when the single behaviour reacts to an event.")] private string m_description;
        [SerializeField, TextArea, Tooltip("On the effect's name: {0} value of the first number change without its sign.")] private string m_generalDescription;

        public string Id => m_id;
        public string DisplayName => m_displayName;
        public List<string> Spellings => m_otherSpellings.Prepend(m_displayName).ToList();
        public Sprite Icon => m_icon;
        public bool IsDebuff => m_isDebuff;
        public bool UsesAmount => m_usesAmount;
        public bool HasDescription => !string.IsNullOrEmpty(m_description);
        public IEnumerable<ReactToEventBehaviour> Reactions => m_behaviours.OfType<ReactToEventBehaviour>();
        public ReactToEventBehaviour OnlyReaction => m_behaviours.Count == 1 ? m_behaviours[0] as ReactToEventBehaviour : null;
        public bool IsSpelledOut => m_isSpelledOut && OnlyReaction != null;
        public bool LosesAmount => m_behaviours.OfType<LoseAmountBehaviour>().Any();
        public bool NegatesDebuffs => m_behaviours.OfType<NegateDebuffsBehaviour>().Any();

        public bool PreventsMovement => m_behaviours.OfType<PreventMovementBehaviour>().Any();
        public IEnumerable<EffectConfig> PreservedOpponentsEffects => m_behaviours.OfType<PreserveOpponentsEffectBehaviour>().Select(_behaviour => _behaviour.Effect);
        public float BodyScalePerAmount => m_behaviours.OfType<GrowBodyBehaviour>().Sum(_behaviour => _behaviour.ScalePerAmount);

        private float FirstChangedValue => Mathf.Abs(m_behaviours.OfType<ModifyNumberBehaviour>().FirstOrDefault()?.Value ?? 1f);

        public bool LosesAmountAt(AmountLossTiming _timing)
        {
            return m_behaviours.OfType<LoseAmountBehaviour>().Any(_loss => _loss.Timing == _timing);
        }

        public int LimitAmount(int _total)
        {
            return m_usesAmount ? _total : 1;
        }

        public bool IsExpiredAt(int _total)
        {
            return m_usesAmount && (LosesAmount ? _total <= 0 : _total == 0);
        }

        public void AddTo(NumberModifiers _modifiers, ModifiedNumber _number, int _amount, bool _isAttack)
        {
            foreach (ModifyNumberBehaviour _change in m_behaviours.OfType<ModifyNumberBehaviour>())
                _change.AddTo(_modifiers, _number, _amount, _isAttack);
        }

        public string BuildDescription(int _amount)
        {
            return TooltipContent.FormatBody(m_description, _amount, FirstChangedValue, _amount * FirstChangedValue);
        }

        public string BuildGeneralDescription()
        {
            return TooltipContent.FormatBody(m_generalDescription, FirstChangedValue);
        }

        public static EffectConfig[] LoadAll()
        {
            return Resources.LoadAll<EffectConfig>(RESOURCES_FOLDER);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            foreach (ReactToEventBehaviour _reaction in Reactions)
                _reaction.ForgetActions();

            UnityEditor.EditorApplication.delayCall -= AccentWordLibrary.RefreshWords;
            UnityEditor.EditorApplication.delayCall += AccentWordLibrary.RefreshWords;
        }
#endif
    }
}
