using System.Collections.Generic;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards.Actions;
using UnityEngine;

namespace Deckbuilder.Cards
{
    [CreateAssetMenu(fileName = "NewCard", menuName = "Deckbuilder/Card Config")]
    public class CardConfig : PlayableConfig
    {
        [SerializeField] private string m_id;
        [SerializeField] private string m_title;
        [SerializeField] private CardType m_type;
        [SerializeField] private CardRarity m_rarity;
        [SerializeField] private Sprite m_illustration;
        [SerializeField] private Texture2D m_illustrationOutline;
        [SerializeField] private Vector2 m_illustrationPosition = new Vector2(0f, -105f);
        [SerializeField, Min(1f)] private float m_illustrationHeight = 200f;
        [SerializeField] private bool m_illustrationCoversLowerFrame;
        [SerializeField] private CastStyle m_castStyle;
        [SerializeField, Tooltip("The card can never be played and shows no cost.")] private bool m_isUnplayable;

        [SerializeField, Min(0)] private int m_cost;
        [SerializeField] private ActionResourceConfig m_costResource;
        [SerializeField] private bool m_exhausts;
        [SerializeField] private ZoneDefinition m_targetZone;
        [SerializeField] private bool m_requiresLineOfSight;
        [SerializeField] private ZoneDefinition m_effectZone;
        [SerializeReference] private List<CardAction> m_actions = new();

        [SerializeField, Min(0)] private int m_costUpgraded;
        [SerializeField] private ActionResourceConfig m_costResourceUpgraded;
        [SerializeField] private bool m_exhaustsUpgraded;
        [SerializeField] private ZoneDefinition m_targetZoneUpgraded;
        [SerializeField] private bool m_requiresLineOfSightUpgraded;
        [SerializeField] private ZoneDefinition m_effectZoneUpgraded;
        [SerializeReference] private List<CardAction> m_actionsUpgraded = new();

        public string Id => m_id;
        public override string Title => m_title;
        public override CardType Type => m_type;
        public override bool IsPower => m_type == CardType.Power;
        public override bool IsUnplayable => m_isUnplayable;
        public CardRarity Rarity => m_rarity;
        public Sprite Illustration => m_illustration;
        public Texture2D IllustrationOutline => m_illustrationOutline;
        public Vector2 IllustrationPosition => m_illustrationPosition;
        public float IllustrationHeight => m_illustrationHeight;
        public bool IllustrationCoversLowerFrame => m_illustrationCoversLowerFrame;
        public override CastStyle CastStyle => m_castStyle;

        public override int GetCost(bool _upgraded)
        {
            return _upgraded ? m_costUpgraded : m_cost;
        }

        public override ActionResourceConfig GetCostResource(bool _upgraded)
        {
            return _upgraded ? m_costResourceUpgraded : m_costResource;
        }

        public override bool GetExhausts(bool _upgraded)
        {
            return IsPower || (_upgraded ? m_exhaustsUpgraded : m_exhausts);
        }

        public override ZoneDefinition GetTargetZone(bool _upgraded)
        {
            if (IsPower)
                return ZoneDefinition.Self;

            return _upgraded ? m_targetZoneUpgraded : m_targetZone;
        }

        public override bool GetRequiresLineOfSight(bool _upgraded)
        {
            return !IsPower && (_upgraded ? m_requiresLineOfSightUpgraded : m_requiresLineOfSight);
        }

        public override ZoneDefinition GetEffectZone(bool _upgraded)
        {
            return _upgraded ? m_effectZoneUpgraded : m_effectZone;
        }

        public override IReadOnlyList<CardAction> GetActions(bool _upgraded)
        {
            return _upgraded ? m_actionsUpgraded : m_actions;
        }
    }
}
