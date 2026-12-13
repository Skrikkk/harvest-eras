// 261213 AMD#1 · Harvest Eras 0.4.0
using System;
using System.Collections.Generic;
using System.Reflection;

namespace HarvestEras {
    public enum Climate { Cool, Warm, Rest }
    public enum Phase { Shells, Planting, Scan, Tutorial, Portal, Three, Two, Complete }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class Tune : Attribute {
        public readonly int group, min, max;
        public readonly string label;
        public Tune(int group, string label, int min=0, int max=10000) {
            this.group=group; this.label=label; this.min=min; this.max=max;
        }
    }

    [Serializable]
    public class RiceRules {
        public static readonly string[] Groups={"开局与兑换","亲本与教学","三系制种","两系供给","季节与田块","委托与节奏"};
        [Tune(0,"每次拾取 · 贝壳",1)] public int pickup=1;
        [Tune(0,"发现种子 · 贝壳",1)] public int findSeed=2;
        [Tune(0,"种植工具 · 贝壳",1)] public int tools=3;
        [Tune(0,"首次成熟 · 秒",1,3600)] public int firstSeconds=8;
        [Tune(0,"首收收入 · 贝壳")] public int firstIncome=3;
        [Tune(0,"属性工具 · 贝壳")] public int scan=2;
        [Tune(0,"穿越费用 · 贝壳")] public int jump=3;
        [Tune(0,"兑换 1 铜钱所需贝壳",1)] public int exchange=2;
        [Tune(0,"火山泥 · 贝壳")] public int mudCost=1;
        [Tune(0,"火山泥额外袋数")] public int mudBonus=1;
        [Tune(1,"山地稻 · 产量评级",1,10)] public int mountainYield=2;
        [Tune(1,"山地稻 · 耐旱评级",1,10)] public int mountainDry=4;
        [Tune(1,"河边稻 · 产量评级",1,10)] public int bankYield=4;
        [Tune(1,"河边稻 · 耐旱评级",1,10)] public int bankDry=2;
        [Tune(1,"山地稻 · 开花日",1,99)] public int mountainDay=3;
        [Tune(1,"河边稻 · 开花日",1,99)] public int bankDay=3;
        [Tune(1,"允许相差天数",0,99)] public int tolerance=0;
        [Tune(1,"每步授粉所需做工",1,20)] public int workPerStep=1;
        [Tune(2,"每次繁殖 · 母本批数",1)] public int maintain=1;
        [Tune(2,"每次制种 · 消耗母本批数",1)] public int costThree=1;
        [Tune(2,"河湾系 · 每批袋数",1)] public int riverBags=4;
        [Tune(2,"河湾系 · 成熟秒数",1,3600)] public int riverSeconds=6;
        [Tune(2,"山前系 · 每批袋数",1)] public int hillBags=2;
        [Tune(2,"山前系 · 成熟秒数",1,3600)] public int hillSeconds=4;
        [Tune(2,"卖粮 · 铜钱")] public int sale=4;
        [Tune(2,"做工 · 铜钱",1)] public int wage=1;
        [Tune(2,"解锁两系 · 铜钱")] public int unlock=3;
        [Tune(3,"两系起始母本 · 批")] public int starting=1;
        [Tune(3,"凉季繁殖 · 增加批数",1)] public int increase=2;
        [Tune(3,"暖季制种 · 消耗批数",1)] public int costTwo=1;
        [Tune(3,"暖季制种 · 产出袋数",1)] public int bags=4;
        [Tune(4,"凉谷 · 春")] public Climate vSpring=Climate.Cool;
        [Tune(4,"凉谷 · 夏")] public Climate vSummer=Climate.Warm;
        [Tune(4,"凉谷 · 秋")] public Climate vAutumn=Climate.Cool;
        [Tune(4,"凉谷 · 冬")] public Climate vWinter=Climate.Rest;
        [Tune(4,"暖岸 · 春")] public Climate sSpring=Climate.Warm;
        [Tune(4,"暖岸 · 夏")] public Climate sSummer=Climate.Warm;
        [Tune(4,"暖岸 · 秋")] public Climate sAutumn=Climate.Warm;
        [Tune(4,"暖岸 · 冬")] public Climate sWinter=Climate.Rest;
        [Tune(5,"早市 · 成熟上限秒数",1,3600)] public int early=5;
        [Tune(5,"扩田 · 同批余种下限",1)] public int keep=3;
        [Tune(5,"主线交付 · 袋",1)] public int standard=4;
        [Tune(5,"丰仓交付 · 袋",1)] public int bulk=8;
        [Tune(5,"丰仓保留母本 · 批")] public int reserve=1;
        [Tune(5,"丰仓期限 · 首年季数",1,4)] public int deadline=2;
        [Tune(5,"做工最短间隔 · 毫秒",1,3000)] public int debounce=140;
        [Tune(5,"自动做工间隔 · 秒",1,3600)] public int autoSeconds=4;
        [Tune(5,"系统空闲暂停阈值 · 秒",1,3600)] public int idleSeconds=4;

