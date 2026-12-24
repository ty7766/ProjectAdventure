using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UI.ProceduralImage;

/// <summary>
/// 부팅 스플래시 화면의 연출과 상태 표시를 담당하는 뷰.
/// 모든 연출은 언스케일드 시간으로 동작하며, 스플래시 애니메이션은 프레임 스파이크 시 건너뛰지 않고 감속한다.
/// </summary>
public class BootSplashView : MonoBehaviour
{
    private const float MARK_ANTICIPATE_SCALE = 1.05f;
    private const float MARK_EXIT_SCALE = 0.82f;

    //--- References ---//
    [Header("References")]
    [SerializeField] private Canvas _canvas;
    [SerializeField] private RectTransform _canvasRect;
    [SerializeField] private CanvasGroup _rootGroup;
    [SerializeField, Tooltip("열리기 전 화면을 덮는 불투명 배경")] private Image _backdrop;
    [SerializeField, Tooltip("앞쪽 종이색 이리스 (테두리 두께로 구멍 크기를 제어)")] private ProceduralImage _paperIris;
    [SerializeField, Tooltip("_paperIris 아래에 깔리는 강조색 띠 이리스")] private ProceduralImage _bandIris;
    [SerializeField] private Animator _animator;
    [SerializeField] private RectTransform _mark;
    [SerializeField] private CanvasGroup _markGroup;
    [SerializeField] private CanvasGroup _statusGroup;
    [SerializeField] private TextMeshProUGUI _statusDots;

    //--- Settings ---//
    [Header("Sorting")]
    [SerializeField, Tooltip("씬을 활성화하고 걷어내는 동안의 정렬 순서 (타이틀·팝업보다 위). 그 전에는 프리팹 값이라 동의·업데이트 팝업이 위에 보인다")] private int _coverSortingOrder = 900;

    [Header("Splash Animation")]
    [SerializeField, Tooltip("재생할 스플래시 Animator 상태 이름")] private string _splashStateName = "Splash";
    [SerializeField, Range(0.5f, 10f), Tooltip("스플래시 애니메이션 길이 (초)")] private float _splashDuration = 2.45f;
    [SerializeField, Range(0.01f, 0.2f), Tooltip("프레임당 애니메이션 최대 진행 시간 (초)")] private float _maxAnimStep = 1f / 30f;

    [Header("Status")]
    [SerializeField, Range(0.05f, 1f), Tooltip("상태 문구 페이드 시간 (초)")] private float _statusFadeDuration = 0.25f;

    [Header("Reveal")]
    [SerializeField, Range(0.05f, 1f), Tooltip("마크가 살짝 커지는 선행 동작 시간 (초)")] private float _markAnticipateDuration = 0.14f;
    [SerializeField, Range(0.05f, 1f), Tooltip("마크가 축소되며 사라지는 시간 (초)")] private float _markExitDuration = 0.24f;
    [SerializeField, Range(0f, 1f), Tooltip("마크 퇴장 시작 후 이리스가 열리기 시작하는 시점 (초)")] private float _irisStartDelay = 0.26f;
    [SerializeField, Range(0.1f, 2f), Tooltip("이리스 구멍이 화면 끝까지 열리는 시간 (초)")] private float _irisOpenDuration = 0.75f;
    [SerializeField, Range(0f, 0.5f), Tooltip("강조색 띠 이리스가 뒤따르는 지연 시간 (초)")] private float _bandLag = 0.09f;

    //--- Fields ---//
    private bool _statusVisible;
    private bool _markHidden;
    private Tween _markTween;
    private Tween _statusTween;
    private Tween _dotsTween;
    private Sequence _revealSequence;

    //--- Unity Methods ---//
    private void OnDestroy()
    {
        _dotsTween?.Kill();
        _statusTween?.Kill();
        _markTween?.Kill();
        _revealSequence?.Kill();
        if (_statusGroup != null) _statusGroup.DOKill();
        if (_mark != null) _mark.DOKill();
        if (_markGroup != null) _markGroup.DOKill();
    }

