// 261213 AMD#1 · standalone .NET regression runner
using System;
using System.IO;
using System.Collections.Generic;
using HarvestEras;
using System.Web.Script.Serialization;
class Verify {
    static RiceRules r=new RiceRules();
    static FarmState s;
    static long ms=100000;
    static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
    static void Do(Op op,int n=0){ms+=200;Check(s.Act(r,op,ms,n),"Unexpected blocked action "+op);}
    static void No(Op op,int n=0){Check(!s.Act(r,op,ms,n),"Unexpected availability "+op);}
    static void Main(){
        var yaml=File.ReadAllLines("Assets/Resources/RiceBalance.asset");
        var live=new RiceRules();
        foreach(var f in RiceRules.Fields){
            var prefix="    "+f.Name+":";
            var value=Array.Find(yaml,line=>line.StartsWith(prefix));
            Check(value!=null,f.Name);
            int i=int.Parse(value.Substring(prefix.Length).Trim());
            if(f.FieldType.IsEnum)f.SetValue(live,(Climate)i);else f.SetValue(live,i);
        }
        Check(live.Error()=="",live.Error());
        Console.WriteLine("Active configuration: "+Plan.Count(live)+"/"+Plan.Limit(live)+" qualify. "+live.Warning());
        Check(r.Error()=="" && r.Warning()=="","Defaults");
        for(int line=0;line<2;line++){
            s=new FarmState();No(Op.Tools);Do(Op.Work);No(Op.Work);Do(Op.Work);Do(Op.Work);Do(Op.Tools);
            Do(Op.Sow);No(Op.Harvest);ms+=8000;Do(Op.Harvest);Do(Op.Scan);No(Op.Switch);
            Do(Op.Move);Do(Op.Switch);for(int i=0;i<4;i++)Do(Op.Work);No(Op.Work);
            Do(Op.Sample);Do(Op.Work);Do(Op.Work);Do(Op.Jump);Do(Op.Maintain);Do(Op.Select,line);
            Do(Op.Make);Check(s.Bags()==(line==0?4:2),"Seed lot");Do(Op.Plant);No(Op.Sell);
            var json=new JavaScriptSerializer();s=json.Deserialize<FarmState>(json.Serialize(s));
            ms+=line==0?6000:4000;Do(Op.Sell);
            Check(s.early==(line==1)&&s.store==(line==0),"Orders");Do(Op.Two);Check(s.cash==1,"Cash");
            Do(Op.Field,1);Do(Op.Use);No(Op.Use);Do(Op.Deliver);Check(s.phase==Phase.Complete,"Delivery");
        }
        s=new FarmState{phase=Phase.Portal,cash=9};Do(Op.Mud);No(Op.Mud);Do(Op.Jump);
        Check(s.cash==2,"Exchange");Do(Op.Maintain);Do(Op.Make);Do(Op.Select,1);Do(Op.Maintain);Do(Op.Make);
        Check(s.Bags()==7,"Mud once");Do(Op.Plant,1);ms+=4000;Do(Op.Sell);
        Check(!s.store&&s.early,"Different batches");Do(Op.Plant,0);ms+=6000;Do(Op.Sell);Check(s.store,"Store");
        var csv=File.ReadAllLines("Verification/Original031.csv");
        Check(Plan.Header(r)==csv[0],"Header");
        for(int i=0;i<16;i++){
            Plan p=new Plan(r,i);Check(p.Row()==csv[i+1],"Original CSV row "+i+" "+p.Row());
        }
        Check(Plan.Count(r)==3,"Default plans");
        Check(Plan.Count(new RiceRules{bags=3})==0,"Three bag counterexample");
        var timed=new RiceRules{early=4,workPerStep=2,debounce=1};
        var tutorial=new FarmState{phase=Phase.Tutorial,layout=true,pollinate=true};
        for(int i=1;i<=8;i++){
            Check(tutorial.Act(timed,Op.Work,100*i),"Work");
            Check(tutorial.Can(timed,Op.Sample,100*i)==(i==8),"Tutorial count");
        }
        int scenarios=0;
        for(int d=1;d<=4;d++)for(int mode=0;mode<3;mode++){
            r=new RiceRules{deadline=d,vSpring=(Climate)mode,starting=mode,costTwo=mode+1,bags=5};
            for(int m=0;m<Plan.Limit(r);m++){
                var p=new Plan(r,m);s=new FarmState{phase=Phase.Two};s.stock.mothers=r.starting;
                for(int t=0;t<d;t++){
                    for(int j=0;j<2;j++)if((m&(1<<(t*2+j)))!=0){
                        Do(Op.Field,j);s.Act(r,Op.Use,ms);No(Op.Use);
                    }
                    Check(s.stock.mothers==p.mothers[t]&&s.stock.seeds==p.seeds[t],"Projection");
                    if(t+1<d)Do(Op.Next);
                }
                Check(p.rich==s.Can(r,Op.Bulk,ms),"Threshold");Do(Op.Next);No(Op.Bulk);scenarios++;
            }
        }
        Check(new RiceRules{exchange=0}.Error()!="","Zero divisor");
        Check(new RiceRules{firstIncome=0}.Error()!="","Soft lock");
        Check(new RiceRules{bankDay=7}.Error()!="","Mismatch");
        Check(new RiceRules{bulk=99}.Warning()!="","Impossible extra");
        r=new RiceRules();
        var data=RiceTable.Parameters(r,r);
        var reread=RiceTable.Parse(data.Split('\n'));
        Check(RiceTable.Parameters(r,reread)==data,"Table round trip");
        string sweep=RiceTable.Sensitivity(r,3,1);
        Check(sweep.Contains("bags,4,16,14,3,12")&&r.bags==4,"Sensitivity");
        foreach(string bad in new[]{data+"X,Y,bags,4,3",data.Replace("bags,4,4","bags,4,0"),data.Replace("vSpring,Cool,Cool","vSpring,Cool,Ice"),"bad"}){
            try{RiceTable.Parse(bad.Split('\n'));throw new Exception("Accepted invalid table");}
            catch(FormatException){}
        }
        if(Environment.GetCommandLineArgs().Length>1){
            File.WriteAllText("Verification/Default.csv",data,new System.Text.UTF8Encoding(true));
            File.WriteAllText("Verification/Sweep.csv",sweep,new System.Text.UTF8Encoding(true));
        }
        Console.WriteLine("PASS: "+RiceRules.Fields.Length+" parameters, 2 playthroughs, 16 original rows, "+scenarios+" alternate plans, validation and lot checks.");
    }
}
