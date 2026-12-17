using Deckbuilder.UI;
using EPOOutline;
using Sirenix.OdinInspector;
using UnityEngine;

[RequireComponent(typeof(Outlinable))]
[RequireComponent(typeof(EntityStatusTooltip))]
public class EntityHoverModule : EntityModule
{
    [SerializeField, Required] private Outlinable m_outline;
    [SerializeField, Required] private EntityStatusTooltip m_statusTooltip;

    private void Reset()
    {
        m_outline = GetComponent<Outlinable>();
        m_statusTooltip = GetComponent<EntityStatusTooltip>();
    }

    protected override void OnInitialize()
    {
        base.OnInitialize();

        m_outline.enabled = false;
    }

    public void SetHovered(bool _isHovered, bool _showsTooltips)
    {
        m_outline.enabled = _isHovered;
        Owner.TryGetModule(out EntityHUDModule _hud);
        _hud.SetHovered(_isHovered);

        if (_isHovered && _showsTooltips)
            m_statusTooltip.ShowTooltips();
        else
            m_statusTooltip.HideTooltips();
    }
}