    //--- Public Methods ---//
    /// <summary>
    /// 타이틀을 가린 초기 상태를 준비한다. 첫 프레임을 고정하고 상태·이리스를 숨긴다.
    /// </summary>
    public void PrepareHidden()
    {
        _statusVisible = false;
        _dotsTween?.Kill();
        _dotsTween = null;
        _statusTween?.Kill();
        _statusTween = null;

        if (_rootGroup != null)
        {
            _rootGroup.alpha = 1f;
            _rootGroup.blocksRaycasts = true;
        }
        if (_backdrop != null)
        {
            _backdrop.enabled = true;
        }
        if (_paperIris != null)
        {
            _paperIris.enabled = false;
        }
        if (_bandIris != null)
        {
            _bandIris.enabled = false;
        }
        if (_statusGroup != null)
        {
            _statusGroup.DOKill();
            _statusGroup.alpha = 0f;
        }
        if (_animator != null)
        {
            _animator.enabled = true;
            _animator.speed = 0f;
            _animator.Play(Animator.StringToHash(_splashStateName), 0, 0f);
            _animator.Update(0f);
        }
    }

    /// <summary>
    /// 자체 시계(언스케일드, 프레임당 최대 _maxAnimStep)로 스플래시 클립을 끝 포즈까지 재생한다.
    /// </summary>
    public IEnumerator PlaySplash()
    {
        if (_animator == null)
        {
            yield break;
        }

        // 1.0f에 닿으면 루프/래핑될 수 있으므로 직전 값에서 멈춘다
        const float maxNormalized = 0.9999f;
        int stateHash = Animator.StringToHash(_splashStateName);
        _animator.enabled = true;
        _animator.speed = 0f;
        _animator.Play(stateHash, 0, 0f);
        _animator.Update(0f);

        float duration = Mathf.Max(0.01f, _splashDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, _maxAnimStep);
            float normalized = Mathf.Min(elapsed / duration, maxNormalized);
            _animator.Play(stateHash, 0, normalized);
            _animator.Update(0f);
        }

