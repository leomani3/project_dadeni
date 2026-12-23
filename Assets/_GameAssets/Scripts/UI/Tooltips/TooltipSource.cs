using System.Collections.Generic;
using Deckbuilder.Text;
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

        protected static void AddMentionedWords(List<TooltipContent> _tooltips)
        {
            List<TooltipContent> _words = new List<TooltipContent>();

            foreach (TooltipContent _tooltip in _tooltips)
                AccentWordLibrary.Instance.CollectTooltips(_tooltip.body, _words);

            foreach (TooltipContent _word in _words)
            {
                if (!_tooltips.Exists(_tooltip => _tooltip.title == _word.title))
                    _tooltips.Add(_word);
            }
        }

        protected virtual void OnDisable()
        {
            HideTooltips();
        }
    }
}
