using Deckbuilder.Text;
using DG.Tweening;
using Lean.Pool;
using MyBox;
using TMPro;
using UnityEngine;

public class FloatingText : MonoBehaviour, IPoolable
{
    [SerializeField] private TMP_Text _text;
    [SerializeField] private AccentText _accentText;
    [SerializeField] private StyledText _styledText;
    [SerializeField] private RectTransform _motionRoot;

    private Sequence _sequence;
    private Vector3 _worldAnchor;
    private bool _followsWorldAnchor;

    private void Reset()
    {
        _text = GetComponentInChildren<TMP_Text>();
        _accentText = GetComponentInChildren<AccentText>();
        _styledText = GetComponentInChildren<StyledText>();
    }

    private void LateUpdate()
    {
        if (_followsWorldAnchor)
            MoveToScreenPosition(CameraManager.Instance.MainCam.WorldToScreenPoint(_worldAnchor));
    }

    public void PlayAtWorldPosition(Vector3 worldPosition, string message, FloatingTextConfig config, Color color, float stackOffset, bool showIcons)
    {
        _worldAnchor = worldPosition;
        _followsWorldAnchor = true;
        MoveToScreenPosition(CameraManager.Instance.MainCam.WorldToScreenPoint(worldPosition));
        Play(message, config, color, stackOffset, showIcons);
    }

    public void PlayAtScreenPosition(Vector3 screenPosition, string message, FloatingTextConfig config, bool showIcons)
    {
        _followsWorldAnchor = false;
        MoveToScreenPosition(screenPosition);
        Play(message, config, config.color, 0f, showIcons);
    }

    public void OnSpawn()
    {
    }

    public void OnDespawn()
    {
        _sequence?.Kill();
        _followsWorldAnchor = false;
    }

    private void MoveToScreenPosition(Vector3 screenPosition)
    {
        transform.position = new Vector3(screenPosition.x, screenPosition.y, 0f);
    }

    private void Play(string message, FloatingTextConfig config, Color color, float stackOffset, bool showIcons)
    {
        _sequence?.Kill();

        _accentText.SetText(message, showIcons);
        _styledText.SetCategory(config.textCategory);
        _text.color = color.WithAlphaSetTo(config.enableFadeIn ? 0f : color.a);

        _motionRoot.anchoredPosition = new Vector2(0f, stackOffset);
        _motionRoot.localScale = config.enableScaleIn ? Vector3.zero : Vector3.one;

        float riseDuration = config.spawnDuration + config.stayDuration;
        float xOffset = config.randomXMovement ? Random.Range(config.minMaxXOffset.x, config.minMaxXOffset.y) : 0f;

        _sequence = DOTween.Sequence();
        _sequence.Insert(0f, _motionRoot.DOAnchorPos(new Vector2(xOffset, stackOffset + config.YOffset), riseDuration));
        _sequence.Insert(0f, _text.DOFade(color.a, config.spawnDuration));

        if (config.enableScaleIn)
            _sequence.Insert(0f, _motionRoot.DOScale(1f, config.spawnDuration).SetEase(config.scaleInEase));

        if (config.enableFadeOut)
            _sequence.Insert(riseDuration, _text.DOFade(0f, config.despawnDuration));

        if (config.enableScaleOut)
            _sequence.Insert(riseDuration, _motionRoot.DOScale(0f, config.despawnDuration));

        _sequence.OnComplete(() => LeanPool.Despawn(this));
    }
}
