using System;
using Firebase.Auth;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;

namespace FullCount
{
    public sealed partial class TitleMenuController
    {
        [SerializeField] GameObject accountPanel;
        [SerializeField] InputField accountEmail, accountCode;
        [SerializeField] Text accountStatus;
        [SerializeField] Button primary, secondary, guest, otpTimer, closeAccount, cancelEmail;
        [SerializeField] Button googleLogin, appleLogin, emailLogin;
        [SerializeField] GameObject loginShade, tutorialShortcut;
        [SerializeField] Text loginTitle;
        bool emailPage, restoreTutorial;
        string otpId, otpAddress;
        double expiresAt, resendAt;

        [Serializable] sealed class OtpMessage
        {
            public string email, id, code, token, error, stage;
        }

        void ClearOtp()
        {
            otpId = otpAddress = null;
            expiresAt = 0;
            accountCode.text = "";
        }

        void UpdateOtp()
        {
            if (!emailPage || !accountPanel || !accountPanel.activeInHierarchy) return;
            double now = Time.realtimeSinceStartupAsDouble;
            int left = Math.Max(0, (int)Math.Ceiling(expiresAt - now));
            int wait = Math.Max(0, (int)Math.Ceiling(resendAt - now));
            bool issued = otpId != null;
            if (!busy && issued && left == 0 && expiresAt > 0)
            {
                expiresAt = 0;
                accountCode.text = "";
                accountStatus.text = "인증번호가 만료됐어요. 다시 발송해 주세요.";
            }
            cancelEmail.interactable = !busy;
            accountCode.interactable = !busy && left > 0;
            primary.interactable = !busy && left > 0 && accountCode.text.Length == 6;
            secondary.interactable = !busy && wait == 0;
            secondary.GetComponentInChildren<Text>(true).text = wait > 0 ? $"재발송 ({wait}초)" :
                issued ? "인증번호 재발송" : "인증번호 발송";
            otpTimer.GetComponentInChildren<Text>(true).text = !issued ? "유효 시간 5분" :
                left == 0 ? "시간 만료" : $"남은 시간 {left / 60:00}:{left % 60:00}";
        }

        async System.Threading.Tasks.Task<bool> HandleOtp(FirebaseAuth auth, string email, bool send)
        {
            if (!email.Contains("@") || email.Length > 254)
            { RenderAccount("이메일 주소를 확인해 주세요."); return false; }
            double start = Time.realtimeSinceStartupAsDouble;
            if (send && start < resendAt) return false;
            if (!send && (otpId == null || otpAddress != email || start >= expiresAt || accountCode.text.Length != 6))
            { RenderAccount("유효한 인증번호 6자리를 입력하세요."); return false; }
            var payload = new OtpMessage { email = email };
            if (!send) { payload.id = otpId; payload.code = accountCode.text; }
            accountStatus.text = send ? "인증번호 발송 중..." : "인증번호 확인 중...";
            const string endpoint = "https://fullcount-auth.noru2914.workers.dev/otp/";
            using var req = UnityWebRequest.Post(endpoint + (send ? "request" : "verify"),
                JsonUtility.ToJson(payload), "application/json");
            req.timeout = 25;
            req.redirectLimit = 0;
            var op = req.SendWebRequest();
            while (!op.isDone)
            {
                await System.Threading.Tasks.Task.Yield();
                if (!this) { req.Abort(); return false; }
            }
            if (!this || auth.CurrentUser != null) return false;
            if (req.responseCode == 429)
            {
                if (send) resendAt = start + 60;
                RenderAccount("발송 한도에 도달했어요. 잠시 후 다시 시도하세요.");
                return false;
            }
            var result = req.downloadHandler.text.TrimStart();
            var reply = result.StartsWith("{") ? JsonUtility.FromJson<OtpMessage>(result) : null;
            if (req.result != UnityWebRequest.Result.Success || reply == null)
            {
                if (!send && (reply?.error == "login_failed" || reply?.error == "account_blocked" ||
                    (reply?.error == "service_error" && reply.stage == "firebase")))
                {
                    ClearOtp();
                    RenderAccount(reply.error == "account_blocked" ? "기존 계정의 인증 상태를 확인해 주세요." :
                        "번호 확인 완료 · 로그인 서버 오류로 새 번호가 필요해요.");
                    return false;
                }
                RenderAccount(reply?.error switch {
                    "invalid_code" => "번호가 틀렸거나 만료됐어요. 최신 메일을 확인하세요.",
                    "invalid" => "이메일 주소 형식을 확인해 주세요.",
                    "setup" => "서버 로그인 설정이 필요합니다.",
                    _ => send ? "발송 실패 · 연결을 확인하고 다시 시도하세요." : "인증 실패 · 새 번호를 요청하세요."
                });
                return false;
            }
            if (send)
            {
                if (!Guid.TryParse(reply.id, out _)) throw new InvalidOperationException();
                otpAddress = email;
                otpId = reply.id;
                accountCode.text = "";
                expiresAt = start + 300;
                resendAt = start + 60;
                RenderAccount("메일로 받은 6자리 번호를 입력하세요. 첫 인증 시 자동 가입됩니다.");
                return false;
            }
            if (string.IsNullOrEmpty(reply.token)) throw new InvalidOperationException();
            ClearOtp();
            await auth.SignInWithCustomTokenAsync(reply.token);
            return true;
        }

