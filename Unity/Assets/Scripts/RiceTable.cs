// 261213 AMD#1
using System;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using System.Globalization;

namespace HarvestEras {
    public static class RiceTable {
        public static string Parameters(RiceRules basis,RiceRules draft){
            var table=new StringBuilder("分组,参数,键,基线,草稿\n");
            foreach(var f in RiceRules.Fields){
                var m=RiceRules.Meta(f);
                table.AppendLine(RiceRules.Groups[m.group]+","+m.label+","+f.Name+","+f.GetValue(basis)+","+f.GetValue(draft));
            }
            return table.ToString();
        }
        // Fixed schema, no free-text labels or embedded commas. Reject malformed or duplicate rows.
        public static RiceRules Parse(IEnumerable<string> lines){
            var r=new RiceRules();var keys=new HashSet<string>();int n=0;
            foreach(string raw in lines){
                n++;string line=raw.Trim().TrimStart('\ufeff');
                if(n==1){
                    if(line!="分组,参数,键,基线,草稿")throw new FormatException("请选择导出的 UTF-8 参数表，保留五列表头。");
                    continue;
                }
                if(line=="")continue;
                var cols=line.Split(',');if(cols.Length!=5)throw new FormatException("列数异常 · 第 "+n+" 行");
                string key=cols[2].Trim();
                var field=Array.Find(RiceRules.Fields,x=>x.Name==key);
                if(field==null||!keys.Add(key))throw new FormatException("未知或重复的键 · "+key);
                string value=cols[4].Trim();int number;
                if(field.FieldType.IsEnum){
                    string[] allowed={"Cool","Warm","Rest"};
                    int index=Array.FindIndex(allowed,x=>string.Equals(x,value,StringComparison.OrdinalIgnoreCase));
                    if(index<0)throw new FormatException(key+" 只可填写 Cool、Warm 或 Rest。");
                    field.SetValue(r,(Climate)index);
                }else if(int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out number))field.SetValue(r,number);
                else throw new FormatException(key+" 应为整数。");
            }
            if(keys.Count!=RiceRules.Fields.Length)throw new FormatException("缺少参数，未覆盖草稿。");
            var error=r.Error();if(error!="")throw new FormatException(error);return r;
        }
        public static readonly string[] Keys={"starting","increase","costTwo","bags","bulk","reserve","standard","deadline"};
        public static FieldInfo Parameter(int i){return typeof(RiceRules).GetField(Keys[i]);}
        public static string Sensitivity(RiceRules draft,int index,int step){
            var f=Parameter(index);var m=RiceRules.Meta(f);
            int mid=(int)f.GetValue(draft);var table=new StringBuilder("参数,取值,组合,主线,丰仓,最大袋数\n");
            var r=new RiceRules();foreach(var field in RiceRules.Fields)field.SetValue(r,field.GetValue(draft));
            if(step<1||step>10000)throw new ArgumentOutOfRangeException("step");
            for(int x=mid-3*step;x<=mid+3*step;x+=step){
                if(x<m.min||x>m.max)continue;
                f.SetValue(r,x);
                if(r.Error()!="")continue;
                int main=0,rich=0,high=0;
                for(int k=0;k<Plan.Limit(r);k++){
                    var p=new Plan(r,k);
                    if(p.stock.seeds>=r.standard)main++;
                    if(p.rich)rich++;
                    high=Math.Max(high,p.stock.seeds);
                }
                table.AppendLine(f.Name+","+x+","+Plan.Limit(r)+","+main+","+rich+","+high);
            }
            return table.ToString();
        }
    }
}