        _animator.Play(stateHash, 0, maxNormalized);
        _animator.Update(0f);
    }

    /// <summary>팝업이 열려 있는 동안 마크를 숨긴다. (반투명한 팝업 카드 뒤로 로고가 비치지 않도록)</summary>
    public void SetMarkHidden(bool hidden)
    {
        if (_markHidden == hidden)
        {
            return;
        }
        _markHidden = hidden;
        _markTween?.Kill();
        _markTween = _markGroup.DOFade(hidden ? 0f : 1f, _statusFadeDuration).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    /// <summary>새 씬의 UI와 팝업까지 모두 가리도록 맨 위로 올린다.</summary>
    public void CoverEverything()
    {
        _canvas.sortingOrder = _coverSortingOrder;
    }

    public void ShowStatus()
    {
        if (_statusVisible)
        {
            return;
        }
        _statusVisible = true;

        if (_statusGroup != null)
        {
            _statusTween?.Kill();
            _statusTween = _statusGroup.DOFade(1f, _statusFadeDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        }
        if (_statusDots != null)
        {
            _dotsTween?.Kill();
            _statusDots.alpha = 0.25f;
            _dotsTween = _statusDots.DOFade(0.9f, 0.5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }
    }

    public void HideStatus()
    {
        if (!_statusVisible)
        {
            return;
        }
        _statusVisible = false;

        if (_statusGroup != null)
        {
            _statusTween?.Kill();
            _statusTween = _statusGroup.DOFade(0f, _statusFadeDuration).SetEase(Ease.InQuad).SetUpdate(true)
                .OnComplete(() => _dotsTween?.Kill());
        }
        else
        {
            _dotsTween?.Kill();
        }
    }

    public IEnumerator WaitForStatusFade()
    {
        while (_statusTween != null && _statusTween.IsActive() && _statusTween.IsPlaying())
        {
            yield return null;
        }
    }

    /// <summary>
    /// 마크를 걷어내고 두 겹의 원형 이리스를 열어 타이틀 화면을 드러낸다.
    /// </summary>
    public IEnumerator PlayReveal(Action onOpening)
    {
        // DOTween이 마크의 스케일·알파를 제어하는 동안 Animator가 덮어쓰지 않도록 끈다
        if (_animator != null)
        {
            _animator.enabled = false;
        }

        float fullRadius = ComputeFullRadius();
        PrepareIris(_paperIris, fullRadius);
        PrepareIris(_bandIris, fullRadius);

        float paperRadius = 0f;
        float bandRadius = 0f;
        bool swapped = false;

        void SwapToIrises()
        {
            if (swapped)
            {
                return;
            }
            swapped = true;
            _paperIris.enabled = true;
            _bandIris.enabled = true;
            if (_backdrop != null)
            {
                _backdrop.enabled = false;
            }
            try
            {
                onOpening?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        _revealSequence?.Kill();
        if (_mark != null) _mark.DOKill();
        if (_markGroup != null) _markGroup.DOKill();

        Sequence seq = DOTween.Sequence().SetUpdate(true);
        if (_mark != null)
        {
            seq.Append(_mark.DOScale(MARK_ANTICIPATE_SCALE, _markAnticipateDuration).SetEase(Ease.OutQuad));
            seq.Append(_mark.DOScale(MARK_EXIT_SCALE, _markExitDuration).SetEase(Ease.InCubic));
            if (_markGroup != null)
            {
                seq.Join(_markGroup.DOFade(0f, _markExitDuration).SetEase(Ease.InCubic));
            }
        }
        else if (_markGroup != null)
        {
            seq.AppendInterval(_markAnticipateDuration);
            seq.Append(_markGroup.DOFade(0f, _markExitDuration).SetEase(Ease.InCubic));
        }

        // 마크가 거의 사라질 때 배경을 원판 두 개로 깜빡임 없이 교체하고, 강조색 띠가 조금 뒤따라 열린다
        seq.InsertCallback(_irisStartDelay, SwapToIrises);
        seq.Insert(_irisStartDelay,
            DOTween.To(() => paperRadius, value => { paperRadius = value; SetHoleRadius(_paperIris, value); }, fullRadius, _irisOpenDuration)
                .SetEase(Ease.InOutCubic));
        seq.Insert(_irisStartDelay + _bandLag,
            DOTween.To(() => bandRadius, value => { bandRadius = value; SetHoleRadius(_bandIris, value); }, fullRadius, _irisOpenDuration)
                .SetEase(Ease.InOutCubic));

        _revealSequence = seq;
        yield return seq.WaitForCompletion();
        _revealSequence = null;
    }

    //--- Private Methods ---//
    private float ComputeFullRadius()
    {
        Rect canvas = _canvasRect.rect;
        float fullRadius = 0f;
        foreach (var corner in new[] { canvas.min, canvas.max, new Vector2(canvas.xMin, canvas.yMax), new Vector2(canvas.xMax, canvas.yMin) })
        {
            fullRadius = Mathf.Max(fullRadius, Vector2.Distance(Vector2.zero, corner));
        }
        return fullRadius + 8f;
    }

    private static void PrepareIris(ProceduralImage iris, float fullRadius)
    {
        // 바깥 원은 구멍이 가장 클 때도 화면 모서리를 덮어야 한다
        float outerRadius = fullRadius + 8f;
        RectTransform irisRect = iris.rectTransform;
        irisRect.anchoredPosition = Vector2.zero;
        irisRect.sizeDelta = Vector2.one * outerRadius * 2f;
        SetHoleRadius(iris, 0f);
    }

    private static void SetHoleRadius(ProceduralImage iris, float radius)
    {
        float outerRadius = iris.rectTransform.sizeDelta.x * 0.5f;
        // ProceduralImage는 테두리 0을 '꽉 찬 도형'으로 그리므로, 구멍이 사라지면 0으로 두어 원판이 되게 한다
        iris.BorderWidth = radius <= 0.5f ? 0f : Mathf.Clamp(outerRadius - radius, 0f, outerRadius);
    }
}
