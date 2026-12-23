using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HollowCreek
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class HollowCreekHud : MonoBehaviour
    {
        public StyleSheet stylesheet;
        public Texture2D flagPreview;
        public Texture2D[] flagTiles;
        public HollowCreekCampaign campaign;
        VisualElement root, modal, card, actions, content, qteBox, flash;
        Label objective, prompt, subtitle, title, body, feedback, qte;
        ProgressBar qteTimer;
        Action dismiss;
        bool canClose = true, paused;
        Font font;
        public bool IsOpen => modal != null && modal.style.display == DisplayStyle.Flex;
        internal SnowFirstPerson externalPlayer;
        public bool Paused => paused;
        public void SetCinematicHidden(bool hidden)
        {
            if (root != null) root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
        }
        Label shelter;
        readonly Label[] baySigns=new Label[2];
        void UpdateShelterSigns()
        {
            for(int i=0;i<2;i++){
                var sign=baySigns[i];
                int side=i==0?-1:1;
                if(!campaign || IsOpen || !campaign.ShelterDestination(side,out var goal)){
                    sign.style.display=DisplayStyle.None;
                    continue;
                }
                var camera=campaign.player.viewCamera;
                var v=camera.WorldToViewportPoint(goal);
                float x=v.z>0?v.x:(camera.transform.InverseTransformPoint(goal).x<0?0:1);
                float distance=Vector3.Distance(camera.transform.position,goal);
                string arrow=x<.1f?"◀":x>.9f?"▶":v.z<=0?"↶":"▼";
                string text=arrow+"  은신처  "+Mathf.CeilToInt(distance)+" m";
                if(sign.text!=text)sign.text=text;
                sign.style.left=Length.Percent(100*Mathf.Clamp(x,.14f,.86f));
                sign.style.top=Length.Percent(100*Mathf.Clamp(v.z>0?1-v.y:.5f,.33f,.74f));
                sign.style.display=DisplayStyle.Flex;
            }
            if(baySigns[0].style.display.value==DisplayStyle.Flex &&
               Mathf.Abs(baySigns[0].style.left.value.value-baySigns[1].style.left.value.value)*root.contentRect.width<17000)
                baySigns[1].style.top=Length.Percent(baySigns[0].style.top.value.value+10);
        }
        void LateUpdate()
        {
            if(shelter==null)return;
            UpdateShelterSigns();
            string hint=campaign && !IsOpen ? campaign.ShelterHint() : null;
            shelter.style.display=hint==null ? DisplayStyle.None : DisplayStyle.Flex;
            if(hint!=null && shelter.text!=hint)shelter.text=hint;
        }
        void OnEnable()
        {
            var document = GetComponent<UIDocument>();
            if (document.rootVisualElement == null || (root == document.rootVisualElement && prompt != null)) return;
            root = document.rootVisualElement;
            canClose = true;
            if (paused) { paused = false; Time.timeScale = 1; }
            root.Clear(); root.pickingMode = PickingMode.Ignore;
            if (stylesheet != null) root.styleSheets.Add(stylesheet);
            if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 22);
            root.style.unityFontDefinition = FontDefinition.FromFont(font);
            dimmer = Element(root, "field-dimmer");
            dimmer.pickingMode = PickingMode.Ignore;
            Dim(PlayerPrefs.GetFloat("HC.Brightness",1));
            var top = mission = Element(root, "mission");
            ShowMission();
            Label(top, "◆   현재 임무", "eyebrow");
            objective = Label(top, "", "objective");
            Label(root, "+", "reticle");
            shelter = new Label { pickingMode = PickingMode.Ignore };
            root.Add(shelter);
            shelter.style.position=Position.Absolute;
            shelter.style.top=Length.Percent(19);
            shelter.style.alignSelf=Align.Center;
            shelter.style.unityTextAlign=TextAnchor.MiddleCenter;
            shelter.style.fontSize=21;
            shelter.style.color=new Color(.58f,1,.84f);
            shelter.style.backgroundColor=new Color(.015f,.08f,.067f,.94f);
            shelter.style.paddingLeft=shelter.style.paddingRight=20;
            shelter.style.paddingTop=shelter.style.paddingBottom=9;
            shelter.style.display=DisplayStyle.None;
            for(int i=0;i<2;i++){
                var sign=baySigns[i]=new Label { pickingMode=PickingMode.Ignore };
                root.Add(sign);
                sign.style.position=Position.Absolute;
                sign.style.width=164;
                sign.style.marginLeft=-82;
                sign.style.height=40;
                sign.style.fontSize=19;
                sign.style.unityFontStyleAndWeight=FontStyle.Bold;
                sign.style.unityTextAlign=TextAnchor.MiddleCenter;
                sign.style.backgroundColor=new Color(.32f,1,.68f,.96f);
                sign.style.color=new Color(.015f,.07f,.05f);
                sign.style.display=DisplayStyle.None;
            }
            prompt = Label(root, "", "prompt");
            subtitle = Label(root, "", "subtitle");
            qteBox = Element(root, "qte-box"); qte = Label(qteBox, "X  손을 잡으세요!", "qte");
            qteTimer = new ProgressBar { lowValue = 0, highValue = 1 }; qteBox.Add(qteTimer); qteBox.style.display = DisplayStyle.None;
            flash = Element(root, "flash"); flash.pickingMode = PickingMode.Ignore;
            modal = Element(root, "modal");
            card = Element(modal, "card");
            Label(card, "SIGNAL : ZERO RESEARCH COMPLEX", "eyebrow");
            title = Label(card, "", "title");
            body = Label(card, "", "body");
            content = Element(card, "content");
            feedback = Label(card, "", "feedback");
            actions = Element(card, "actions");
            modal.style.display = DisplayStyle.None;
        }
        static VisualElement Element(VisualElement parent, string cls)
        { var e = new VisualElement(); e.AddToClassList(cls); parent.Add(e); return e; }
        static Label Label(VisualElement parent, string text, string cls)
        { var e = new Label(text) { pickingMode = PickingMode.Ignore }; e.AddToClassList(cls); parent.Add(e); return e; }
        Button Button(VisualElement parent, string text, Action clicked)
        { var b = new Button(clicked) { text = text }; parent.Add(b); return b; }
        public void Floors(SnowFirstPerson controller,Action<int> depart){
            externalPlayer=controller;
            Open("어디로 갈까?", "현재 층  1F   /   이동할 지하층을 선택하세요.");
            Button(content,"1   ·   현재 층",null).SetEnabled(false);
            for(int i=1;i<=4;i++){
                int floor=i;
                Button(content,"B"+floor,()=>{Close(); depart(floor);});
            }
            Button(actions,"취소 · ESC",Close);
        }
        void Open(string heading, string text, bool closeable = true)
        {
            body.RemoveFromClassList("manuscript"); dismiss = null; canClose = closeable;
            title.text = heading; body.text = text; feedback.text = "";
            content.Clear(); actions.Clear(); modal.style.display = DisplayStyle.Flex;
            Capture(false);
        }
        public void Close()
        {
            if (!canClose) return;
            var callback = dismiss; dismiss = null;
            modal.style.display = DisplayStyle.None;
            if (!paused && campaign) campaign.StopSpeech();
            if (paused) { paused = false; Time.timeScale = 1; PlayerPrefs.Save(); }
            Capture(true); callback?.Invoke();
        }
        public void Capture(bool locked)
        {
            UnityEngine.Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None; UnityEngine.Cursor.visible = !locked;
            if (externalPlayer) externalPlayer.InputBlocked = !locked;
            if (campaign != null && campaign.player != null) campaign.player.InputBlocked = !locked || campaign.Busy;
        }
        public void Document(string heading, string text)
        { Open(heading, text); body.AddToClassList("manuscript"); campaign.Speak(text); Button(actions, "닫기 · ESC", Close); }
        public void ResearchDocument(string heading, string metadata, string[] pages)
        {
            var safePages = pages != null && pages.Length > 0 ? pages : new[] { "문서 내용이 훼손되어 판독할 수 없습니다." };
            int page = 0;
            Open(heading, safePages[0]); body.AddToClassList("manuscript");
            Button previous = null;
            Button next = null;
            Action refresh = () =>
            {
                body.text = safePages[page];
                feedback.text = (string.IsNullOrWhiteSpace(metadata) ? "PROJECT NULL" : metadata) +
                    "   ·   PAGE " + (page + 1) + " / " + safePages.Length;
                previous?.SetEnabled(page > 0);
                next?.SetEnabled(page + 1 < safePages.Length);
            };
            previous = Button(actions, "이전 페이지", () => { if (page > 0) { page--; refresh(); } });
            next = Button(actions, "다음 페이지", () => { if (page + 1 < safePages.Length) { page++; refresh(); } });
            Button(actions, "닫기 · ESC", Close);
            refresh();
        }
        public void Dialogue(string heading, string[] lines, Action finished = null)
        {
            int index = 0;
            Open(heading, lines[0], false);
            campaign.Speak(lines[0]);
            var next = Button(actions, "계속", null);
            next.clicked += () => {
                if (++index < lines.Length) { body.text = lines[index]; campaign.Speak(lines[index]); return; }
                canClose = true; Close(); finished?.Invoke();
            };
        }
        public void Keypad(string heading, string text, bool numeric, Func<string, bool> submit, bool showSegments = false)
        {
            Open(heading, text);
            if (showSegments) SegmentDisplay();
            var input = new TextField { maxLength = numeric ? 4 : 8 }; input.AddToClassList("code-input"); content.Add(input);
            if(numeric){
                input.RegisterValueChangedCallback(e=>{
                    var v=e.newValue;
                    if(v.Length>(e.previousValue??"").Length && v[v.Length-1]>='0' && v[v.Length-1]<='9') Dial(v[v.Length-1]-'0');
                });
                double reset = Time.unscaledTimeAsDouble;
                input.RegisterValueChangedCallback(_=>reset=Time.unscaledTimeAsDouble);
                input.schedule.Execute(()=>{
                    bool on=(Time.unscaledTimeAsDouble-reset)%1 < .5;
                    input.textSelection.cursorColor=on ? new Color(1f,.86f,.48f) : Color.clear;
                    input.MarkDirtyRepaint();
                }).Every(50);
                input.style.borderBottomWidth = 1;
            }
            Action send = () => {
                if (submit(input.value)) { Close(); campaign.AfterPuzzle(); }
                else { feedback.text = "잠금이 풀리지 않습니다. 단서와 순서를 다시 확인하세요."; campaign.AudioCue(false); }
            };
            // Capture before the inner text editor consumes Return.
            input.RegisterCallback<KeyDownEvent>(e => {
                if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                e.StopImmediatePropagation();
                send();
            }, TrickleDown.TrickleDown);
            Button(actions, "입력 확인", send); Button(actions, "돌아가기", Close);
            input.schedule.Execute(input.Focus).StartingIn(80);
        }
        void SegmentDisplay()
        {
            var row = Element(content, "segment-row");
            int[] x = { 8, 44, 44, 8, 2, 2, 8 }, y = { 0, 7, 43, 78, 43, 7, 39 };
            foreach (int digit in new[] { 8, 7, 4, 4 }) {
                var display = Element(row, "seven-segment"); int mask = HollowCreekRules.SegmentMask(digit);
                for (int s = 0; s < 7; s++) {
                    var bar = Element(display, "segment"); bool horizontal = s == 0 || s == 3 || s == 6;
                    bar.style.left = x[s]; bar.style.top = y[s]; bar.style.width = horizontal ? 34 : 6; bar.style.height = horizontal ? 6 : 32;
                    bar.EnableInClassList("segment-on", (mask & (1 << s)) != 0);
                }
                Label(row, "→", "segment-arrow");
            }
            Label(row, "?", "segment-question");
        }
        public void Sliding(SlidingPuzzle puzzle, Action solved)
        {
            Open("B2   /   04     기록실 보안 잠금", "빈칸 옆 조각을 눌러 왼쪽 도안과 같은 순서로 맞추세요.\n초록 번호는 제자리입니다. 오른쪽 아래는 비워 두세요.");
            var row = Element(content, "puzzle-row");
            var referencePanel = Element(row, "flag-reference-panel");
            Label(referencePanel, "완성 모습", "puzzle-caption");
            var reference = new UnityEngine.UIElements.Image { image = flagPreview, scaleMode = ScaleMode.ScaleToFit }; reference.AddToClassList("flag-reference"); referencePanel.Add(reference);
            var board = Element(row, "tile-board");
            var badges = new Label[9];
            bool moving = false;
            for (int n=0;n<9;n++) {
                var tag = Label(reference,n==8?"–":(n+1).ToString(),"index-tag");
                tag.style.left = 4+74*(n%3);
                tag.style.top = 4+74*(n/3);
            }
            var tileRows = new VisualElement[3];
            for (int r = 0; r < tileRows.Length; r++) tileRows[r] = Element(board, "tile-board-row");
            var buttons = new Button[9];
            bool help = puzzle.Moves >= 12;
            Action refresh = () => {
                int next = help ? puzzle.Hint() : -1;
                for (int j = 0; j < 9; j++) {
                    int value = puzzle.Tiles[j]; var b = buttons[j]; b.text = "";
                    b.style.backgroundImage = value == 0 || flagTiles == null || flagTiles.Length < value ? StyleKeyword.None : new StyleBackground(flagTiles[value - 1]);
                    b.EnableInClassList("empty", value == 0);
                    badges[j].text = value.ToString();
                    badges[j].style.display = value==0 ? DisplayStyle.None : DisplayStyle.Flex;
                    badges[j].EnableInClassList("located",value==j+1);
                    b.EnableInClassList("movable", puzzle.CanMove(j));
                    b.EnableInClassList("guide", j == next);
                    b.tooltip = value == 0 ? "빈칸" : puzzle.CanMove(j) ? "이동 가능한 조각" : "성조기 조각";
                }
                feedback.text = next >= 0 ? $"노란색 {puzzle.Tiles[next]}번 조각을 빈칸으로 옮기세요." : "이동 횟수: " + puzzle.Moves + "   ·   테두리가 밝은 조각만 이동할 수 있습니다.";
            };
            for (int i = 0; i < 9; i++) {
                int slot = i;
                buttons[i] = Button(tileRows[i / 3], "", () => {
                    if (moving) return;
                    int gap = Array.IndexOf(puzzle.Tiles,0);
                    if (!puzzle.Move(slot)) { feedback.text = "빈칸과 상하좌우로 맞닿은 조각만 움직일 수 있습니다."; campaign.AudioCue(false); return; }
                    help |= puzzle.Moves >= 12;
                    moving = true;
                    var piece = buttons[slot];
                    buttons[gap].style.visibility = Visibility.Hidden;
                    var offset = buttons[gap].worldBound.position-piece.worldBound.position;
                    float start = Time.unscaledTime;
                    campaign.AudioCue(true);
                    bool done = SlidingPuzzle.IsSolved(puzzle.Tiles);
                    if (done) canClose = false;
                    IVisualElementScheduledItem tick = null;
                    tick = board.schedule.Execute(() => {
                        float t = Mathf.Clamp01((Time.unscaledTime-start)/.14f);
                        Vector2 delta = offset*Mathf.SmoothStep(0,1,t);
                        piece.style.translate = new Translate(delta.x,delta.y);
                        if (t<1) return;
                        tick.Pause();
                        buttons[gap].style.visibility = Visibility.Visible;
                        piece.style.translate = new Translate(0,0);
                        refresh();
                        if (!done) { moving=false; return; }
                        board.AddToClassList("unlocked");
                        feedback.text = "●   잠금 해제   /   무전 전원 복구";
                        board.schedule.Execute(() => { canClose=true; Close(); solved(); }).StartingIn(550);
                    }).Every(12);
                }); buttons[i].AddToClassList("tile");
                badges[i] = Label(buttons[i],"","index-tag");
            }
            board.schedule.Execute(() => {
                if (help || !IsOpen || SlidingPuzzle.IsSolved(puzzle.Tiles)) return;
                help = true;
                if (!moving) refresh();
            }).StartingIn(30000);
            refresh();
            Button(actions, "힌트 보기", () => {
                if (moving || !canClose) return;
                help = true;
                refresh();
            });
            Button(actions, "나중에 풀기", Close);
        }
        public void Journal(HollowCreekRules rules)
        {
            Open("수색 기록", "확보한 문서는 언제든 다시 읽을 수 있습니다.");
            body.AddToClassList("manuscript"); if (rules.profileRead) Button(content, "연구자 프로필", () => Document("연구자 프로필", HollowCreekCampaign.Profile));
            for (int i = 0; i < 4; i++) {
                int note = i;
                if (rules.HasNote(i)) Button(content, "연구일지 " + (i + 1), () => Document("연구일지 " + (note + 1), HollowCreekCampaign.Notes[note]));
            }
            if (rules.notes == 0 && !rules.profileRead) feedback.text = "아직 확보한 문서가 없습니다.";
            Button(actions, "닫기", Close);
        }
        VisualElement dimmer, mission;
        public void AttachStyle(StyleSheet sheet)
        {
            stylesheet = sheet;
            if (sheet && root != null && !root.styleSheets.Contains(sheet)) root.styleSheets.Add(sheet);
        }

        void PauseHome()
        {
            Open("일시정지", "");
            Button(actions, "계속", Close);
            Button(actions, "설정", Options);
            Button(actions, "메인 메뉴", GoToMenu);
        }

        void Options()
        {
            Open("현장 설정", "변경 사항은 즉시 적용됩니다.");
            void Range(string caption, float min, float max, float value, Action<float> apply)
            {
                var row = Element(content, "field-row");
                Label(row, caption, "field-label");
                var slider = new Slider(min,max) { value = value };
                slider.style.flexGrow = 1;
                row.Add(slider);
                var number = Label(row, Mathf.RoundToInt(value*100)+"%", "field-value");
                slider.RegisterValueChangedCallback(evt => {
                    number.text = Mathf.RoundToInt(evt.newValue*100)+"%";
                    apply(evt.newValue);
                });
            }
            void Switch(string caption, bool state, Action<bool> apply)
            {
                var row = Element(content, "field-row");
                Label(row, caption, "field-label");
                var toggle = Button(row, state ? "켜짐" : "꺼짐", () => {});
                toggle.clicked += () => {
                    state = !state;
                    toggle.text = state ? "켜짐" : "꺼짐";
                    apply(state);
                };
            }
            Range("전체 음량",0,1,FestivalMenu.Master,v => {
                FestivalMenu.SetMaster(v,gameObject.scene.name); PlayerPrefs.SetFloat("Festival.Master",v);
            });
            Range("화면 밝기",.35f,1,PlayerPrefs.GetFloat("HC.Brightness",1),v => {
                PlayerPrefs.SetFloat("HC.Brightness",v); Dim(v);
            });
            Range("마우스 감도",.3f,2,PlayerPrefs.GetFloat("HC.Look",1),v => PlayerPrefs.SetFloat("HC.Look",v));
            Switch("수직 동기화",QualitySettings.vSyncCount>0,v => {
                QualitySettings.vSyncCount = v ? 1 : 0; PlayerPrefs.SetInt("HC.Sync",v ? 1 : 0);
            });
            Switch("전체 화면",Screen.fullScreen,v => Screen.fullScreen = v);
            Switch("임무 표시",PlayerPrefs.GetInt("HC.Help",1)!=0,v => {
                PlayerPrefs.SetInt("HC.Help",v ? 1 : 0); ShowMission();
            });
            Button(actions,"저장 후 돌아가기",() => { PlayerPrefs.Save(); PauseHome(); });
        }

        void Dim(float v) => dimmer.style.backgroundColor = new Color(0,0,0,1-v);
        void ShowMission() => mission.style.display = PlayerPrefs.GetInt("HC.Help",1)!=0 ? DisplayStyle.Flex : DisplayStyle.None;
        public void Pause()
        {
            if (IsOpen) { Close(); return; }
            paused = true; Time.timeScale = 0;
            PauseHome();
        }
        // Hand-drawn, split-serif capitals in a 700 x 148 design grid.
        static void DrawLossTitle(MeshGenerationContext context)
        {
            var rect=context.visualElement.contentRect;
            float s=Mathf.Min(rect.width/700f,rect.height/148f);
            if(s<=0)return;
            var pen=context.painter2D;
            void Letter(float x,bool tall,params int[][] shapes){
                float sy=tall?1.24f:.94f;
                foreach(var points in shapes){
                    pen.BeginPath();
                    for(int i=0;i<points.Length;i+=2){
                        var p=rect.center+s*new Vector2(x+points[i]-350,(points[i+1]-50)*sy);
                        if(i==0)pen.MoveTo(p);else pen.LineTo(p);
                    }
                    pen.ClosePath();
                    pen.strokeColor=new Color(.65f,.004f,.012f,.105f);
                    pen.lineWidth=9*s;pen.Stroke();
                    pen.strokeColor=new Color(.9f,.02f,.02f,.24f);
                    pen.lineWidth=3*s;pen.Stroke();
                    pen.fillColor=new Color(.81f,.034f,.045f);
                    pen.Fill(FillRule.OddEven);
                }
            }
            Letter(5,true,new[]{71,1,70,31,55,14,39,10,26,22,22,53,25,80,39,93,52,87,52,60,38,52,82,52,72,60,72,93,65,90,39,103,14,90,3,62,10,47,3,51,8,23,28,3,50,-2,63,6});
            Letter(91,false,new[]{0,100,10,91,36,7,33,0,52,0,76,91,86,100,46,100,55,92,49,70,27,70,21,92,30,100,0,100,29,60,38,27,46,60,29,60});
            Letter(179,false,new[]{0,0,30,0,49,57,66,0,95,0,86,9,86,91,96,100,57,100,66,91,66,37,45,103,23,35,23,90,33,100,0,100,10,91,10,10});
            int[] e={0,0,69,0,70,26,55,11,30,10,30,44,47,44,57,33,57,66,47,55,30,55,30,90,55,89,73,70,68,100,0,100,10,91,10,10};
            Letter(280,false,e);
            Letter(383,true,new[]{42,-3,69,9,81,37,78,74,60,97,41,103,15,91,4,66,5,27,19,8,42,-3,42,8,28,23,25,68,30,84,43,94,55,78,59,33,54,17,42,8});
            Letter(468,false,new[]{0,0,40,0,31,8,47,72,64,9,54,0,85,0,76,10,48,100,34,105,10,10});
            Letter(552,false,e);
            Letter(626,false,new[]{0,0,50,0,69,13,70,39,54,54,70,91,79,100,51,100,35,58,29,58,29,91,38,100,0,100,9,91,9,9,0,0,29,10,29,48,44,46,51,34,49,17,41,10,29,10});
        }

        void DuctLoss()
        {
            canClose=false;
            modal.style.display=DisplayStyle.Flex;
            var black=new VisualElement();
            root.Add(black);
            black.StretchToParentSize();
            black.style.backgroundColor=Color.black;
            black.style.alignItems=Align.Center;
            black.style.justifyContent=Justify.Center;
            var mark=new VisualElement();
            mark.style.width=Length.Percent(43);
            mark.style.height=Length.Percent(24);
            mark.style.opacity=0;
            mark.generateVisualContent+=DrawLossTitle;
            black.Add(mark);
            var menu=Button(black,"메인 메뉴",GoToMenu);
            menu.style.position=Position.Absolute;
            menu.style.right=Length.Percent(4);
            menu.style.bottom=Length.Percent(6);
            menu.style.width=112;menu.style.height=36;
            menu.style.minWidth=0;menu.style.minHeight=0;
            menu.style.paddingTop=menu.style.paddingBottom=0;
            menu.style.paddingLeft=menu.style.paddingRight=0;
            menu.style.fontSize=15;
            menu.style.color=new Color(.81f,.74f,.73f);
            menu.style.backgroundColor=new Color(.08f,.035f,.04f);
            menu.style.borderLeftColor=menu.style.borderRightColor=menu.style.borderTopColor=menu.style.borderBottomColor=new Color(.38f,.11f,.12f);
            menu.style.opacity=0;menu.SetEnabled(false);
            Capture(false);
            StartCoroutine(RevealLoss(mark,menu));
        }

        static System.Collections.IEnumerator RevealLoss(VisualElement mark,Button menu)
        {
            yield return new WaitForSecondsRealtime(2f);
            for(float t=0;t<2.5f;t+=Time.unscaledDeltaTime){
                mark.style.opacity=Mathf.SmoothStep(0,1,t/2.15f);
                menu.style.opacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.7f,2.5f,t));
                if(t>1.85f && !menu.enabledSelf)menu.SetEnabled(true);
                yield return null;
            }
            mark.style.opacity=menu.style.opacity=1;
            menu.SetEnabled(true);
        }

        static void GoToMenu()
        {
            Time.timeScale=1;
            HollowCreekSession.NewGame();
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
        }
        public void EndScreen(bool escaped)
        {
            if(!escaped) DuctLoss();
            else {
                Open("단 한 명의 생존자",
                    "지반이 내려앉고 연구시설이 눈 아래로 사라졌다.\n\n회수한 PROJECT NULL 기록은 기밀로 봉인됐다.\n연구원 N의 생사는 끝내 확인되지 않았다.\n\n무전기 너머로, 뒤틀린 캐럴이 한 번 더 흘렀다.\n— SIGNAL : ZERO RESEARCH COMPLEX / END —", false);
                Button(actions,"메인 메뉴",GoToMenu);
            }
            StartCoroutine(ReturnAfterResult(escaped ? 15f : 10f));
        }

        static System.Collections.IEnumerator ReturnAfterResult(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            GoToMenu();
        }
        public void SetMission(string text) { if (objective.text != text) objective.text = text; }
        AudioSource dial;
        void Dial(int n){
            if(!dial){dial=gameObject.AddComponent<AudioSource>();dial.playOnAwake=false;dial.spatialBlend=0;}
            int key=n==0?10:n-1;
            float low=new[]{697,770,852,941}[key/3],high=new[]{1209,1336,1477}[key%3];
            var data=new float[2205];
            for(int i=0;i<data.Length;i++){
                float t=i*2*Mathf.PI/22050;
                data[i]=.085f*(Mathf.Sin(low*t)+Mathf.Sin(high*t))*Mathf.Clamp01(Mathf.Min(i,2204-i)/110f);
            }
            var tone=AudioClip.Create("Key "+n,data.Length,1,22050,false);
            tone.SetData(data,0);dial.PlayOneShot(tone);Destroy(tone,.3f);
        }
        public void SetPrompt(string text) { prompt.text = text; prompt.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex; }
        public void Subtitle(string text) { subtitle.text = text; subtitle.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex; }
        public void Rescue(float remaining, float total)
        { qteBox.style.display = remaining > 0 ? DisplayStyle.Flex : DisplayStyle.None; qteTimer.value = remaining / total; qte.text = "X  손을 잡으세요!"; }
        public void Flash(float amount) { flash.style.backgroundColor = new Color(.5f, .02f, .015f, Mathf.Clamp01(amount) * .5f); }
        void OnDestroy() { if (paused) Time.timeScale = 1; if (font != null) Destroy(font); }
    }
}

