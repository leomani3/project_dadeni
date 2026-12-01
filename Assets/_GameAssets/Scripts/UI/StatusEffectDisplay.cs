using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatusEffectDisplay : MonoBehaviour
{
    [SerializeField, Required] private Image _icon;
    [SerializeField, Required] private TMP_Text _stacksLabel;

    public int CurrentStacks { get; set; }
    public int ShownStacks { get; private set; }

    public void Setup(Sprite icon)
    {
        _icon.sprite = icon;
    }

    public void ShowCopies(int copies)
    {
        _stacksLabel.text = copies > 1 ? copies.ToString() : string.Empty;
    }

    public void ShowStacks(int stacks, Color color)
    {
        ShownStacks = stacks;
        _stacksLabel.text = stacks.ToString();
        _stacksLabel.color = color;
    }
}
