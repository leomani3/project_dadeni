using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.UI
{
    public abstract class TooltipSource : MonoBehaviour
    {
        private TooltipCanvas m_tooltipCanvas;

        public abstract void CollectTooltips(List<TooltipContent> _tooltips);
        public abstract Rect GetScreenRect();
        public virtual bool IsDocked => false;

        public void ShowTooltips()
        {
            m_tooltipCanvas = UIManager.Instance.GetCanvas<TooltipCanvas>();
            m_tooltipCanvas.Show(this);
        }

        public void HideTooltips()
        {
            if (m_tooltipCanvas != null)
                m_tooltipCanvas.Hide(this);

            m_tooltipCanvas = null;
        }

        protected virtual void OnDisable()
        {
            HideTooltips();
        }
    }
}
