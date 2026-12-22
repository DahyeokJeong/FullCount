using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed partial class TitleMenuController
    {
        [Header("기기 테스트 (에디터 / Development Build 전용)")]
        [Tooltip("개발 빌드마다 별도 기기로 시작합니다. 같은 빌드 재실행 시 테스트 로그인을 유지합니다.")]
        [SerializeField] bool startAsNewDevice;
        [SerializeField] Button switchDevice, clearDevice;
        [SerializeField] Text deviceNotice;
        [Header("삭제 확인창")]
        [SerializeField] GameObject deleteDialog, localWarning, guestWarning;
        [SerializeField] Text accountWarning;
        [SerializeField] Button deleteYes, deleteNo;

        void BindDeviceDebug()
        {
            if (deleteDialog) deleteDialog.SetActive(false);
            if (!switchDevice) switchDevice = signInOverlay.transform.Find("Debug_New_Device")?.GetComponent<Button>();
            if (!clearDevice) clearDevice = signInOverlay.transform.Find("Debug_Clear_Local")?.GetComponent<Button>();
            if (!deviceNotice) deviceNotice = signInOverlay.transform.Find("Debug_Device_Notice")?.GetComponent<Text>();
            if (!switchDevice || !clearDevice || !deviceNotice) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (accountWarning) accountTemplate = accountWarning.text;
            if (deleteYes) deleteYes.onClick.AddListener(ConfirmDelete);
            if (deleteNo) deleteNo.onClick.AddListener(CloseDelete);
            switchDevice.onClick.AddListener(() => DeviceAction(false));
            clearDevice.onClick.AddListener(() => DeviceAction(true));
            if (startAsNewDevice && !deviceSelected) StartTestDevice();
            else RefreshDeviceLabel();
#else
            switchDevice.gameObject.SetActive(false);
            clearDevice.gameObject.SetActive(false);
            deviceNotice.gameObject.SetActive(false);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        static bool deviceSelected;
        string pendingDevice, pendingUser, accountTemplate;
        bool pendingAnonymous;
        bool refreshDeleteLabel = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDebugSelection() => deviceSelected = false;

        void RefreshDeviceLabel()
        {
            refreshDeleteLabel = true;
            bool testing = FirebaseBootstrap.DevicePrefix != "";
            switchDevice.GetComponentInChildren<Text>(true).text = testing ? "원래 기기로 복귀" : "새 기기 테스트";
            deviceNotice.text = testing ? "테스트 기기  ·  연동 계정 로그인 시 실제 서버 데이터 사용" : "";
        }

        void AskDelete(string id, bool anonymous, string email)
        {
            if (!deleteDialog || !deleteYes || !deleteNo || !localWarning || !guestWarning || !accountWarning)
            {
                deviceNotice.text = "삭제 확인창 연결을 확인하세요.";
                return;
            }
            pendingDevice = FirebaseBootstrap.DevicePrefix;
            pendingUser = id;
            pendingAnonymous = anonymous;
            localWarning.SetActive(id == null && !anonymous);
            guestWarning.SetActive(anonymous);
            accountWarning.gameObject.SetActive(id != null && !anonymous);
            var account = string.IsNullOrEmpty(email) || email.Length > 36 ? "현재 로그인한 계정" : email;
            accountWarning.text = accountTemplate.Replace("{account}", account);
            busy = true;
            deleteDialog.SetActive(true);
            deleteNo.Select();
        }

        void ConfirmDelete()
        {
            if (!deleteDialog.activeInHierarchy || !busy) return;
            var current = FirebaseBootstrap.Auth.CurrentUser;
            bool same = pendingDevice == FirebaseBootstrap.DevicePrefix && current?.UserId == pendingUser &&
                (current?.IsAnonymous == true) == pendingAnonymous;
            CloseDelete();
            if (!same)
            {
                deviceNotice.text = "계정이 변경되어 삭제를 취소했어요.";
                return;
            }
            DeviceAction(true, true);
        }

        void CloseDelete()
        {
            if (!deleteDialog || !deleteDialog.activeSelf) return;
            deleteDialog.SetActive(false);
            accountWarning.text = accountTemplate;
            pendingDevice = pendingUser = null;
            busy = false;
        }

        async void StartTestDevice()
        {
            busy = true;
            try
            {
                if (!await FirebaseBootstrap.Ready || !this) return;
#if UNITY_EDITOR
                string build = Guid.NewGuid().ToString("N");
#else
                string build = Application.buildGUID;
#endif
                FirebaseBootstrap.SelectDevice("TestBuild" + build);
                deviceSelected = true;
                RefreshDeviceLabel();
            }
            catch (Exception e)
            {
                if (this) deviceNotice.text = "테스트 기기 준비 실패 · 원래 기기 유지";
                Debug.LogWarning(e.GetType().Name);
            }
            finally { busy = false; }
        }

        async void DeviceAction(bool delete, bool confirmed = false)
        {
            if (busy || signedIn || !initialized || accountPanel.activeSelf) return;
            var ready = FirebaseBootstrap.Ready;
            if (ready == null || !ready.IsCompletedSuccessfully || !ready.Result || !AccountSave.CanSwitchDevice)
            {
                deviceNotice.text = "초기화 또는 저장이 끝난 뒤 다시 시도하세요.";
                return;
            }
            try
            {
                if (!delete)
                {
                    FirebaseBootstrap.SelectDevice(FirebaseBootstrap.DevicePrefix == ""
                        ? "TestDevice" + Guid.NewGuid().ToString("N") : "");
                    deviceSelected = true;
                    RefreshDeviceLabel();
                }
                else
                {
                    var user = FirebaseBootstrap.Auth.CurrentUser;
                    string id = user?.UserId;
                    if (!confirmed)
                    {
                        AskDelete(id, user?.IsAnonymous == true, user?.Email);
                        return;
                    }
                    busy = true;
                    deviceNotice.text = "삭제 중 · 게임을 종료하지 마세요.";
                    try
                    {
                        var result = await AccountSave.DeleteAccount(user);
                        if (!this) return;
                        deviceNotice.text = result;
                    }
                    finally { busy = false; refreshDeleteLabel = true; }
                }
                ClearOtp();
                accountEmail.text = "";
                enterLabel.text = "TOUCH TO START";
                PreviewUniform(Portraits.Uniform);
            }
            catch (Exception e)
            {
                if (!this) return;
                deviceNotice.text = "처리 실패 · 연결과 Firestore 권한을 확인하세요.";
                Debug.LogWarning("[Device test] " + e.GetType().Name);
            }
        }

        void UpdateDeviceDebug()
        {
            if (!switchDevice || !clearDevice || !deviceNotice) return;
            bool show = initialized && !signedIn && !accountPanel.activeSelf;
            if (!show) refreshDeleteLabel = true;
            if (show && refreshDeleteLabel && !busy && FirebaseBootstrap.Ready?.IsCompletedSuccessfully == true && FirebaseBootstrap.Ready.Result)
            {
                var label = clearDevice.GetComponentInChildren<Text>(true);
                label.text = FirebaseBootstrap.Auth.CurrentUser == null ? "미연동 팀 삭제" : "계정 및 데이터 삭제";
                refreshDeleteLabel = false;
            }
            if (deleteDialog && deleteDialog.activeSelf && (!show || Input.GetKeyDown(KeyCode.Escape))) CloseDelete();
            if (switchDevice.gameObject.activeSelf == show) return;
            switchDevice.gameObject.SetActive(show);
            clearDevice.gameObject.SetActive(show);
            deviceNotice.gameObject.SetActive(show);
        }
#endif
    }
}
