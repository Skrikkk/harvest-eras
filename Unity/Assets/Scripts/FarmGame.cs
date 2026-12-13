// 261213 AMD#1 · Harvest Eras
using System;
using UnityEngine;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace HarvestEras {
    public sealed class FarmGame : MonoBehaviour {
        const string Prefix="HarvestEras.040.";
        public RiceRules R {get;private set;}
        FarmState s;
        string slot, problem, resetPrompt;
        int mask;
        bool planner;
        float tick;
        Vector2 scroll,plannerScroll;
        GUIStyle title,body,hint,head,primary,secondary,card,muted,bannerText,active;
        Font font;
        readonly List<Texture2D> textures=new List<Texture2D>();
        static long Now(){return DateTime.UtcNow.Ticks/TimeSpan.TicksPerMillisecond;}
        static Color C(string hex){Color c;ColorUtility.TryParseHtmlString("#"+hex,out c);return c;}

        void Awake(){
            var cam=gameObject.AddComponent<Camera>();
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("f6f3e8");cam.orthographic=true;
            Application.runInBackground=true;Application.targetFrameRate=30;
            var asset=Resources.Load<RiceBalance>("RiceBalance");
            if(!asset||asset.rules==null){problem="没有找到 RiceBalance 配置。";return;}
            string data=JsonUtility.ToJson(asset.rules);
            R=JsonUtility.FromJson<RiceRules>(data);problem=R.Error();if(problem!="")return;
            slot=Prefix+Hash128.Compute(data).ToString();
            try{if(PlayerPrefs.HasKey(slot))s=JsonUtility.FromJson<FarmState>(PlayerPrefs.GetString(slot));}
            catch(Exception e){Debug.LogWarning(e.Message);}
            if(s==null||s.stock==null||s.lots==null||s.notes==null||!Enum.IsDefined(typeof(Phase),s.phase))s=new FarmState();
            tick=Time.realtimeSinceStartup+R.autoSeconds;
            if(s.pinned)Pin(true);
        }
        void Save(){
            if(s==null||string.IsNullOrEmpty(slot))return;
            PlayerPrefs.SetString(slot,JsonUtility.ToJson(s)); PlayerPrefs.Save();
        }
        void OnApplicationQuit(){Save();}
        #if UNITY_EDITOR
        public void Preview(RiceRules draft){
            if(draft.Error()!="")return;
            R=JsonUtility.FromJson<RiceRules>(JsonUtility.ToJson(draft));
            slot=null;mask=0;planner=true;s=new FarmState();problem="";
            s.Note("预览模式 · 本轮不写入存档。退出播放恢复正式配置。");
        }
#endif
        void OnDestroy(){foreach(var t in textures)if(t)Destroy(t);if(font)Destroy(font);}
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)] struct LastInput {public uint size,time;}
        [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref LastInput input);
        [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,uint flags);
        void Pin(bool value){
            using(var p=System.Diagnostics.Process.GetCurrentProcess()){
                if(SetWindowPos(p.MainWindowHandle,new IntPtr(value?-1:-2),0,0,0,0,0x13))s.pinned=value;
            }
        }
        bool Active(){
            var input=new LastInput{size=8};
            return GetLastInputInfo(ref input)&&unchecked((uint)Environment.TickCount-input.time)<R.idleSeconds*1000u;
        }
#else
        void Pin(bool value){}
