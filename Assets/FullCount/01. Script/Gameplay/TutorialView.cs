using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    [DefaultExecutionOrder(900)]
    public sealed class TutorialView : MonoBehaviour
    {
        [System.Serializable] class Copy { public string[] pages; public string sliderAim; }
        public TextAsset copy;
        public Text heading, body, stepLabel;
        public Button next, back, skip;
        public RectTransform panel;
        public GameObject swingGlow;
        public Text powerSource;
        public float swingLead = .045f;
        internal Lesson Step { get; private set; }
        internal bool Miss => (Step == Lesson.Fastball || Step == Lesson.Slider) && released;
        internal bool CanCharge => !asking && !PauseMenuUI.IsPaused &&
            (Step == Lesson.Fastball || Step == Lesson.FinishBatter || Step == Lesson.FreePitch ||
            (Step == Lesson.Fork && trap.IsAcceptingBall) ||
            (Step == Lesson.Slider && flow.Aim.Slider && Mathf.Abs(flow.Aim.Course) > .01f));

        PlayerController flow;
        GameController game;
        PitchTrapdoor trap;
        HitterUIController hit;
        PitcherUIController pitch;
        PauseMenuUI pause;
        SubstitutionMenu change;
        TutorialFocus focus;
        TutorialDrive drive;
        Image modal;
        Rect safe;
        string[] pages;
        string sliderText, sliderAim;
        bool asking, leaving, released, pausedCard;
        int clickFrame = -1, batter;
        internal bool ConfirmingSkip => asking;
        float prior, beforeAsk;

        void Awake()
        {
            if (!TutorialSession.Active) { gameObject.SetActive(false); return; }
            TutorialSession.View = this;
            var content = JsonUtility.FromJson<Copy>(copy.text);
            pages = content.pages;
            sliderAim = content.sliderAim;
            var sliderPage = pages[(int)Lesson.Slider];
            sliderText = sliderPage.Substring(sliderPage.IndexOf('\n')+1);
            Step = Lesson.Welcome;
            flow = FindFirstObjectByType<PlayerController>();
            game = flow.GetComponent<GameController>();
            trap = flow.GetComponent<PitchTrapdoor>();
            hit = FindFirstObjectByType<HitterUIController>(FindObjectsInactive.Include);
            pitch = FindFirstObjectByType<PitcherUIController>(FindObjectsInactive.Include);
            pause = FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            change = pause.GetComponent<SubstitutionMenu>();
            next.onClick.AddListener(Continue);
            back.onClick.AddListener(AskSkip);
            skip.onClick.AddListener(AskSkip);
            flow.Pitched += Thrown;
            flow.BatContact += Contact;
        }

        void Start()
        {
            var blocker = new GameObject("Confirmation_Input_Block",typeof(RectTransform),typeof(Image));
            modal = blocker.GetComponent<Image>();
            modal.color = new Color(0,.03f,.09f,.6f);
            var bounds = modal.rectTransform;
            bounds.SetParent(transform,false);
            bounds.SetAsFirstSibling();
            bounds.anchorMin=Vector2.zero;
            bounds.anchorMax=Vector2.one;
            bounds.offsetMin=bounds.offsetMax=Vector2.zero;
            focus = new TutorialFocus(hit,pitch,change);
            drive = new TutorialDrive(flow);
            Enter(Lesson.Welcome);
        }

        void OnDestroy()
        {
            if (flow) { flow.Pitched -= Thrown; flow.BatContact -= Contact; }
            drive?.Stop();
            focus?.Clear();
        }

        void Enter(Lesson value)
        {
            if (value == Lesson.Predict) perfect = false;
            if (pausedCard) { Time.timeScale = prior; pausedCard = false; }
            Step = value;
            if (value == Lesson.Power && powerSource)
            {
                powerSource.text = $"4번 타자  ·  파워 {flow.GetComponent<BonusDirector>().Packet[1]}";
                powerSource.gameObject.SetActive(true);
            }
            if (value == Lesson.Flight && powerSource) powerSource.gameObject.SetActive(false);
            released = false;
            if (value == Lesson.Welcome || value == Lesson.Power || value == Lesson.Swing ||
                value == Lesson.Perfect || value == Lesson.Gauge || value == Lesson.Defend ||
                value == Lesson.Finish)
            {
                prior = Time.timeScale;
                Time.timeScale = 0;
                pausedCard = true;
            }
            if (value == Lesson.Finish) TutorialSession.Save(false);
            Show(value);
        }

        void Show(Lesson value)
        {
            modal.enabled = value==Lesson.Skip || value==Lesson.Welcome || value==Lesson.Finish;
            int i = (int)value;
            bool visible = value <= Lesson.Skip && i < pages.Length && !string.IsNullOrEmpty(pages[i]);
            panel.gameObject.SetActive(visible);
            if (!visible) return;
            var page = pages[i];
            int cut = page.IndexOf('\n');
            heading.text = cut < 0 ? page : page.Substring(0,cut);
            body.text = cut < 0 ? string.Empty : page.Substring(cut+1);
            stepLabel.text = value == Lesson.Skip ? "FULL COUNT    /    TUTORIAL" : $"FULL COUNT    /    {i:00}   OF   14";
            bool choice = value == Lesson.Welcome || value == Lesson.Skip;
            bool confirm = choice || value == Lesson.Predict || value == Lesson.Finish || value == Lesson.Power ||
                value == Lesson.Perfect || value == Lesson.Gauge || value == Lesson.Defend;
            back.gameObject.SetActive(choice);
            back.GetComponentInChildren<Text>(true).text = value == Lesson.Skip ? "건너뛰기" : "튜토리얼 건너뛰기";
            next.gameObject.SetActive(confirm);
            next.GetComponentInChildren<Text>(true).text = value switch {
                Lesson.Skip=>"취소", Lesson.Welcome=>"경기 시작", Lesson.Finish=>"로비로 이동",
                Lesson.Predict=>"예측 확정", _=>"확인" };
            next.GetComponent<RectTransform>().anchoredPosition = new Vector2(choice?156:0,-133);
            panel.anchoredPosition = Vector2.up * (choice || value==Lesson.Finish ? 0 : 236);
            panel.localScale = Vector3.one * (confirm ? 1f : .8f);
            panel.sizeDelta = new Vector2(1080,confirm?394:302);
            panel.Find("Rule").localPosition = new Vector3(0,confirm?194:148);
            stepLabel.rectTransform.anchoredPosition = Vector2.up*(confirm?159:121);
            heading.rectTransform.anchoredPosition = Vector2.up*(confirm?104:67);
            body.rectTransform.anchoredPosition = Vector2.up*(confirm?-5:-47);
        }

        bool Click()
        {
            if (leaving || clickFrame == Time.frameCount) return false;
            clickFrame = Time.frameCount;
            return true;
        }

        internal void AskSkip()
        {
            if (!Click()) return;
            if (asking) { Leave(true); return; }
            asking = true;
            beforeAsk = Time.timeScale;
            Time.timeScale = 0;
            Show(Lesson.Skip);
        }

        void Leave(bool skipped)
        {
            if (Managers.Loading.IsLoading) return;
            asking=false;
            if (PauseMenuUI.IsPaused) pause.Resume();
            if (!Managers.Loading.TryLoad("LobbyScene")) return;
            leaving = true;
            if (swingGlow) swingGlow.SetActive(false);
            TutorialSession.Save(skipped);
            drive.Stop();
            focus.Clear();
            Time.timeScale = 1;
        }

        void Continue()
        {
            if (!Click()) return;
            if (asking)
            {
                asking = false;
                if (PauseMenuUI.IsPaused) pause.Resume();
                else Time.timeScale = beforeAsk;
                Show(Step);
                return;
            }
            switch (Step)
            {
                case Lesson.Welcome:
                    Enter(Lesson.Intro);
                    flow.GetComponent<BonusDirector>().ShowPlayers(true);
                    break;
                case Lesson.Power: Enter(Lesson.Predict); panel.gameObject.SetActive(false); break;
                case Lesson.Predict:
                    if (flow.CanPitch && flow.TryAutomaticPitch(0,0)) Enter(Lesson.Flight);
                    break;
                case Lesson.Perfect: Enter(Lesson.Homer); drive.Begin(); break;
                case Lesson.Gauge: Enter(Lesson.Aim); break;
                case Lesson.Defend: Enter(Lesson.FreePitch); break;
                case Lesson.Finish: Leave(false); break;
            }
        }

        internal bool BeforeBonuses()
        {
            if (Step != Lesson.Intro) return false;
            Enter(Lesson.Power);
            return true;
        }

        internal bool AllowSwing()
        {
            if (asking || PauseMenuUI.IsPaused || leaving) return false;
            if (Step == Lesson.Swing) { Enter(Lesson.Contact); return true; }
            return Step == Lesson.Bat || Miss || Step == Lesson.FinishBatter || Step == Lesson.FreePitch;
        }

        void Contact(bool sweet)
        {
            if (Step == Lesson.Contact && sweet) perfect = true;
        }
        bool perfect;
        void Thrown(float speed)
        {
            released = true;
            batter = game.State.HomeCompletedBatters;
        }

        void FixedUpdate()
        {
            if (asking || leaving || PauseMenuUI.IsPaused) return;
            if (Step == Lesson.Flight && flow.IsPitching && flow.ArrivalTime <= swingLead)
                Enter(Lesson.Swing);
            if (Step == Lesson.Homer) drive.Tick();
        }

        void LateUpdate()
        {
            if (leaving) return;
            if (safe != Screen.safeArea && Screen.width > 0 && Screen.height > 0)
            {
                safe = Screen.safeArea;
                var point = new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height);
                var rect = (RectTransform)skip.transform;
                rect.anchorMin = rect.anchorMax = point;
            }
            bool paused = PauseMenuUI.IsPaused;
            if (swingGlow) swingGlow.SetActive(Step == Lesson.Swing && !asking && !paused);
            skip.gameObject.SetActive(paused && !asking);
            if (asking) { focus.Lock(); return; }
            if (paused && Step != Lesson.Replace) { modal.enabled=false; panel.gameObject.SetActive(false); focus.Lock(); return; }
            var s = game.State;
            bool ready = flow.IsReady && !flow.RollingSlots && !flow.ReturningToPlay;
            if (s.IsFinished && Step != Lesson.Finish) Enter(Lesson.Finish);
            switch (Step)
            {
                case Lesson.Predict:
                    if (ready && !panel.gameObject.activeSelf) Show(Step);
                    break;
                case Lesson.Flight:
                    if (ready) Enter(Lesson.Predict);
                    break;
                case Lesson.Contact:
                    if (s.AwayCompletedBatters > 3) Enter(Lesson.Bat);
                    else if (perfect && Time.timeScale > 0 && !flow.GetComponent<SweetSpotImpactEffect>().TrainingFrozen) Enter(Lesson.Perfect);
                    else if (ready) Enter(Lesson.Predict);
                    break;
                case Lesson.Homer:
                    if (s.AwayCompletedBatters > 3) { drive.Stop(); Enter(Lesson.Bat); }
                    else if (ready) { drive.Stop(); Enter(Lesson.Predict); }
                    break;
                case Lesson.Bat:
                    if (!s.IsTop && ready && !trained) { trained = true; Enter(Lesson.Gauge); }
                    break;
                case Lesson.Aim:
                    if (Mathf.Abs(flow.Aim.Course) > .01f) Enter(Lesson.Fastball);
                    break;
                case Lesson.Fastball:
                    if (released && ready) { flow.Aim.Center(); Enter(Lesson.Fork); }
                    break;
                case Lesson.Fork:
                    if (released && flow.PitchReviewIsFork) forkUsed = true;
                    if (released && ready)
                    {
                        flow.Aim.Center();
                        if (forkUsed) Enter(Lesson.Slider); else released = false;
                    }
                    break;
                case Lesson.Slider:
                    if (released && ready) Enter(Lesson.FinishBatter);
                    break;
                case Lesson.FinishBatter:
                    if (ready && s.HomeCompletedBatters != batter) Enter(Lesson.Replace);
                    break;
                case Lesson.Replace:
                    if (TutorialSession.Replaced)
                    {
                        change.CloseIfOpen();
                        pause.Resume();
                        Enter(Lesson.Relief);
                    }
                    break;
                case Lesson.Relief:
                    if (ready) Enter(Lesson.Defend);
                    break;
            }

            if (Step==Lesson.Replace) panel.gameObject.SetActive(!paused);
            else if (Step>=Lesson.Aim && Step<=Lesson.Slider) panel.gameObject.SetActive(ready&&!released);
            else if (pausedCard && !panel.gameObject.activeSelf) Show(Step);
            if (Step==Lesson.Slider && ready) body.text = flow.Aim.Slider ? sliderAim : sliderText;
            focus.Apply(Step,paused,CanCharge,trap.IsAcceptingBall,flow.Aim.Slider,
                pause.PauseButton, flow.GetComponent<PitchPreviewUI>().Gauge);
        }
        bool trained, forkUsed;
    }
}