        public static readonly string[] Seasons={"春","夏","秋","冬"}, Places={"凉谷","暖岸"}, Lines={"河湾系","山前系"};
        public static readonly string[] Steps={"去雄","隔离套袋","人工授粉","复套袋"};
        public static readonly string[] Phases={"捡贝壳","基础种植","读懂属性","人工授粉","修复穿越器","三系制种","两系制种","本轮完成"};
        public static readonly FieldInfo[] Fields=typeof(RiceRules).GetFields(BindingFlags.Public|BindingFlags.Instance);
        public static Tune Meta(FieldInfo field) { return (Tune)Attribute.GetCustomAttribute(field,typeof(Tune)); }
        public int Seconds(int line) { return line==0?riverSeconds:hillSeconds; }
        public int Seeds(int line) { return line==0?riverBags:hillBags; }
        public Climate Weather(int region,int season) {
            switch(season%4){
                case 0:return region==0?vSpring:sSpring;
                case 1:return region==0?vSummer:sSummer;
                case 2:return region==0?vAutumn:sAutumn;
                default:return region==0?vWinter:sWinter;
            }
        }
        public string Error(){
            foreach(var f in Fields){
                var m=Meta(f); int n=Convert.ToInt32(f.GetValue(this));
                if(f.FieldType.IsEnum) { if(!Enum.IsDefined(f.FieldType,n))return m.label+" 状态无效"; }
                else if(n<m.min||n>m.max)return m.label+" 范围 "+m.min+"–"+m.max;
            }
            if(findSeed>tools)return "发现种子费用不能超过工具价格。";
            if(firstIncome<scan)return "第一次收获后可能无法解锁属性工具。";
            if(Math.Abs(mountainDay-bankDay)>tolerance)return "两株花期不匹配，授粉教学无法完成。";
            if(bulk<standard)return "丰仓交付量不得低于主线。";
            bool warm=false,cool=false;
            for(int i=0;i<8;i++){
                var c=Weather(i%2,i/2);
                warm|=c==Climate.Warm; cool|=c==Climate.Cool;
            }
            if(!warm||(!cool && (starting/costTwo)*bags<standard))return "现有季节与母本库存无法完成主线。";
            return "";
        }
        public string Warning(){
            var w=new List<string>();
            if(Math.Min(hillSeconds,riverSeconds)>early)w.Add("早市委托不可达");
            if(Math.Max(hillBags,riverBags)+mudBonus<=keep)w.Add("扩田委托不可达");
            if(Plan.Count(this)==0)w.Add("丰仓委托在当前期限内不可达");
            if(sale<unlock)w.Add("卖粮一次不足以解锁两系");
            return string.Join(" · ",w.ToArray());
        }
    }

    [Serializable]
    public class Stock {
        public int mothers, seeds;
        public bool Apply(RiceRules r,Climate c){
            if(c==Climate.Cool){mothers+=r.increase;return true;}
            if(c!=Climate.Warm||mothers<r.costTwo)return false;
            mothers-=r.costTwo;seeds+=r.bags;return true;
        }
        public bool Rich(RiceRules r,int cycle){return cycle<r.deadline && seeds>=r.bulk && mothers>=r.reserve;}
    }

    public class Plan {
        public Stock stock=new Stock();
        public int blocked,mask;
        public bool rich;
        public string[] actions;
        public int[] mothers,seeds;
        public static int Limit(RiceRules r){return 1<<(2*r.deadline);}
        public static int Count(RiceRules r){
            int n=0;for(int m=0;m<Limit(r);m++)if(new Plan(r,m).rich)n++;return n;
        }
        public Plan(RiceRules r,int bits){
            mask=bits;stock.mothers=r.starting;
            actions=new string[2*r.deadline];mothers=new int[r.deadline];seeds=new int[r.deadline];
            for(int t=0;t<r.deadline;t++){
                for(int j=0;j<2;j++){
                    int k=t*2+j;var c=r.Weather(j,t);
                    if((bits&(1<<k))==0) actions[k]="闲置";
                    else if(stock.Apply(r,c))actions[k]=c==Climate.Cool?"繁殖":"制种";
                    else {blocked++;actions[k]=c==Climate.Rest?"休耕":"缺母本";}
                }
                mothers[t]=stock.mothers;seeds[t]=stock.seeds;
            }
            rich=stock.Rich(r,r.deadline-1);
        }
        public static string Header(RiceRules r){
            var cols=new List<string>();
            for(int i=0;i<r.deadline;i++)foreach(string place in RiceRules.Places)cols.Add(RiceRules.Seasons[i]+place);
            for(int i=0;i<r.deadline;i++){cols.Add(RiceRules.Seasons[i]+"末母本");cols.Add(RiceRules.Seasons[i]+"末杂交种");}
            return string.Join(",",cols.ToArray())+",未执行田块,丰仓达标";
        }
        public string Row(){
            string s=string.Join(",",actions);
            for(int i=0;i<seeds.Length;i++)s+=","+mothers[i]+","+seeds[i];
            return s+","+blocked+","+(rich?"是":"否");
        }
    }
}
