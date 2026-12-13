// 261213 AMD#1
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace HarvestEras.EditorTools {
    [CustomEditor(typeof(RiceBalance))]
    public sealed class RiceInspector:UnityEditor.Editor {
        public override void OnInspectorGUI(){
            var profile=(RiceBalance)target;
            EditorGUILayout.HelpBox("方案在数值工作台中编辑。预览、对照、保存副本都不会直接覆盖运行配置。",MessageType.Info);
            if(GUILayout.Button("打开数值工作台"))RiceWorkbench.OpenProfile(profile);
            using(new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(serializedObject.FindProperty("rules"),true);
        }
    }

    public sealed class RiceWorkbench:EditorWindow {
        public const string AssetPath="Assets/Resources/RiceBalance.asset";
        public const string ScenePath="Assets/Scenes/Farm.unity";
        static readonly string[] Weather={"凉 · 繁殖","暖 · 制种","休耕"};
        static readonly Color Green=new Color(.18f,.62f,.47f), Gold=new Color(.92f,.62f,.21f);
        [SerializeField] RiceRules draft;
        [SerializeField] RiceRules basis;
        [SerializeField] int tab,selected=7;
        [SerializeField] Vector2 settings,results;
        [SerializeField] bool onlyRich,editsOnly;
        [SerializeField] string basisName="运行配置";
        [NonSerialized] string cached;
        [NonSerialized] Plan[] plans;
        [NonSerialized] int good,normal,blocked,baselineGood;
        [NonSerialized] string warning;
        static RiceBalance Live(){return AssetDatabase.LoadAssetAtPath<RiceBalance>(AssetPath);}
        static RiceRules Clone(RiceRules r){return JsonUtility.FromJson<RiceRules>(JsonUtility.ToJson(r));}
        [MenuItem("Tools/拾穗纪/数值工作台 %&r")]
        static void Open(){var w=GetWindow<RiceWorkbench>("拾穗纪 · 数值工作台");w.minSize=new Vector2(860,520);w.Show();}
        public static void OpenProfile(RiceBalance p){
            Open();var w=GetWindow<RiceWorkbench>();w.Load(p,false);
        }
        void OnEnable(){
            minSize=new Vector2(860,520);
            if(draft==null)draft=Live()?Clone(Live().rules):new RiceRules();
            if(basis==null)basis=Clone(draft);
            Undo.undoRedoPerformed+=Refresh;
        }
        void OnDisable(){Undo.undoRedoPerformed-=Refresh;}
        void Refresh(){cached=null;Repaint();}
        void Change(string label){Undo.RecordObject(this,label);cached=null;}
        void Load(RiceBalance p,bool reference){
            if(!p||p.rules==null)return;
            if(reference&&p.rules.Error()!=""){ShowNotification(new GUIContent(p.rules.Error()));return;}
            Change("读取方案");
            if(reference){basis=Clone(p.rules);basisName=p.name;}
            else draft=Clone(p.rules);
            GUI.FocusControl(null);Refresh();
        }
        void Rebuild(){
            string key=JsonUtility.ToJson(draft)+JsonUtility.ToJson(basis);
            if(cached==key&&plans!=null)return;
            cached=key;good=normal=blocked=0;
            plans=new Plan[Plan.Limit(draft)];
            for(int i=0;i<plans.Length;i++){
                var p=plans[i]=new Plan(draft,i);
                if(p.rich)good++;
                if(p.stock.seeds>=draft.standard)normal++;
                if(p.blocked>0)blocked++;
            }
            selected=Mathf.Clamp(selected,0,plans.Length-1);
            baselineGood=Plan.Count(basis);
            warning=draft.Warning();
        }
        void Save(bool publish){
            string err=draft.Error();
            if(err!=""){ShowNotification(new GUIContent(err));return;}
            if(publish){
                var live=Live();
                if(!live){Debug.LogError("运行配置丢失，请还原 "+AssetPath);return;}
                if(!EditorUtility.DisplayDialog("应用运行配置","将写入 "+AssetPath+"。新配置使用独立存档。\n"+draft.Warning(),"应用","取消"))return;
                Undo.RecordObject(live,"应用数值配置");
                live.rules=Clone(draft);EditorUtility.SetDirty(live);AssetDatabase.SaveAssets();
                ShowNotification(new GUIContent("已应用，下次进入播放模式生效"));
            }else{
                const string folder="Assets/BalanceProfiles";
                if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets","BalanceProfiles");
                string path=EditorUtility.SaveFilePanelInProject("保存方案副本","RiceProfile","asset","另存到 Resources 以外的目录",folder);
                if(string.IsNullOrEmpty(path))return;
                if(path.ToLowerInvariant().Contains("/resources/")||File.Exists(path)){
                    EditorUtility.DisplayDialog("请选择新文件","副本不能放进 Resources 或覆盖已有资产。","返回");return;
                }
                var p=CreateInstance<RiceBalance>();p.rules=Clone(draft);
                AssetDatabase.CreateAsset(p,path);AssetDatabase.SaveAssets();EditorGUIUtility.PingObject(p);
            }
        }
        [SerializeField] bool showSweep;
        [SerializeField] int sweepKey,step=1;
        string sweepCache, sweepData;
        void Sweep(){
            showSweep=EditorGUILayout.Foldout(showSweep,"单参数扫描 · 草稿前后各三档",true);
            if(!showSweep)return;
            EditorGUILayout.BeginHorizontal();
            string[] labels=new string[RiceTable.Keys.Length];
            for(int i=0;i<labels.Length;i++)labels[i]=RiceRules.Meta(RiceTable.Parameter(i)).label;
            sweepKey=EditorGUILayout.Popup(sweepKey,labels);
            GUILayout.Label("步长",GUILayout.Width(35));
            step=Mathf.Clamp(EditorGUILayout.IntField(step,GUILayout.Width(60)),1,10000);
            EditorGUILayout.EndHorizontal();
            string key=cached+"|"+sweepKey+"|"+step;
            if(key!=sweepCache){sweepData=RiceTable.Sensitivity(draft,sweepKey,step);sweepCache=key;}
            GUILayout.Label("取值     主线 / 组合     丰仓 / 组合     最大袋数",EditorStyles.miniBoldLabel);
            foreach(string row in sweepData.Split('\n')){
                if(!row.StartsWith(RiceTable.Keys[sweepKey]+","))continue;
                string[] x=row.Trim().Split(',');
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(x[1],GUILayout.Width(55));
                GUILayout.Label(x[3]+" / "+x[2],GUILayout.Width(92));
                GUILayout.Label(x[4]+" / "+x[2],GUILayout.Width(95));
                GUILayout.Label(x[5]);
                if(GUILayout.Button("试用",GUILayout.Width(52))){
                    Change("采用扫描值");RiceTable.Parameter(sweepKey).SetValue(draft,int.Parse(x[1]));GUIUtility.ExitGUI();
                }
                EditorGUILayout.EndHorizontal();
            }
            HintScan();
        }
        void HintScan(){
            GUILayout.Label("仅列有效值。切换期限会改变组合数。",EditorStyles.miniLabel);
            if(GUILayout.Button("导出扫描表")){
                string path=EditorUtility.SaveFilePanel("扫描结果","","RiceSweep.csv","csv");
                if(path!="")File.WriteAllText(path,sweepData,new UTF8Encoding(true));
            }
        }
        void Import(){
            string path=EditorUtility.OpenFilePanel("读取参数 CSV","","csv");if(path=="")return;
            try{
                var candidate=RiceTable.Parse(File.ReadAllLines(path,Encoding.UTF8));
                Change("导入 CSV");draft=candidate;GUI.FocusControl(null);Refresh();
            }catch(Exception e){EditorUtility.DisplayDialog("导入未生效",e.Message,"返回");}
        }
        void Export(){
            string path=EditorUtility.SaveFilePanel("导出排程和参数","","RicePlans.csv","csv");
            if(path=="")return;
            string param=Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-参数.csv");
            if(File.Exists(param)&&!EditorUtility.DisplayDialog("确认替换",param,"替换","取消"))return;
            var lines=new StringBuilder(Plan.Header(draft)).AppendLine();
            foreach(var p in plans)lines.AppendLine(p.Row());
            string attrs=RiceTable.Parameters(basis,draft);
            File.WriteAllText(path,lines.ToString(),new UTF8Encoding(true));
            File.WriteAllText(param,attrs.ToString(),new UTF8Encoding(true));
            EditorUtility.RevealInFinder(path);
        }
        void Toolbar(){
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("稻田  /  方案",EditorStyles.boldLabel,GUILayout.Width(96));
            var profile=(RiceBalance)EditorGUILayout.ObjectField(null,typeof(RiceBalance),false,GUILayout.Width(135));
            if(profile)Load(profile,false);
            if(GUILayout.Button("读取运行值",EditorStyles.toolbarButton))Load(Live(),false);
            if(GUILayout.Button("原版默认值",EditorStyles.toolbarButton)){Change("恢复原版");draft=new RiceRules();GUI.FocusControl(null);}
            if(GUILayout.Button("草稿设为基线",EditorStyles.toolbarButton)){
                if(draft.Error()==""){Change("设定基线");basis=Clone(draft);basisName="草稿快照";}else ShowNotification(new GUIContent(draft.Error()));
            }
            if(GUILayout.Button("运行值作基线",EditorStyles.toolbarButton))Load(Live(),true);
            GUILayout.FlexibleSpace();
            if(GUILayout.Button("保存副本",EditorStyles.toolbarButton))Save(false);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)){
                if(GUILayout.Button("应用到游戏",EditorStyles.toolbarButton))Save(true);
            }
            EditorGUILayout.EndHorizontal();
        }
        void Inputs(){
            EditorGUILayout.BeginVertical(GUILayout.Width(Mathf.Clamp(position.width*.36f,325,430)));
            GUILayout.Label("参数草稿     /     对照："+basisName,EditorStyles.boldLabel);
            int group=GUILayout.SelectionGrid(tab,RiceRules.Groups,3,GUILayout.Height(50));
            if(group!=tab){tab=group;settings=Vector2.zero;GUI.FocusControl(null);}
            if(GUILayout.Button("从参数 CSV 读取草稿"))Import();
            editsOnly=EditorGUILayout.ToggleLeft("只显示与基线不同的参数",editsOnly);
            settings=EditorGUILayout.BeginScrollView(settings);
            foreach(var f in RiceRules.Fields){
                var m=RiceRules.Meta(f);if(m.group!=tab)continue;
                int value=Convert.ToInt32(f.GetValue(draft)),old=Convert.ToInt32(f.GetValue(basis));
                if(editsOnly&&value==old)continue;
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(new GUIContent(m.label,f.Name+(f.FieldType.IsEnum?"":" · "+m.min+"–"+m.max)),GUILayout.Width(178));
                int next=f.FieldType.IsEnum?EditorGUILayout.Popup(value,Weather,GUILayout.MinWidth(76)):EditorGUILayout.IntField(value,GUILayout.MinWidth(65));
                if(next!=value){
                    Change("修改 "+m.label);
                    if(f.FieldType.IsEnum)f.SetValue(draft,(Climate)next);else f.SetValue(draft,next);
                }
                using(new EditorGUI.DisabledScope(old==value)){
                    if(GUILayout.Button(new GUIContent(old==value?"—":"↶ "+old,"恢复此项基线"),GUILayout.Width(56))){
                        Change("还原 "+m.label);f.SetValue(draft,f.GetValue(basis));GUI.FocusControl(null);
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
            GUILayout.Space(10);
            string[] notes={
                "兑换余数舍去。首收加上换工具后的结余必须足够购买属性工具。",
                "产量、耐旱是教学展示评级，不参与三系产量。花期必须落在允许差内。",
                "火山泥只作用于首次制种。播种消耗同批 1 袋，扩田要求在卖粮时核算同批余量。",
                "凉季增加母本，暖季消耗母本。每地每季限一次。主线允许跨年。",
                "试排按凉谷、暖岸顺序结算。选中休耕田或母本不足时跳过，并计入未执行田块。",
                "期限按春季起算，1 至 4 季。早市看品种成熟秒数，后台做工只在 Windows 独立版生效。"};
            EditorGUILayout.HelpBox(notes[tab],MessageType.Info);
            EditorGUILayout.EndScrollView();EditorGUILayout.EndVertical();
        }
        void Chart(Plan p){
            Rect a=GUILayoutUtility.GetRect(100,122,GUILayout.ExpandWidth(true));
            if(Event.current.type!=EventType.Repaint)return;
            EditorGUI.DrawRect(a,new Color(.10f,.16f,.15f));
            float cell=a.width/(draft.deadline+1);
            int maxM=Math.Max(1,draft.starting),maxS=draft.bulk;
            foreach(int n in p.mothers)maxM=Math.Max(maxM,n);
            foreach(int n in p.seeds)maxS=Math.Max(maxS,n);
            for(int i=0;i<=draft.deadline;i++){
                int m=i==0?draft.starting:p.mothers[i-1],s=i==0?0:p.seeds[i-1];
                float x=a.x+(i+.5f)*cell,y=a.y+95;
                float h=66f*m/maxM,g=66f*s/maxS;
                EditorGUI.DrawRect(new Rect(x-30,y-h,25,h),Green);EditorGUI.DrawRect(new Rect(x+4,y-g,25,g),Gold);
                GUI.Label(new Rect(x-33,y-h-20,45,19),m+" 批",EditorStyles.whiteMiniLabel);
                GUI.Label(new Rect(x+3,y-g-20,60,19),s+" 袋",EditorStyles.whiteMiniLabel);
                GUI.Label(new Rect(x-19,y+2,75,20),i==0?"春初":RiceRules.Seasons[i-1]+"末",EditorStyles.whiteLabel);
            }
        }
        void Output(){
            EditorGUILayout.BeginVertical();
            results=EditorGUILayout.BeginScrollView(results);
            var error=draft.Error();
            if(error!="")EditorGUILayout.HelpBox("无法应用："+error,MessageType.Error);
            else{
                Rebuild();
                GUILayout.Label("两系试排    /    主线与留种",EditorStyles.boldLabel);
                GUILayout.Label("主线可交付 "+normal+" / "+plans.Length+"      丰仓达标 "+good+" / "+plans.Length+
                    "      基线丰仓 "+baselineGood+" / "+Plan.Limit(basis));
                if(warning!="")EditorGUILayout.HelpBox(warning,MessageType.Warning);
                var p=plans[selected];
                GUILayout.Label("方案 "+selected+"    母本与种子分别缩放 · 交付前库存",EditorStyles.miniLabel);
                Chart(p);
                GUILayout.Label(p.rich?"丰仓达标，交付后留 "+p.stock.mothers+" 批母本":"距丰仓还差 "+Math.Max(0,draft.bulk-p.stock.seeds)+" 袋，"+Math.Max(0,draft.reserve-p.stock.mothers)+" 批母本");
                GUILayout.Label("三系试算    /    一批制种，播一袋，不使用火山泥",EditorStyles.boldLabel);
                for(int i=0;i<2;i++){
                    int left=draft.Seeds(i)-1;
                    GUILayout.Label(RiceRules.Lines[i]+"    "+draft.Seconds(i)+" 秒成熟    余 "+left+" 袋    "+
                        (draft.Seconds(i)<=draft.early?"早市达标":"早市未达")+"    "+(left>=draft.keep?"扩田达标":"扩田未达"));
                }
                GUILayout.Label("卖粮 "+draft.sale+" 铜钱，解锁 "+draft.unlock+" 铜钱，差额 "+(draft.sale-draft.unlock)+" 铜钱");
                EditorGUILayout.BeginHorizontal();
                onlyRich=GUILayout.Toggle(onlyRich,"只看丰仓");
                if(GUILayout.Button("导出全部 CSV"))Export();
                using(new EditorGUI.DisabledScope(!EditorApplication.isPlaying)){
                    if(GUILayout.Button("播放中试用草稿")){
                        var g=UnityEngine.Object.FindObjectOfType<FarmGame>();
                        if(g&&EditorUtility.DisplayDialog("试用草稿","开始独立预览，正式存档不变。退出播放恢复。","预览","取消"))g.Preview(draft);
                    }
                }
                EditorGUILayout.EndHorizontal();
                Sweep();
                GUILayout.Label("每季按凉谷 / 暖岸排列。闲 = 闲置，繁 = 繁殖，制 = 制种，缺 = 缺母本。",EditorStyles.wordWrappedMiniLabel);
                for(int i=0;i<plans.Length;i++){
                    var row=plans[i];if(onlyRich&&!row.rich)continue;
                    var label=new StringBuilder(i.ToString("000")+"    ");
                    for(int j=0;j<row.actions.Length;j++){
                        if(j%2==0)label.Append("  "+RiceRules.Seasons[j/2]+" ");
                        label.Append(row.actions[j][0]);
                    }
                    label.Append("     "+row.stock.mothers+" 批    "+row.stock.seeds+" 袋    "+(row.rich?"丰仓":row.stock.seeds>=draft.standard?"主线":"不足"));
                    var oldColor=GUI.backgroundColor;if(selected==i)GUI.backgroundColor=Green;
                    if(GUILayout.Button(label.ToString(),GUILayout.Height(23)))selected=i;
                    GUI.backgroundColor=oldColor;
                }
                GUILayout.Label("含未执行田块的安排 "+blocked+" 种。方案占比不代表玩家概率。",EditorStyles.wordWrappedMiniLabel);
            }
            EditorGUILayout.EndScrollView();EditorGUILayout.EndVertical();
        }
        void OnGUI(){
            Toolbar();EditorGUILayout.BeginHorizontal();Inputs();Output();EditorGUILayout.EndHorizontal();
        }
    }
    public sealed class RiceBuild:IPreprocessBuildWithReport {
        public int callbackOrder {get{return 0;}}
        public void OnPreprocessBuild(BuildReport report){Validate();}
        [MenuItem("Tools/拾穗纪/检查运行配置")]
        public static void Validate(){
            var asset=AssetDatabase.LoadAssetAtPath<RiceBalance>(RiceWorkbench.AssetPath);
            if(!asset||asset.rules==null)throw new BuildFailedException("缺少 RiceBalance.asset");
            string err=asset.rules.Error();if(err!="")throw new BuildFailedException(err);
            string warning=asset.rules.Warning();if(warning!="")Debug.LogWarning(warning);
            Debug.Log("拾穗纪：丰仓 "+Plan.Count(asset.rules)+" / "+Plan.Limit(asset.rules));
        }
        [MenuItem("Tools/拾穗纪/工程自检")]
        public static void CheckProject(){
            Validate();
            var p=Resources.Load<RiceBalance>("RiceBalance");
            if(!p || p!=AssetDatabase.LoadAssetAtPath<RiceBalance>(RiceWorkbench.AssetPath))
                throw new BuildFailedException("Resources 配置与工作台不一致。");
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new BuildFailedException("请退出播放再检查场景。");
            var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(RiceWorkbench.ScenePath);
            bool alreadyOpen=scene.IsValid() && scene.isLoaded;
            if(!alreadyOpen)scene=EditorSceneManager.OpenScene(RiceWorkbench.ScenePath,OpenSceneMode.Additive);
            try{
                int n=0;
                foreach(var root in scene.GetRootGameObjects()) n+=root.GetComponentsInChildren<FarmGame>(true).Length;
                if(n!=1)throw new BuildFailedException("Farm 场景应只有一个 FarmGame。");
            }finally{if(!alreadyOpen)EditorSceneManager.CloseScene(scene,true);}
            var original=new RiceRules();
            var csv=File.ReadAllLines("Verification/Original031.csv",Encoding.UTF8);
            for(int i=0;i<16;i++){
                if(new Plan(original,i).Row()!=csv[i+1])throw new BuildFailedException("排程与原始记录不符："+i);
            }
            var test=new FarmState{phase=Phase.Three};
            test.Act(original,Op.Maintain,1000);test.Act(original,Op.Make,1000);
            var copy=JsonUtility.FromJson<FarmState>(JsonUtility.ToJson(test));
            if(copy.Bags()!=4 || copy.lots[0].number!=1)throw new BuildFailedException("存档往返失败。");
            Debug.Log("HarvestEras: scene, configuration, save round trip and 16 baseline plans passed.");
        }
        [MenuItem("Tools/拾穗纪/打开稻田场景")]
        public static void Scene(){
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(RiceWorkbench.ScenePath);
        }
        [MenuItem("Tools/拾穗纪/构建 Windows x64")]
        public static void Windows(){
            CheckProject();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("请安装 Windows Build Support。");
            PlayerSettings.companyName="HarvestEras";PlayerSettings.productName="Harvest Eras";
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
            PlayerSettings.defaultScreenWidth=1060;PlayerSettings.defaultScreenHeight=790;
            PlayerSettings.bundleVersion="0.4.0";
            Directory.CreateDirectory("Builds/Win64");
            var report=BuildPipeline.BuildPlayer(new[]{RiceWorkbench.ScenePath},"Builds/Win64/HarvestEras.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("构建失败，请查看 Console。");
        }
    }
}