        void ShowPopup(bool visible)
        {
            if (visible && !accountPanel.activeSelf)
                restoreTutorial = tutorialShortcut && tutorialShortcut.activeSelf;
            if (tutorialShortcut && restoreTutorial) tutorialShortcut.SetActive(!visible);
            loginShade.SetActive(visible);
            accountPanel.SetActive(visible);
            enterButton.gameObject.SetActive(!visible && !signedIn);
            enterButton.interactable = !visible && !signedIn;
            if (!visible && !signedIn) enterLabel.text = "TOUCH TO START";
            if (visible)
            {
                var panel = accountPanel.transform;
                panel.localScale = Vector3.one;
                StartCoroutine(PopIn(panel));
            }
        }

        System.Collections.IEnumerator PopIn(Transform panel)
        {
            for (float t = 0; t < 1 && panel.gameObject.activeSelf; t += Time.unscaledDeltaTime / 0.16f)
            {
                panel.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            panel.localScale = Vector3.one;
        }

        enum ActionType { Menu, Resume, VerifyCode, SendCode, Google, Guest, Logout, CheckEmail, Resend, Import, Fresh }
        bool busy, importing, confirmLogout;
        ActionType first, second, bottom;
        static string lastSentUid;
        static DateTime nextSendUtc;

        static bool NeedsVerification(FirebaseUser user) =>
            user != null && !user.IsAnonymous && !user.IsEmailVerified;

        async System.Threading.Tasks.Task<bool> CheckEmailAsync(FirebaseAuth auth, ActionType action)
        {
            var user = auth.CurrentUser;
            if (user == null) throw new InvalidOperationException();
            if (user.IsAnonymous) return true;
            string id = user.UserId;
            bool send = action == ActionType.Resend;
            if (!send || action == ActionType.Resend)
            {
                await user.ReloadAsync();
                if (!this || auth.CurrentUser?.UserId != id) return false;
                user = auth.CurrentUser;
            }
            if (user.IsEmailVerified)
            {
                // Refresh the email_verified claim before reading a protected document.
                await user.TokenAsync(true);
                if (this && auth.CurrentUser?.UserId == id)
                    Debug.Log("[Firebase] Verified account token refreshed.");
                return this && auth.CurrentUser?.UserId == id;
            }
            if (!send)
            {
                RenderAccount("메일에서 인증 링크를 누른 뒤 인증 확인을 눌러 주세요.");
                return false;
            }
            if (id == lastSentUid && DateTime.UtcNow < nextSendUtc)
            {
                int seconds = (int)Math.Ceiling((nextSendUtc - DateTime.UtcNow).TotalSeconds);
                RenderAccount($"{seconds}초 뒤에 다시 보낼 수 있어요.");
                return false;
            }
            try
            {
                auth.LanguageCode = "ko";
                await user.SendEmailVerificationAsync();
                Debug.Log("[Firebase] Verification email requested.");
                lastSentUid = id;
                nextSendUtc = DateTime.UtcNow.AddSeconds(60);
                if (this) RenderAccount("인증 메일을 보냈어요. 받은편지함과 스팸함을 확인하세요.");
            }
            catch (Exception ex)
            {
                var cause = ex.GetBaseException();
                string reason = cause is Firebase.FirebaseException f
                    ? ((AuthError)f.ErrorCode).ToString() : cause.GetType().Name;
                Debug.LogWarning("[Firebase] Verification request failed: " + reason);
                if (this) RenderAccount("메일 발송 실패 · 잠시 후 다시 보내기를 눌러 주세요.");
            }
            return false;
        }

        bool BindAccount()
        {
            // Preserve Inspector assignments, including inactive controls.
            var root = signInOverlay.transform;
            if (!accountPanel) accountPanel = root.Find("Account_Panel")?.gameObject;
            if (!accountPanel) return false;

            T FindControl<T>(string path) where T : Component =>
                accountPanel.transform.Find(path)?.GetComponent<T>();
            if (!accountEmail) accountEmail = FindControl<InputField>("Email");
            if (!accountCode) accountCode = FindControl<InputField>("Verification_Code");
            if (!accountStatus) accountStatus = FindControl<Text>("Status");
            if (!primary) primary = FindControl<Button>("Login_or_Link");
            if (!secondary) secondary = FindControl<Button>("Register_or_Logout");
            if (!guest) guest = FindControl<Button>("Guest");
            if (!otpTimer) otpTimer = FindControl<Button>("Code_Timer");
            if (!cancelEmail) cancelEmail = FindControl<Button>("Cancel_Email");
            if (!closeAccount) closeAccount = FindControl<Button>("Close");
            if (!loginShade) loginShade = root.Find("Login_Dimmer")?.gameObject;
            if (!loginTitle) loginTitle = FindControl<Text>("Heading");
            if (!googleLogin) googleLogin = FindControl<Button>("Google_Login");
            if (!appleLogin) appleLogin = FindControl<Button>("Apple_Login");
            if (!emailLogin) emailLogin = FindControl<Button>("Email_Login");
            if (!loginTitle || !loginShade || !googleLogin || !appleLogin || !emailLogin) return false;
            if (!accountEmail || !accountCode || !accountStatus || !primary || !secondary ||
                !guest || !otpTimer || !cancelEmail || !closeAccount) return false;

            accountCode.contentType = InputField.ContentType.Custom;
            accountCode.keyboardType = TouchScreenKeyboardType.NumberPad;
            accountCode.characterValidation = InputField.CharacterValidation.None;
            accountCode.characterLimit = 6;
            accountCode.onValidateInput = (_, _, c) => c >= '0' && c <= '9' ? c : '\0';
            accountEmail.onValueChanged.AddListener(_ => {
                ClearOtp();
                if (emailPage && !busy) accountStatus.text = "이메일을 입력하고 인증번호 발송을 눌러 주세요.";
            });
            googleLogin.onClick.AddListener(() => RunAccount(ActionType.Google));
            appleLogin.onClick.AddListener(() => { if (!busy) accountStatus.text = "Apple 로그인은 준비 중입니다."; });
            emailLogin.onClick.AddListener(() => {
                if (busy) return;
                emailPage = true;
                RenderAccount();
            });
            primary.onClick.AddListener(() => RunAccount(first));
            secondary.onClick.AddListener(() => RunAccount(second));
            guest.onClick.AddListener(() => RunAccount(ActionType.Guest));
            otpTimer.onClick.AddListener(() => RunAccount(bottom));
            cancelEmail.onClick.AddListener(CancelEmail);
            closeAccount.onClick.AddListener(() => {
                if (emailPage) { CancelEmail(); return; }
                if (busy) return;
                ClearOtp(); accountEmail.text = "";
                ShowPopup(false);
                confirmLogout = importing = false;
            });
            return true;
        }

        void CancelEmail()
        {
            if (busy || !emailPage) return;
            emailPage = false;
            accountEmail.text = "";
            ClearOtp();
            RenderAccountView(null, "");
        }

        void RenderAccount(string notice = "") => RenderAccountView(FirebaseBootstrap.Auth.CurrentUser, notice);

        void RenderAccountView(FirebaseUser user, string notice)
        {
            if (!accountPanel.activeSelf) ShowPopup(true);
            bool anon = user != null && user.IsAnonymous;
            if (user != null) emailPage = false;
            bool providers = user == null && !emailPage;
            primary.interactable = secondary.interactable = true;
            loginTitle.text = providers ? "로그인" : emailPage ? "이메일 로그인" :
                importing ? "팀 가져오기" : confirmLogout ? "로그아웃" : "계정 관리";
            googleLogin.gameObject.SetActive(providers);
            appleLogin.gameObject.SetActive(providers);
            emailLogin.gameObject.SetActive(providers);
            primary.gameObject.SetActive(!providers);
            secondary.gameObject.SetActive(!providers);
            bool inputs = !providers && !importing && !confirmLogout && user == null;
            accountEmail.readOnly = NeedsVerification(user);
            accountEmail.gameObject.SetActive(inputs || accountEmail.readOnly);
            if (accountEmail.readOnly) accountEmail.text = user.Email ?? "";
            accountCode.gameObject.SetActive(inputs);
            guest.gameObject.SetActive(!importing && !confirmLogout && (providers || anon));
            cancelEmail.gameObject.SetActive(emailPage);
            otpTimer.GetComponent<RectTransform>().anchoredPosition = new Vector2(emailPage ? -135f : 0f, -236f);
            otpTimer.gameObject.SetActive(emailPage);
            var resetText = otpTimer.GetComponentInChildren<Text>(true);
            bottom = ActionType.Menu;
            otpTimer.interactable = false;
            resetText.text = "유효 시간 05:00";
            if (NeedsVerification(user))
            {
                loginTitle.text = "이메일 인증";
                first = ActionType.CheckEmail;
                second = ActionType.Resend;
                bottom = ActionType.Logout;
                otpTimer.interactable = true;
                primary.GetComponentInChildren<Text>(true).text = "인증 확인";
                secondary.GetComponentInChildren<Text>(true).text = "메일 다시 보내기";
                otpTimer.gameObject.SetActive(true);
                resetText.text = "로그아웃";
                accountStatus.text = notice;
                return;
            }
            first = importing ? ActionType.Import : confirmLogout ? ActionType.Logout :
                user == null ? ActionType.VerifyCode : ActionType.Resume;
            second = importing ? ActionType.Fresh : confirmLogout ? ActionType.Menu :
                user == null ? ActionType.SendCode : ActionType.Logout;
            primary.GetComponentInChildren<Text>(true).text = importing ? "기존 팀 가져오기" :
                confirmLogout ? "로그아웃 확정" : user == null ? "인증 확인" : "계속하기";
            secondary.GetComponentInChildren<Text>(true).text = importing ? "새 팀 만들기" :
                confirmLogout ? "취소" : user == null ? "인증번호 발송" : "로그아웃";
            guest.GetComponentInChildren<Text>(true).text = anon ? "게스트로 계속하기" : "게스트로 시작";
            accountStatus.text = notice != "" ? notice : importing ? "이 기기의 기존 팀을 가져올까요?  " + AccountSave.Legacy :
                confirmLogout ? "연동 전 로그아웃하면 이 팀을 복구하지 못할 수 있어요." :
                user == null ? (emailPage ? "이메일을 입력하고 인증번호 발송을 눌러 주세요." : "") :
                anon ? "게스트 계정으로 접속 중입니다." : "로그인됨  ·  " + user.Email;
        }

        static bool FirebaseAuthAvailable() =>
            FirebaseBootstrap.Ready?.Status == System.Threading.Tasks.TaskStatus.RanToCompletion &&
            FirebaseBootstrap.Ready.Result && FirebaseBootstrap.Auth.CurrentUser != null;

        async void RunAccount(ActionType action)
        {
            if (busy || signedIn || Managers.Loading.IsLoading) return;
            busy = true;
            if (!accountPanel.activeSelf)
            {
                enterButton.interactable = false;
                enterLabel.color = new Color(enterLabel.color.r, enterLabel.color.g, enterLabel.color.b, 1f);
                enterLabel.text = "로그인 확인 중...";
            }
            accountStatus.text = "계정 확인 중...";
            accountEmail.interactable = accountCode.interactable = false;
            string email = accountEmail.text.Trim().ToLowerInvariant();
            try
            {
                if (FirebaseBootstrap.Ready == null || !await FirebaseBootstrap.Ready)
                {
                    enterLabel.text = "Firebase 초기화 실패  ·  게임을 다시 실행해 주세요.";
                    return;
                }
                if (!this) return;
                var auth = FirebaseBootstrap.Auth;
                var user = auth.CurrentUser;
                if (action == ActionType.Menu || (action == ActionType.Resume && user == null))
                {
                    emailPage = confirmLogout = importing = false;
                    RenderAccount();
                    return;
                }
                if (action == ActionType.Logout && user != null)
                {
                    if (user.IsAnonymous && !confirmLogout)
                    {
                        confirmLogout = true;
                        RenderAccount();
                        return;
                    }
                    if (!await AccountSave.Flush()) { RenderAccount("저장 대기 중  ·  연결 후 다시 시도하세요."); return; }
                    auth.SignOut();
                    AccountSave.Reset();
                    confirmLogout = false;
                    ClearOtp(); accountEmail.text = "";
                    RenderAccount();
                    return;
                }
                if (action == ActionType.SendCode || action == ActionType.VerifyCode)
                {
                    if (user != null || !emailPage) return;
                    if (!await HandleOtp(auth,email,action == ActionType.SendCode) || !this) return;
                }
                if (action == ActionType.Google && user == null && !await GoogleSignIn(auth)) return;
                if (action == ActionType.Guest && user == null) await auth.SignInAnonymouslyAsync();
                if (!this) return;
                ClearOtp();
                if (action != ActionType.Import && action != ActionType.Fresh)
                {
                    if (!await CheckEmailAsync(auth, action)) return;
                }
                if (NeedsVerification(auth.CurrentUser)) { RenderAccount("이메일 인증이 필요합니다."); return; }
                accountStatus.text = "팀 데이터 확인 중...";
                if (!accountPanel.activeSelf) enterLabel.text = accountStatus.text;
                await AccountSave.Open(auth.CurrentUser.UserId);
                if (!this) return;
                if (PlayerProfile.DisplayName == "" && AccountSave.Legacy != "")
                {
                    if (action == ActionType.Import) AccountSave.ImportLegacy();
                    else if (action != ActionType.Fresh) { importing = true; RenderAccount(); return; }
                }
                signedIn = true;
                ShowPopup(false);

                if (PlayerProfile.DisplayName != "") EnterLobby();
                else ShowTeamCreation();
            }
            catch (Exception ex)
            {
                if (!this) return;
                var error = ex.GetBaseException();
                Debug.LogWarning("[Firebase] Account operation: " + error.GetType().Name);
                if (FirebaseAuthAvailable() && NeedsVerification(FirebaseBootstrap.Auth.CurrentUser))
                {
                    RenderAccount("인증 상태 확인 실패 · 다시 시도하거나 로그아웃해 주세요.");
                    return;
                }
                if (!accountPanel.activeSelf || FirebaseAuthAvailable())
                {
                    importing = emailPage = confirmLogout = false;
                    if (accountPanel.activeSelf) ShowPopup(false);
                    enterLabel.text = AccountSave.Pending ? "저장 보류 · 눌러서 다시 시도" : "연결 확인 후 눌러서 다시 시도";
                    return;
                }
                if (FirebaseBootstrap.Ready?.Status != System.Threading.Tasks.TaskStatus.RanToCompletion || !FirebaseBootstrap.Ready.Result)
                    accountStatus.text = "Firebase 초기화에 실패했어요.";
                else if (error is Firebase.FirebaseException e && ((AuthError)e.ErrorCode == AuthError.EmailAlreadyInUse ||
                    (AuthError)e.ErrorCode == AuthError.CredentialAlreadyInUse))
                    RenderAccount("이미 가입된 이메일입니다. 다른 이메일을 사용하세요.");
                else RenderAccount(AccountSave.Pending ? "저장이 보류됐어요. 연결 또는 다른 기기의 변경을 확인하세요." :
                    "요청 실패  ·  로그인 정보와 인터넷 연결을 확인하고 다시 시도하세요.");
            }
            finally
            {
                busy = false;
                if (this)
                {
                    accountEmail.interactable = accountCode.interactable = true;
                    if (!signedIn && !accountPanel.activeSelf) enterButton.interactable = true;
                }
            }
        }
    }
}
