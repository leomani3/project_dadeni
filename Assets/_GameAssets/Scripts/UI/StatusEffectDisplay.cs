using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatusEffectDisplay : MonoBehaviour
{
    [SerializeField, Required] private Image _icon;
    [SerializeField, Required] private TMP_Text _stacksLabel;
    [SerializeField, Range(0f, 1f)] private float _waitingOpacity = 0.4f;

    private bool _showsNumber;
    private float _opacity = 1f;

    public int CurrentStacks { get; set; }
    public int ShownStacks { get; private set; }

    public void Setup(Sprite icon, bool showsNumber, bool isWaiting)
    {
        _showsNumber = showsNumber;
        _opacity = isWaiting ? _waitingOpacity : 1f;
        _icon.sprite = icon;
        _icon.CrossFadeAlpha(_opacity, 0f, true);
    }

    public void ShowStacks(int stacks, Color color)
    {
        ShownStacks = stacks;
        _stacksLabel.text = _showsNumber ? stacks.ToString() : string.Empty;
        _stacksLabel.color = color;
        _stacksLabel.alpha = _opacity;
    }
}
