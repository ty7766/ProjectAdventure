using System;
using UnityEngine;

/// <summary>
/// 게임 코드가 부르는 코리게임즈 플랫폼 기능(클라우드 세이브, 구글 계정, 고객 문의, 계정 삭제, 법적 문서, 전면 광고, 분석)의 단일 입구.
/// Android와 Windows Standalone(STOVE)에서 SDK에 연결하며, 광고는 Android에서만 사용한다.
/// </summary>
public static class LandLinkerServices
{
    public const string PrivacyPolicyUrl = "https://games.codingbot.kr/land-linker/privacy/";
    public const string TermsOfServiceUrl = "https://games.codingbot.kr/land-linker/terms/";
    public const string AccountDeletionWebUrl = "https://games.codingbot.kr/land-linker/privacy/#delete-account";
    /// <summary>온라인/구글 계정 상태가 바뀌었을 때 (옵션 UI 갱신용)</summary>
    public static event Action StateChanged;
    public static event Action ConsentPromptRequested;
    public static event Action<PlatformNotice> Notice;
    public static event Action<ConflictInfo> ConflictChoiceRequested;

    public static bool ConsentPromptPending { get; private set; }

    public static bool BootSettled
    {
        get
        {
            if (ConsentPromptPending)
            {
                return false;
            }
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.BootSettled;
#else
            return true;
#endif
        }
    }

    public static void SyncPendingProgress()
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        LlCloudSave.SyncPending();
#endif
    }

    public static bool AccountFeaturesAvailable
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>동의 창에서 광고 안내 문구를 표시할지 여부.</summary>
    public static bool AdsAvailable
    {
        get
        {
#if UNITY_ANDROID
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>개인정보 처리에 동의해야만 게임을 플레이할 수 있는 플랫폼인지 여부. PC판은 동의 없이 오프라인으로 플레이할 수 있다.</summary>
    public static bool ConsentRequired
    {
        get
        {
#if UNITY_ANDROID
            return true;
#else
            return false;
#endif
        }
    }

    public static bool CanCancelGoogleSignIn
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.CanCancelGoogleSignIn;
#else
            return false;
#endif
        }
    }

    public static void CancelGoogleSignIn()
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.CancelGoogleSignIn();
#endif
    }

    public static void OpenStoreForUpdate()
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        Kory.Platform.KoryUpdateGate.OpenStore();
#endif
    }

    public static ConsentState Consent
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.Consent;
#else
            return ConsentState.Unknown;
#endif
        }
    }

    public static void RequestConsentPrompt()
    {
        ConsentPromptPending = true;
        ConsentPromptRequested?.Invoke();
    }

    public static void GrantConsent()
    {
        ConsentPromptPending = false;
#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.GrantConsentAndBoot();
#endif
    }

    public static void DeclineConsent()
    {
        ConsentPromptPending = false;
#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.DeclineConsent();
#endif
    }

    public static string ShortAccountNumber
    {
        get
        {
            string id = PlayerId;
            return string.IsNullOrEmpty(id) ? "" : "#" + id.Substring(Math.Max(0, id.Length - 4)).ToUpperInvariant();
        }
    }

    public static void CopyAccountNumberToClipboard() => GUIUtility.systemCopyBuffer = PlayerId;

    public static void ResolveConflict(bool chooseGoogle)
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.ResolveConflict(chooseGoogle);
#endif
    }

    internal static void RaiseNotice(PlatformNotice notice) => Notice?.Invoke(notice);

    internal static void RaiseConflict(ConflictInfo info) => ConflictChoiceRequested?.Invoke(info);
    public static bool IsEnabled
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.IsRunning;
#else
            return false;
#endif
        }
    }

    public static bool CanOptInOnThisPlatform
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.CanOptIn;
#else
            return false;
#endif
        }
    }

    public static void RequestConsentAndEnable()
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        RequestConsentPrompt();
#endif
    }

    public static bool IsOnline
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.IsRunning && Kory.Platform.KorySession.Online;
#else
            return false;
#endif
        }
    }

    public static string PlayerId
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.PlayerId ?? "";
#else
            return "";
