using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 앱 시작 스플래시, 플랫폼 부팅/로그인 대기, 타이틀 씬 백그라운드 선로딩 및 이리스 전환을 조율한다.
/// 무거운 작업은 전부 스플래시 정지 화면 뒤에서 끝낸 뒤 부드럽게 타이틀을 드러낸다.
/// </summary>
public class BootFlowController : MonoBehaviour
{
    private const float START_STABLE_CAP = 1f;
    /// <summary>팝업이 닫히는 페이드가 끝날 때까지 씬 활성화를 미루는 시간 (초)</summary>
    private const float PROMPT_CLOSE_SETTLE = 0.35f;

    [Header("References")]
    [SerializeField] private BootSplashView _view;

    [Header("Settings")]
    [SerializeField] private string _nextSceneName = "dev-title";
    [SerializeField, Range(1f, 30f), Tooltip("로그인 완료를 기다리는 최대 시간 (초, 팝업·일시정지 제외)")]
    private float _loginWaitCap = 8f;
    [SerializeField, Range(0f, 3f), Tooltip("대기 문구를 띄우기 전 지연 시간 (초)")]
    private float _statusDelay = 0.4f;
    [SerializeField, Range(1, 30), Tooltip("안정화 판단에 필요한 연속 프레임 수")]
    private int _stableFramesNeeded = 8;
    [SerializeField, Range(0.01f, 0.1f), Tooltip("안정 프레임으로 인정할 최대 델타 시간 (초)")]
    private float _stableFrameDelta = 1f / 45f;
    [SerializeField, Range(0.5f, 10f), Tooltip("프레임 안정화 최대 대기 시간 (초)")]
    private float _maxStableWait = 3f;

    private bool _isPaused;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        BootGate.IsScreenCovered = true;
        BootGate.PromptsBlocked = true;
        if (_view != null)
        {
            _view.PrepareHidden();
        }
    }

    private void Start()
    {
        StartCoroutine(RunRoutine());
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        _isPaused = pauseStatus;
    }

    private IEnumerator RunRoutine()
    {
        ThreadPriority originalPriority = Application.backgroundLoadingPriority;
        AsyncOperation load = null;

        // 어떤 단계에서 예외가 나도 플레이어가 스플래시 뒤에 영구히 갇히지 않도록 반드시 해제한다
        try
        {
            // 1) 앱 시작 직후 초기화 스파이크가 지난 뒤 스플래시 연출을 시작한다
            yield return WaitForStableFrames(START_STABLE_CAP);

            // 2) 타이틀 씬을 낮은 우선순위로 미리 올리며 스플래시를 동시에 재생한다
            Application.backgroundLoadingPriority = ThreadPriority.Low;
            load = SceneManager.LoadSceneAsync(_nextSceneName);
            if (load == null)
            {
                CustomDebug.LogError($"[BootFlowController] 씬 '{_nextSceneName}'을 로드할 수 없습니다. (Build Settings 등록 여부 확인)");
                yield break;
            }
            load.allowSceneActivation = false;

            if (_view != null)
            {
                // 중첩 코루틴으로 넘기면 안에서 난 예외가 이 finally에 닿지 않으므로 직접 진행시킨다
                IEnumerator splash = _view.PlaySplash();
                while (splash.MoveNext()) yield return splash.Current;
            }

            // 3) 스플래시 종료: 정지 화면 위에서 동의·업데이트·충돌 팝업을 허용하고 로딩 우선순위를 높인다
            BootGate.PromptsBlocked = false;
            Application.backgroundLoadingPriority = ThreadPriority.High;
            // 대기 중인 플랫폼 팝업/동의 모달이 Update에서 열릴 기회를 한 프레임 준다
            yield return null;

            // 4) 로그인·로딩 완료 및 열린 팝업이 없을 때까지 대기 (로그인 상한만 적용)
            float waitElapsed = 0f;
            bool loginTimedOut = false;
            float sincePrompt = PROMPT_CLOSE_SETTLE;

            while (true)
            {
                bool promptOpen = IsAnyPromptOpen();
                bool loadReady = load.progress >= 0.9f;
                bool settled = loginTimedOut || LandLinkerServices.BootSettled;

                if (promptOpen) sincePrompt = 0f;

                if (settled && loadReady && !promptOpen && sincePrompt >= PROMPT_CLOSE_SETTLE)
                {
                    break;
                }

                if (_view != null)
                {
                    _view.SetMarkHidden(promptOpen);
                    if (promptOpen)
                    {
                        _view.HideStatus();
                    }
                    else if (waitElapsed >= _statusDelay)
                    {
                        _view.ShowStatus();
                    }
                }

                yield return null;

                if (!promptOpen && !_isPaused)
                {
                    sincePrompt += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                    waitElapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                    if (waitElapsed >= _loginWaitCap)
                    {
                        loginTimedOut = true;
                    }
                }
            }

            // 5) 정지 화면 상태에서 팝업 차단·상태 숨김 후 타이틀 씬을 활성화하고 프레임이 안정될 때까지 대기
            BootGate.PromptsBlocked = true;
            if (_view != null)
            {
                _view.HideStatus();
                IEnumerator fade = _view.WaitForStatusFade();
                while (fade.MoveNext()) yield return fade.Current;
                _view.CoverEverything();
            }

            load.allowSceneActivation = true;
            while (!load.isDone)
            {
                yield return null;
            }

            LandLinkerServices.SyncPendingProgress();
            yield return WaitForStableFrames(_maxStableWait);

            // 6) 이리스가 열리기 시작할 때 화면 덮임 플래그를 내려 타이틀 UI 등장과 맞춘다
            if (_view != null)
            {
                IEnumerator reveal = _view.PlayReveal(() => BootGate.IsScreenCovered = false);
                while (reveal.MoveNext()) yield return reveal.Current;
            }
        }
        finally
        {
            BootGate.IsScreenCovered = false;
            BootGate.PromptsBlocked = false;
            Application.backgroundLoadingPriority = originalPriority;
            // 중간에 실패해도 미리 로드한 씬은 반드시 활성화한다 (빈 부팅 씬에 갇히지 않도록)
            if (load != null) load.allowSceneActivation = true;
            if (this != null && gameObject != null)
            {
                Destroy(gameObject);
            }
        }
    }

    private IEnumerator WaitForStableFrames(float maxWait)
    {
        int stableFrames = 0;
        float waited = 0f;
        while (stableFrames < _stableFramesNeeded && waited < maxWait)
        {
            yield return null;
            float dt = Time.unscaledDeltaTime;
            waited += dt;
            stableFrames = dt < _stableFrameDelta ? stableFrames + 1 : 0;
        }
    }

    private static bool IsAnyPromptOpen()
    {
        if (LandLinkerServices.ConsentPromptPending)
        {
            return true;
        }
        if (GlobalUICanvasView.HasInstance)
        {
            GlobalUICanvasView ui = GlobalUICanvasView.Instance;
            if (ui.IsPopupShown())
            {
                return true;
            }
            if (ui.SupportModal != null && ui.SupportModal.IsShown)
            {
                return true;
            }
        }
        return false;
    }
}
