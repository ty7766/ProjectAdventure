using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UI_ConsentModalView : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private TMPro.TMP_Text _note;
    [SerializeField, Tooltip("광고 안내 문구. 동의 항목이 아니며 광고가 있는 플랫폼에서만 보인다.")] private GameObject _adNotice;
    [SerializeField] private CanvasGroup _root;
    [SerializeField] private Button _acceptButton;
    [SerializeField] private Button _declineButton;
    [SerializeField] private Button _policyButton;
    [Header("문구")]
    [SerializeField, TextArea] private string _noteRequired = "동의해야 게임을 플레이할 수 있습니다. 계정과 기록은 설정의 계정 탭에서 언제든 삭제할 수 있습니다.";
    [SerializeField, TextArea] private string _noteOptional = "동의하지 않아도 오프라인으로 플레이할 수 있습니다. 설정의 계정 탭에서 언제든 바꿀 수 있습니다.";

    private Tween _fade;
    private Action _accept;
    private Action _decline;

    public bool IsShown { get; private set; }

    private void Awake()
    {
        _acceptButton.onClick.AddListener(Accept);
        _declineButton.onClick.AddListener(Decline);
        _policyButton.onClick.AddListener(LandLinkerServices.OpenPrivacyPolicy);
    }

    public void Show(Action onAccept, Action onDecline, bool showAdNotice, bool consentRequired)
    {
        if (_note != null) _note.text = consentRequired ? _noteRequired : _noteOptional;
        if (_adNotice != null) _adNotice.SetActive(showAdNotice);
        gameObject.SetActive(true);
        _accept = onAccept;
        _decline = onDecline;
        IsShown = true;
        _root.blocksRaycasts = true;
        _root.interactable = true;
        _fade?.Kill();
        _fade = _root.DOFade(1f, 0.196f).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    public void Hide()
    {
        IsShown = false;
        _root.blocksRaycasts = false;
        _root.interactable = false;
        _fade?.Kill();
        _fade = _root.DOFade(0f, 0.18f).SetEase(Ease.InQuad).SetUpdate(true).OnComplete(() => gameObject.SetActive(false));
    }

    private void Accept()
    {
        Hide();
        _accept?.Invoke();
    }

    private void Decline()
    {
        Hide();
        _decline?.Invoke();
    }

    private void OnDestroy()
    {
        _fade?.Kill();
    }
}
