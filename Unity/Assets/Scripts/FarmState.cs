// 261213 AMD#1
using System;
using System.Collections.Generic;
namespace HarvestEras {
    [Serializable]
    public class Lot {
        public int number,line,left,seconds;
    }
    public enum Op {
        Work, Tools, Sow, Harvest, Scan, Move, Switch, Sample, Mud, Jump,
        Maintain, Select, Make, Plant, Sell, Two, Field, Use, Next, Deliver, Bulk
    }
    [Serializable]
    public class FarmState {
        public Phase phase;
        public int cash,jobs,parents,line,batch,region,cycle,delivered,used,plantNumber,plantSeconds;
        public bool layout,pollinate,mud,sold,early,store,bulk,autoWork,compact,pinned;
        public long ready,lastWork;
        public List<Lot> lots=new List<Lot>();
        public Stock stock=new Stock();
        public List<string> notes=new List<string>{"从拾取贝壳开始，换一套工具。"};
        public string version;
        public int Bags(){int n=0;foreach(var l in lots)n+=l.left;return n;}
        public void Note(string s){notes.Insert(0,s);if(notes.Count>5)notes.RemoveAt(5);}
        public bool CanWork(){
            return phase==Phase.Shells||phase==Phase.Tutorial||phase==Phase.Portal||phase==Phase.Three;
        }
        public bool Available(RiceRules r,int where){
            var c=r.Weather(where,cycle);
            return (used&(1<<where))==0 && (c==Climate.Cool || (c==Climate.Warm&&stock.mothers>=r.costTwo));
        }
        public bool Can(RiceRules r,Op op,long now,int arg=0){
            switch(op){
                case Op.Work:return CanWork() && (phase!=Phase.Tutorial||jobs<4*r.workPerStep) &&
                    (lastWork==0 || now<lastWork || now-lastWork>=r.debounce);
                case Op.Tools:return phase==Phase.Shells&&cash>=r.tools;
                case Op.Sow:return phase==Phase.Planting&&ready==0;
                case Op.Harvest:return phase==Phase.Planting&&ready>0&&now>=ready;
                case Op.Scan:return phase==Phase.Scan&&cash>=r.scan;
                case Op.Move:return phase==Phase.Tutorial&&jobs==0;
                case Op.Switch:return phase==Phase.Tutorial&&layout;
                case Op.Sample:return phase==Phase.Tutorial&&jobs>=4*r.workPerStep;
                case Op.Mud:return phase==Phase.Portal&&!mud&&cash>=r.mudCost;
                case Op.Jump:return phase==Phase.Portal&&cash>=r.jump;
                case Op.Maintain:return phase==Phase.Three;
                case Op.Select:return phase==Phase.Three&&arg>=0&&arg<2;
                case Op.Make:return phase==Phase.Three&&parents>=r.costThree;
                case Op.Plant:return phase==Phase.Three&&ready==0&&arg>=0&&arg<lots.Count&&lots[arg].left>0;
                case Op.Sell:return phase==Phase.Three&&ready>0&&now>=ready;
                case Op.Two:return phase==Phase.Three&&cash>=r.unlock&&(sold||Bags()>0);
                case Op.Field:return phase==Phase.Two&&arg>=0&&arg<2;
                case Op.Use:return phase==Phase.Two&&Available(r,region);
                case Op.Next:return phase==Phase.Two;
                case Op.Deliver:return phase==Phase.Two&&stock.seeds>=r.standard;
                case Op.Bulk:return phase==Phase.Two&&stock.Rich(r,cycle);
                default:return false;
            }
        }
        public bool Act(RiceRules r,Op op,long now,int arg=0){
            if(!Can(r,op,now,arg))return false;
            switch(op){
                case Op.Work:
                    lastWork=now;
                    if(phase==Phase.Tutorial&&pollinate)jobs++;
                    else cash+=phase==Phase.Three?r.wage:r.pickup;
                    break;
                case Op.Tools:cash-=r.tools;phase++;Note("已换到种植工具。");break;
                case Op.Sow:ready=now+r.firstSeconds*1000L;Note("第一株已播种。");break;
                case Op.Harvest:ready=0;cash+=r.firstIncome;phase++;Note("首次收获，获得 "+r.firstIncome+" 贝壳。");break;
                case Op.Scan:cash-=r.scan;phase++;Note("识别出水稻，可查看两株的属性。");break;
                case Op.Move:layout=!layout;if(!layout)pollinate=false;break;
                case Op.Switch:pollinate=!pollinate;break;
                case Op.Sample:phase++;Note("试验种已登记 · 山地稻 × 河边稻");break;
                case Op.Mud:cash-=r.mudCost;mud=true;Note("下一批额外收 "+r.mudBonus+" 袋。");break;
                case Op.Jump:cash=(cash-r.jump)/r.exchange;phase++;Note("抵达古代，余款换得 "+cash+" 铜钱。");break;
                case Op.Maintain:parents+=r.maintain;Note("母本繁种田收种 "+r.maintain+" 批。");break;
                case Op.Select:line=arg;break;
                case Op.Make:
                    int qty=r.Seeds(line)+(mud?r.mudBonus:0);parents-=r.costThree;mud=false;
                    lots.Add(new Lot{number=++batch,line=line,left=qty,seconds=r.Seconds(line)});
                    Note("第 "+batch+" 批 · 不育系 × "+RiceRules.Lines[line]+" · "+qty+" 袋");break;
                case Op.Plant:
                    var l=lots[arg];l.left--;plantNumber=l.number;plantSeconds=l.seconds;
                    ready=now+plantSeconds*1000L;Note("播下第 "+plantNumber+" 批，余 "+l.left+" 袋。");break;
                case Op.Sell:
                    early|=plantSeconds<=r.early;
                    foreach(var t in lots)if(t.number==plantNumber)store|=t.left>=r.keep;
                    lots.RemoveAll(t=>t.left==0);sold=true;ready=0;cash+=r.sale;
                    Note("第 "+plantNumber+" 批卖粮，收入 "+r.sale+" 铜钱。");break;
                case Op.Two:cash-=r.unlock;phase++;ready=0;stock.mothers=r.starting;Note("两系试验 · 先看两地的季节。");break;
                case Op.Field:region=arg;break;
                case Op.Use:
                    Climate c=r.Weather(region,cycle);stock.Apply(r,c);used|=1<<region;
                    Note(RiceRules.Seasons[cycle%4]+"季 · "+RiceRules.Places[region]+
                        (c==Climate.Cool?" 繁殖 "+r.increase+" 批":" 制种 "+r.bags+" 袋"));break;
                case Op.Next:cycle++;used=0;Note("进入第 "+(cycle/4+1)+" 年"+RiceRules.Seasons[cycle%4]+"季。");break;
                case Op.Deliver:case Op.Bulk:
                    bulk=op==Op.Bulk;delivered=bulk?r.bulk:r.standard;stock.seeds-=delivered;
                    phase++;Note("交付 "+delivered+" 袋，获得穿越器零件。");break;
            }
            return true;
        }
    }
}