#endif
        }
    }

    public static bool GoogleAvailable
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.IsRunning && Kory.Platform.KoryGoogleAccount.Instance != null && Kory.Platform.KoryGoogleAccount.Instance.Available;
#else
            return false;
#endif
        }
    }

    public static bool GoogleSignedIn
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return GoogleAvailable && Kory.Platform.KoryGoogleAccount.Instance.SignedIn;
#else
            return false;
#endif
        }
    }

    public static bool GoogleLinked
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.GoogleLinked;
#else
            return false;
#endif
        }
    }

    public static string GoogleDisplayName
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return GoogleSignedIn ? Kory.Platform.KoryGoogleAccount.Instance.DisplayName : "";
#else
            return "";
#endif
        }
    }

    public static bool PrivacyOptionsRequired
    {
        get
        {
#if UNITY_ANDROID || UNITY_STANDALONE
            return LlPlatform.PrivacyOptionsRequired;
#else
            return false;
#endif
        }
    }

    /// <summary>구글 계정 로그인(연동). 결과 문구는 게임이 보여준다. (null = 성공)</summary>
    public static void SignInGoogle(Action<string> done)
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.SignInGoogle(done);
#else
        done?.Invoke("unavailable");
#endif
    }

    /// <summary>서버 및 기기 계정 데이터 영구 삭제 (Google Play 계정 삭제 정책 준수)</summary>
    public static void DeleteAccount(Action<bool, string> done)
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.DeleteAccount(done);
#else
        done?.Invoke(false, "unavailable");
#endif
    }

    /// <summary>인게임 고객 문의 제출 (POST /v1/support/tickets)</summary>
    public static void SubmitSupportTicket(string category, string body, string email, Action<SupportTicketResult> done)
    {
        var validation = SupportTicketValidation.Validate(body, email);
        if (validation != SupportError.None)
        {
            done?.Invoke(new SupportTicketResult { Error = validation });
            return;
        }

#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.SubmitSupportTicket(category, body, email, (ok, reference, url, error) =>
            done?.Invoke(new SupportTicketResult { Ok = ok, Reference = reference, ThreadUrl = url,
                Error = ok ? SupportError.None : error == "rate_limited" ? SupportError.RateLimited :
                    error == "invalid_request" ? SupportError.TooShort : SupportError.Failed }));
#else
        done?.Invoke(new SupportTicketResult { Error = SupportError.Failed });
#endif
    }

    public static void ShowPrivacyOptions(Action done)
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.ShowPrivacyOptions(done);
#else
        done?.Invoke();
#endif
    }

    public static void OpenPrivacyPolicy() => Application.OpenURL(PrivacyPolicyUrl);

    public static void OpenTermsOfService() => Application.OpenURL(TermsOfServiceUrl);
    /// <summary>스테이지 시작 (분석)</summary>
    public static void StageStarted(int stage)
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        LlPlatform.Track("stage_start", ("stage", stage));
#endif
    }

    /// <summary>한 판이 끝났을 때 (클리어/실패). 분석 기록 + 전면 광고 판정.</summary>
    public static void RunEnded(int stage, bool cleared, int stars, float seconds)
    {
#if UNITY_ANDROID || UNITY_STANDALONE
        if (cleared)
        {
            LlPlatform.Track("stage_clear", ("stage", stage), ("stars", stars), ("seconds", (int)seconds));
        }
        else
        {
            LlPlatform.Track("stage_fail", ("stage", stage), ("seconds", (int)seconds));
        }
#endif
#if UNITY_ANDROID
        LlInterstitialAds.OnRunEnded(stage, seconds);
#endif
    }

    /// <summary>
    /// 결과 화면 등에서 다음 행동(다시하기/다음 스테이지/타이틀)으로 넘어가기 직전에 부른다.
    /// 판정된 전면 광고가 있으면 광고를 보여준 뒤, 없으면 즉시 proceed를 호출한다.
    /// </summary>
    public static void BeforeLeavingRun(Action proceed)
    {
#if UNITY_ANDROID
        LlInterstitialAds.ShowPendingThen(proceed);
#else
        proceed?.Invoke();
#endif
    }

    internal static void RaiseStateChanged() => StateChanged?.Invoke();
}