#endif
        void Update(){
            if(s==null||planner||!string.IsNullOrEmpty(resetPrompt))return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(s.autoWork&&!Application.isFocused&&Time.realtimeSinceStartup>=tick){
                tick=Time.realtimeSinceStartup+R.autoSeconds;
                if(Active()&&s.Act(R,Op.Work,Now())) Save();
            }
#endif
        }
        Texture2D Pixel(string hex){
            var tex=new Texture2D(1,1);tex.SetPixel(0,0,C(hex));tex.Apply();textures.Add(tex);return tex;
        }
        GUIStyle Text(int size,string ink,bool bold=false){
            var style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true,
                fontStyle=bold?FontStyle.Bold:FontStyle.Normal,margin=new RectOffset(4,4,4,4),richText=false};
            style.normal.textColor=C(ink);return style;
        }
        GUIStyle ButtonStyle(string bg,string fg,string over){
            var a=Text(16,fg,true);a.normal.background=Pixel(bg);a.hover.background=Pixel(over);
            a.hover.textColor=C(fg);a.active.background=a.hover.background;a.active.textColor=C(fg);
            a.padding=new RectOffset(14,14,11,11);a.alignment=TextAnchor.MiddleCenter;
            a.stretchWidth=true;return a;
        }
        void Styles(){
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","PingFang SC","Noto Sans CJK SC","Arial"},18);
            title=Text(27,"203f35",true);head=Text(20,"235745",true);body=Text(16,"243f36");hint=Text(14,"526558");
            bannerText=Text(15,"ffffff",true);bannerText.alignment=TextAnchor.MiddleCenter;
            primary=ButtonStyle("235f4c","ffffff","347a63");secondary=ButtonStyle("e5ebdc","244c3f","d5e3cc");
            muted=ButtonStyle("f1f0e9","858b80","f1f0e9");active=ButtonStyle("f3cf7e","4e3919","efc064");
            card=new GUIStyle{padding=new RectOffset(16,16,13,13),margin=new RectOffset(5,5,6,6)};
            card.normal.background=Pixel("fffdf7");
        }
        void RectFill(Rect rect,Color color){Color old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
        void Landscape(){
            Rect r=GUILayoutUtility.GetRect(100, s.compact?46:112,GUILayout.ExpandWidth(true));
            if(Event.current.type!=EventType.Repaint)return;
            RectFill(r,C("bedad1"));
            if(!s.compact){
                var sun=C("ffefb0");var far=C("83ab8b");var near=C("497e5e");
                var yellow=C("dcc266");var wet=C("92bca8");
                for(int i=-21;i<=21;i++){
                    float y=Mathf.Sqrt(441-i*i);
                    RectFill(new Rect(r.x+r.width*.78f+i,r.y+34-y,1.1f,2*y),sun);
                }
                for(float x=0;x<r.width;x+=3){
                    float h=68+Mathf.Sin(x*.014f)*10+Mathf.Cos(x*.022f)*9;
                    RectFill(new Rect(r.x+x,r.y+h-15,3,r.height-h+15),far);
                    h=70+Mathf.Cos(x*.018f)*8;
                    RectFill(new Rect(r.x+x,r.y+h,3,r.height-h),near);
                }
                for(int i=0;i<3;i++){
                    RectFill(new Rect(r.x,r.y+80+11*i,r.width,9),i==1?wet:yellow);
                    for(float x=0;x<r.width;x+=120)RectFill(new Rect(r.x+x+9*i,r.y+80+i*11,6,10),near);
                }
            }
            var p=new Rect(r.x+10,r.y+7,Mathf.Min(380,r.width-14),32);
            RectFill(p,C("255746"));
            GUI.Label(p,s.phase<Phase.Three?"火山脚下   /   原始聚落":s.phase==Phase.Three?"古代   /   三系试验田":
                "第 "+(1+s.cycle/4)+" 年 "+RiceRules.Seasons[s.cycle%4]+"季   /   "+RiceRules.Places[s.region],bannerText);
        }
        bool Button(string name,bool on=false){return GUILayout.Button(name,on?primary:secondary);}
        void Action(Op op,string text,int arg=0,bool main=false){
            bool ok=s.Can(R,op,Now(),arg);
            GUI.enabled=ok;
            bool clicked=GUILayout.Button(text,ok?(main?primary:secondary):muted);
            GUI.enabled=true;
            if(clicked&&s.Act(R,op,Now(),arg)){Save();GUIUtility.ExitGUI();}
        }
        void Message(string text){GUILayout.Label(text,body);}
        void Hint(string text){GUILayout.Label(text,hint);}
        void Heading(string text){GUILayout.Label(text,head);}
        void Timer(int seconds){
            float left=Mathf.Max(0,(s.ready-Now())/1000f);
            Message(left>0?"距离成熟还有 "+Mathf.CeilToInt(left)+" 秒":"可以收获了");
            var bar=GUILayoutUtility.GetRect(10,7,GUILayout.ExpandWidth(true));
            RectFill(bar,C("dedfce"));bar.width*=Mathf.Clamp01(1-left/seconds);RectFill(bar,C("ca9839"));
        }
        void Tutorial(){
            Message("山地稻    产量 "+R.mountainYield+"    耐旱 "+R.mountainDry+"    第 "+R.mountainDay+" 天开花");
            Message("河边稻    产量 "+R.bankYield+"    耐旱 "+R.bankDry+"    第 "+R.bankDay+" 天开花");
            Hint("两株花期匹配。移到相邻试验格，再切换做工方式。");
            GUILayout.BeginHorizontal();Action(Op.Move,s.layout?"恢复原位":"调整到相邻格");Action(Op.Switch,s.pollinate?"切回拾贝壳":"切换为授粉");GUILayout.EndHorizontal();
            int n=s.jobs/R.workPerStep;
            if(n<4)Action(Op.Work,s.pollinate?(n+1)+" / 4    "+RiceRules.Steps[n]+"   "+(s.jobs%R.workPerStep)+"/"+R.workPerStep:"拾贝壳",0,true);
            else Action(Op.Sample,"登记双亲并收种",0,true);
        }
        void Three(){
            Message("母本 "+s.parents+" 批    /    杂交种 "+s.Bags()+" 袋");
            Hint("保持系用于繁殖母本，恢复系决定杂交种的数量与成熟时间。");
            GUILayout.BeginHorizontal();
            for(int i=0;i<2;i++)Action(Op.Select,RiceRules.Lines[i]+"   "+(R.Seeds(i)+(s.mud?R.mudBonus:0))+" 袋 · "+R.Seconds(i)+" 秒",i,i==s.line);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();Action(Op.Maintain,"繁殖母本 +"+R.maintain+" 批");
            Action(Op.Make,"用 "+R.costThree+" 批制种",0,true);GUILayout.EndHorizontal();
            if(s.ready!=0){Timer(s.plantSeconds);Action(Op.Sell,"第 "+s.plantNumber+" 批卖粮 +"+R.sale+" 铜钱",0,true);}
            for(int i=0;i<s.lots.Count;i++){
                Lot b=s.lots[i];if(b.left>0)Action(Op.Plant,"第 "+b.number+" 批   "+RiceRules.Lines[b.line]+"   播 1 袋  /  余 "+(b.left-1)+" 袋",i);
            }
            Hint((s.early?"已达成":"早市")+"   成熟 ≤ "+R.early+" 秒      "+(s.store?"已达成":"扩田")+"   同批余种 ≥ "+R.keep+" 袋");
            Action(Op.Work,"为田主做工 +"+R.wage+" 铜钱");
            Hint("完成制种后可前进。进入两系阶段将结束本季生产田。");
            Action(Op.Two,"花 "+R.unlock+" 铜钱进入两系试验",0,true);
        }
        string TaskName(Climate c){return c==Climate.Cool?"繁殖 +"+R.increase+" 批":c==Climate.Warm?"制种 "+R.costTwo+" 批 → "+R.bags+" 袋":"休耕";}
        void Two(){
            Message("母本 "+s.stock.mothers+" 批    /    杂交种 "+s.stock.seeds+" 袋");
            GUILayout.BeginHorizontal();
            for(int i=0;i<2;i++){
                string txt=(s.used&(1<<i))!=0?"本季已收":TaskName(R.Weather(i,s.cycle));
                Action(Op.Field,RiceRules.Places[i]+"\n"+txt,i,i==s.region);
            }
            GUILayout.EndHorizontal();
            Hint("下一季 · "+RiceRules.Seasons[(s.cycle+1)%4]+"    "+RiceRules.Places[s.region]+"   "+TaskName(R.Weather(s.region,s.cycle+1)));
            GUILayout.BeginHorizontal();Action(Op.Use,TaskName(R.Weather(s.region,s.cycle)),0,true);Action(Op.Next,"快进到下一季");GUILayout.EndHorizontal();
            Action(Op.Deliver,"交付 "+R.standard+" 袋，换取零件");
            Hint(s.cycle>=R.deadline?"丰仓已过期，仍可完成主线。":"丰仓 · 首年"+RiceRules.Seasons[R.deadline-1]+"末前保留 "+R.reserve+" 批母本");
            Action(Op.Bulk,"交付 "+R.bulk+" 袋并留种",0,true);
        }
        void Stage(){
            Heading("0"+(1+(int)s.phase)+"    "+RiceRules.Phases[(int)s.phase]);
            switch(s.phase){
                case Phase.Shells:
                    Message(s.cash>=R.findSeed?"发现了一枚未知种子。":"在浅滩拾取贝壳，寻找第一枚种子。");
                    Action(Op.Work,"拾贝壳 +"+R.pickup,0,true);Action(Op.Tools,"用 "+R.tools+" 贝壳换工具");break;
                case Phase.Planting:
                    if(s.ready==0)Action(Op.Sow,"播下未知种子",0,true);
                    else{Timer(R.firstSeconds);Action(Op.Harvest,"收获并交换 +"+R.firstIncome+" 贝壳",0,true);}break;
                case Phase.Scan:Message("第一株已经收获，查看它的属性。");Action(Op.Scan,"用 "+R.scan+" 贝壳解锁属性",0,true);break;
                case Phase.Tutorial:Tutorial();break;
                case Phase.Portal:
                    Message("聚落需要更多种子。修复穿越器，到古代寻找批量制种的方法。");
                    Action(Op.Work,"拾贝壳 +"+R.pickup);Action(Op.Mud,s.mud?"已有火山泥":R.mudCost+" 贝壳换火山泥 · 首批 +"+R.mudBonus+" 袋");
                    Hint("扣除穿越费用后，每 "+R.exchange+" 贝壳兑换 1 铜钱，余数舍去。");
                    Action(Op.Jump,"花 "+R.jump+" 贝壳修复穿越器",0,true);break;
                case Phase.Three:Three();break;
                case Phase.Two:Two();break;
                case Phase.Complete:
                    Message("交付 "+s.delivered+" 袋，剩余 "+s.stock.seeds+" 袋种子与 "+s.stock.mothers+" 批母本。");
                    Message("穿越器零件已装好。可试排其他收种路线，或重开本轮。");break;
            }
        }
        void Ledger(){
            Heading("田间手记");
            if(s.phase>=Phase.Portal)Message("山地稻 × 河边稻");
            if(s.phase>=Phase.Three)Message("印章   "+(s.early?"早市  ":"")+(s.store?"扩田  ":"")+(s.bulk?"丰仓":""));
            foreach(string text in s.notes)Hint(text);
        }
        void Planner(){
            var p=new Plan(R,mask);
            Heading("稻田试排    /    首年"+RiceRules.Seasons[R.deadline-1]+"末前");
            Hint("从 "+R.starting+" 批母本开始。每季先处理凉谷，再处理暖岸。不改变主线库存。");
            for(int t=0;t<R.deadline;t++){
                Message(RiceRules.Seasons[t]+"末     母本 "+p.mothers[t]+" 批     种子 "+p.seeds[t]+" 袋");
                GUILayout.BeginHorizontal();
                for(int j=0;j<2;j++){
                    int bit=1<<(2*t+j);var c=R.Weather(j,t);
                    bool on=(mask&bit)!=0;
                    if(Button(RiceRules.Places[j]+"   "+TaskName(c)+(on?" · "+p.actions[2*t+j]:""),on)){
                        mask^=bit;GUIUtility.ExitGUI();
                    }
                }
                GUILayout.EndHorizontal();
            }
            Heading(p.rich?"丰仓达标":p.stock.seeds>=R.standard?"达到主线交付量":"还需 "+(R.standard-p.stock.seeds)+" 袋");
            Hint("丰仓需 "+R.bulk+" 袋，留 "+R.reserve+" 批母本。未执行 "+p.blocked+" 块。");
            if(Button("清空试排"))mask=0;
        }
        void OnGUI(){
            if(problem!=null&&problem!=""){GUI.Label(new Rect(12,12,700,80),problem);return;}
            if(s==null)return;
            if(title==null)Styles();
            var ev=Event.current;
            if(ev.type==EventType.KeyDown&&ev.keyCode==KeyCode.Space&&!planner&&resetPrompt==null){
                if(s.Act(R,Op.Work,Now()))Save();ev.Use();
            }
            float scale=Mathf.Clamp(Screen.width/860f,.66f,1.35f);
            float width=Screen.width/scale,height=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUILayout.BeginArea(new Rect(14,10,width-28,height-20));
            GUILayout.BeginHorizontal();GUILayout.Label(slot==null?"拾穗纪 · 预览":"拾穗纪",title);
            GUILayout.FlexibleSpace();GUILayout.Label(s.cash+(s.phase<Phase.Three?" 贝壳":" 铜钱"),head);
            if(Button(planner?"返回稻田":"稻田试排",planner)){planner=!planner;resetPrompt=null;GUIUtility.ExitGUI();}
            GUILayout.EndHorizontal();
            Vector2 pos=GUILayout.BeginScrollView(planner?plannerScroll:scroll);
            if(planner)plannerScroll=pos;else scroll=pos;
            if(planner){GUILayout.BeginVertical(card);Planner();GUILayout.EndVertical();}
            else{
                Landscape();
                GUILayout.BeginHorizontal();GUILayout.BeginVertical(card,GUILayout.ExpandWidth(true));Stage();GUILayout.EndVertical();
                if(!s.compact&&width>=770){GUILayout.BeginVertical(card,GUILayout.Width(width*.28f));Ledger();GUILayout.EndVertical();}
                GUILayout.EndHorizontal();
                if(s.compact||width<770)Hint(s.notes[0]);
                GUILayout.BeginHorizontal();
                if(Button(s.compact?"展开":"紧凑模式")){s.compact=!s.compact;Save();GUIUtility.ExitGUI();}
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(Button(s.pinned?"取消置顶":"置顶",s.pinned)){Pin(!s.pinned);Save();}
                if(Button(s.autoWork?"自动做工中":"后台做工",s.autoWork)){s.autoWork=!s.autoWork;Save();}
#endif
                if(Button("重开"))resetPrompt="确定清空本轮进度？";
                GUILayout.EndHorizontal();
                if(resetPrompt!=null){
                    Message(resetPrompt);GUILayout.BeginHorizontal();
                    if(Button("取消"))resetPrompt=null;
                    if(Button("确认重开")){s=new FarmState();Pin(false);mask=0;resetPrompt=null;scroll=Vector2.zero;Save();GUIUtility.ExitGUI();}
                    GUILayout.EndHorizontal();
                }
                Hint((slot==null?"调参预览 · 不写入存档    /    ":"空格做工    /    自动保存    /    ")+(s.autoWork?"切到其他窗口后，每 "+R.autoSeconds+" 秒检查一次活跃状态":"后台做工默认关闭"));
            }
            GUILayout.EndScrollView();GUILayout.EndArea();
        }
    }
}
