using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Grid;
using UnityEngine;

namespace Deckbuilder.Cards
{
    [Serializable]
    public class CardBadgeIcons
    {
        [SerializeField] private Sprite m_damage;
        [SerializeField] private Sprite m_block;
        [SerializeField] private Sprite m_push;
        [SerializeField] private Sprite m_pull;

        public bool TryGet(CardAction _action, out Sprite _icon, out string _amountFormat)
        {
            _amountFormat = "{0}";

            switch (_action)
            {
                case DealDamageCardAction _damage when !_damage.TargetsCaster:
                    _icon = m_damage;
                    return true;

                case GainBlockCardAction:
                    _icon = m_block;
                    return true;

                case DisplaceCardAction _displacement when !_displacement.TargetsCaster:
                    _icon = _displacement.Kind == DisplacementKind.Push ? m_push : m_pull;
                    _amountFormat = _displacement.UntilBlocked ? string.Empty : "{0}";
                    return true;

                case ApplyEffectCardAction _effect:
                    _icon = _effect.Effect.Icon;
                    _amountFormat = _effect.UsesAmount ? "{0}" : string.Empty;
                    return true;

                case GainActionResourceCardAction _resource:
                    _icon = _resource.Resource.BadgeFace;
                    _amountFormat = "+{0}";
                    return true;

                default:
                    _icon = null;
                    return false;
            }
        }

        public static IEnumerable<CardAction> GetShownActions(IReadOnlyList<CardAction> _actions)
        {
            return _actions.SelectMany(_action => _action is PlaceTrapCardAction ? _action.NestedActions : new[] { _action });
        }
    }
}
