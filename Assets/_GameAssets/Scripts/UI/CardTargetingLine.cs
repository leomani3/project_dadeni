using System;
using System.Collections.Generic;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Grid;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deckbuilder.UI
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class CardTargetingLine : MonoBehaviour
    {
        [Serializable]
        private struct ZoneShapeIcon
        {
            public GridShape shape;
            public Sprite full;
            public Sprite hollow;
        }

        [SerializeField, Required] private RectTransform _rectTransform;
        [SerializeField, Required] private CanvasGroup _canvasGroup;
        [SerializeField, Required] private CardInfoPlate _rangePlate;
        [SerializeField, Required] private CardInfoPlate _linearPlate;
        [SerializeField, Required] private CardInfoPlate _ignoresSightPlate;
        [SerializeField, Required] private CardInfoPlate _effectAreaPlate;
        [SerializeField, Required] private TMP_Text _rangeLabel;
        [SerializeField, Required] private Image _effectShapeImage;
        [SerializeField, Required] private TMP_Text _effectSizeLabel;
        [SerializeField] private ZoneShapeIcon[] _zoneShapeIcons;
        [SerializeField] private Color _rangeColor = Color.white;
        [SerializeField] private Color _changedRangeColor = new Color(0.36f, 0.9f, 0.36f);
        [SerializeField, Range(0f, 1f)] private float _unselectableAlpha = 0.35f;

        public float HeightAboveCard => gameObject.activeSelf ? _rectTransform.anchoredPosition.y + _rectTransform.rect.height * (1f - _rectTransform.pivot.y) : 0f;

        private CardInfoPlate[] Plates => new[] { _rangePlate, _linearPlate, _ignoresSightPlate, _effectAreaPlate };

        private void Reset()
        {
            _rectTransform = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        public void Show(CardInstance _card, bool _highlightUpgradeDifferences)
        {
            bool _hasRange = HasRange(_card);
            bool _hasEffectArea = HasEffectArea(_card);
            gameObject.SetActive(_hasRange || _hasEffectArea);

            ZoneDefinition _launchZone = _card.TargetZone;

            foreach (CardInfoPlate _plate in Plates)
                _plate.Hide();

            if (_hasRange)
            {
                _rangePlate.Show("Range", TargetingWording.GetRangeSentence(_launchZone.Shape, _launchZone.MinRange, _launchZone.MaxRange - 1, _card.RequiresLineOfSight));

                if (_launchZone.Shape == GridShape.Cross)
                    _linearPlate.Show("Linear", "Only targets cells in a straight line.");

                if (!_card.RequiresLineOfSight)
                    _ignoresSightPlate.Show("Ignores line of sight", "Can target a cell even when something stands in the way.");

                string _range = GetRange(_launchZone);
                bool _isChanged = _highlightUpgradeDifferences && _range != GetRange(_card.Rules.GetTargetZone(false));
                _rangeLabel.text = _range;
                _rangeLabel.color = _isChanged ? _changedRangeColor : _rangeColor;
            }

            if (_hasEffectArea)
            {
                _effectAreaPlate.Show("Area", TargetingWording.GetEffectSentence(_card.EffectZone.Shape, _card.EffectZone.MinRange, _card.EffectZone.MaxRange - 1));
                ZoneShapeIcon _icon = Array.Find(_zoneShapeIcons, _candidate => _candidate.shape == _card.EffectZone.Shape);
                _effectShapeImage.sprite = _card.EffectZone.MinRange > 0 ? _icon.hollow : _icon.full;
                _effectSizeLabel.text = (_card.EffectZone.MaxRange - 1).ToString();
            }
        }

        public void SetHoverable(bool _isHoverable)
        {
            foreach (CardInfoPlate _plate in Plates)
                _plate.SetHoverable(_isHoverable);
        }

        public void SetSelectable(bool _isSelectable)
        {
            _canvasGroup.alpha = _isSelectable ? 1f : _unselectableAlpha;
        }

        public bool TryGetHoveredTooltip(out TooltipContent _tooltip)
        {
            CardInfoPlate _hoveredPlate = Array.Find(Plates, _plate => _plate.IsHovered);
            _tooltip = _hoveredPlate != null ? _hoveredPlate.Tooltip : default;
            return _hoveredPlate != null;
        }

        private static string GetRange(ZoneDefinition _zone)
        {
            return TargetingWording.GetRange(_zone.MinRange, _zone.MaxRange - 1);
        }

        private static bool HasRange(CardInstance _card)
        {
            return CoversSeveralCells(_card.TargetZone);
        }

        private static bool HasEffectArea(CardInstance _card)
        {
            return CoversSeveralCells(_card.EffectZone) && UsesEffectZone(_card.Actions);
        }

        private static bool CoversSeveralCells(ZoneDefinition _zone)
        {
            return _zone.Shape != GridShape.Single && _zone.MaxRange > 1;
        }

        private static bool UsesEffectZone(IReadOnlyList<CardAction> _actions)
        {
            foreach (CardAction _action in _actions)
            {
                if (_action is EntityCardAction { Targets: CardActionTargets.EffectZone } || UsesEffectZone(_action.NestedActions))
                    return true;
            }

            return false;
        }
    }
}
