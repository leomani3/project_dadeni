using System;
using System.Collections.Generic;
using System.Globalization;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Grid;
using Deckbuilder.UI;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace Deckbuilder.Traps
{
    public class Trap : TooltipSource
    {
        [Serializable]
        private class Badge
        {
            public GameObject root;
            public SpriteRenderer icon;
            public TMP_Text label;
        }

        [SerializeField, Required] private Transform m_body;
        [SerializeField, Required] private Transform m_badgesRoot;
        [SerializeField, Required] private Transform m_leftJaw;
        [SerializeField, Required] private Transform m_rightJaw;
        [SerializeField] private Vector3 m_leftJawClosedRotation;
        [SerializeField] private Vector3 m_rightJawClosedRotation;
        [SerializeField] private Badge[] m_badges;
        [SerializeField, Min(0f)] private float m_badgeSpacing = 0.5f;
        [SerializeField] private CardBadgeIcons m_badgeIcons = new CardBadgeIcons();
        [SerializeField, Min(0f)] private float m_armDuration = 0.25f;
        [SerializeField, Min(0f)] private float m_springDuration = 0.1f;
        [SerializeField, Min(0f)] private float m_sprungStayDuration = 0.45f;
        [SerializeField, Min(0f)] private float m_vanishDuration = 0.2f;

        private readonly List<CardAction> m_badgeActions = new List<CardAction>();
        private readonly List<string> m_badgeFormats = new List<string>();
        private readonly List<int> m_shownAmounts = new List<int>();
        private IReadOnlyList<CardAction> m_actions;
        private CardTargets m_noTargets;
        private CellHighlightSource m_zoneHighlight;
        private IReadOnlyList<Trap> m_trapsInTooltip;

        public CardInstance Card { get; private set; }
        public Entity Owner { get; private set; }
        public GridCell Cell { get; private set; }
        public ZoneDefinition EffectZone { get; private set; }
        public CardResolution Resolution { get; private set; }
        public IReadOnlyList<CardAction> Actions => m_actions;
        public float SpringDuration => m_springDuration;
        public override bool IsDocked => true;

        public static bool BelongsToEnemies(Entity _owner)
        {
            _owner.TryGetModule(out EntityTeamModule _team);
            return _team.Team == Team.Enemy;
        }

        public bool IsTriggeredBy(Entity _unit)
        {
            return !BelongsToEnemies(Owner) || EntityCardAction.AreOpponents(Owner, _unit);
        }

        public void Arm(CardActionContext _context, IReadOnlyList<CardAction> _actions, List<GridCell> _coveredCells, CellHighlightSource _zoneHighlight)
        {
            Card = _context.Card;
            Owner = _context.Caster;
            Cell = _context.TargetCell;
            EffectZone = _context.EffectZone;
            Resolution = _context.Resolution.Copy();
            m_actions = _actions;
            m_noTargets = CardTargets.None(Owner);
            m_zoneHighlight = _zoneHighlight;
            m_zoneHighlight.Set(_coveredCells);

            ShowBadges();
            m_body.DOScale(Vector3.zero, m_armDuration).From().SetEase(Ease.OutBack).SetLink(gameObject);
        }

        public void Spring()
        {
            m_zoneHighlight.Release();
            m_badgesRoot.gameObject.SetActive(false);
            m_body.DOKill(true);

            DOTween.Sequence()
                .Join(m_leftJaw.DOLocalRotate(m_leftJawClosedRotation, m_springDuration).SetEase(Ease.InQuad))
                .Join(m_rightJaw.DOLocalRotate(m_rightJawClosedRotation, m_springDuration).SetEase(Ease.InQuad))
                .AppendInterval(m_sprungStayDuration)
                .Append(m_body.DOScale(Vector3.zero, m_vanishDuration).SetEase(Ease.InBack))
                .OnComplete(() => Destroy(gameObject))
                .SetLink(gameObject);
        }

        public void Disarm()
        {
            m_zoneHighlight.Release();
            Destroy(gameObject);
        }

        public void ShowTooltipsOf(IReadOnlyList<Trap> _traps)
        {
            m_trapsInTooltip = _traps;
            ShowTooltips();
        }

        public override void CollectTooltips(List<TooltipContent> _tooltips)
        {
            foreach (Trap _trap in m_trapsInTooltip)
                _tooltips.Add(_trap.BuildTooltip());

            AddMentionedWords(_tooltips);
        }

        private TooltipContent BuildTooltip()
        {
            return new TooltipContent(Card.ToString(), CardText.BuildTriggeredBody(string.Empty, m_actions, Owner));
        }

        public override Rect GetScreenRect()
        {
            return new Rect(CameraManager.Instance.MainCam.WorldToScreenPoint(transform.position), Vector2.zero);
        }

        private void LateUpdate()
        {
            for (int _i = 0; _i < m_badgeActions.Count; _i++)
                RefreshAmount(_i);
        }

        private void ShowBadges()
        {
            foreach (CardAction _action in m_actions)
            {
                if (m_badgeActions.Count == m_badges.Length)
                    break;

                if (!m_badgeIcons.TryGet(_action, out Sprite _icon, out string _amountFormat))
                    continue;

                m_badges[m_badgeActions.Count].icon.sprite = _icon;
                m_badgeActions.Add(_action);
                m_badgeFormats.Add(_amountFormat);
                m_shownAmounts.Add(int.MinValue);
            }

            for (int _i = 0; _i < m_badges.Length; _i++)
            {
                m_badges[_i].root.SetActive(_i < m_badgeActions.Count);
                m_badges[_i].root.transform.localPosition = Vector3.right * ((_i - (m_badgeActions.Count - 1) * 0.5f) * m_badgeSpacing);
            }
        }

        private void RefreshAmount(int _index)
        {
            CardAmountPreview? _preview = m_badgeActions[_index].PreviewFirstDescriptionValue(m_noTargets, false);
            int _amount = _preview.HasValue ? _preview.Value.CurrentAmount : Convert.ToInt32(m_badgeActions[_index].DescriptionValues[0]);

            if (m_shownAmounts[_index] == _amount)
                return;

            m_shownAmounts[_index] = _amount;
            m_badges[_index].label.text = string.Format(CultureInfo.InvariantCulture, m_badgeFormats[_index], _amount);
        }
    }
}
