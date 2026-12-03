using System;
using UnityEngine;
using System.IO;

namespace Irrigation {
 [Serializable] public class ParameterRow {public string row,name,value_range,range_source,dependencies,editable_source,affects_screen,module;}
 [Serializable] public class ParameterCatalog {public string source;public ParameterRow[] rows;}
 public partial class PrototypeUI {
  void ShowParameters(int page=0){
   var data=JsonUtility.FromJson<ParameterCatalog>(Resources.Load<TextAsset>("ParameterCatalog").text);
   var p=Modal("参数目录 · 保留方案106行",850);
   Label(p,"本页只读。校赛固定场景按第6.1章运行；额度、策略和水量在排程页修改。",26,102,970,54,18,muted);
   for(int k=0;k<4;k++){
    int index=page*4+k;if(index>=data.rows.Length)break;var row=data.rows[index];float y=170+k*137;
    Label(p,row.row+". "+row.name+"  /  "+row.module,26,y,970,31,21,teal,true);
    Label(p,row.value_range,26,y+37,970,43,17,white);
    Label(p,"依据："+row.range_source+"\n影响："+row.dependencies,26,y+80,970,52,15,muted);
   }
   Label(p,"第 "+(page+1)+" / "+((data.rows.Length+3)/4)+" 页。原表含9行分组与97行记录。",26,751,970,29,17,muted);
   Button(p,"上一页",26,793,300,37,()=>ShowParameters(Math.Max(0,page-1)),false,page>0);
   Button(p,"下一页",350,793,300,37,()=>ShowParameters(page+1),true,(page+1)*4<data.rows.Length);
  }
  void OpenSpecification(){
   string name="春玉米灌区移动监测与限水调度开发方案_v2.2_校赛教学版.docx";
   string path=Path.Combine(Application.dataPath,"..","Docs",name);
   if(!File.Exists(path))path=Path.GetFullPath(Path.Combine(Application.dataPath,"../Docs",name));
   if(File.Exists(path))Application.OpenURL(new Uri(path).AbsoluteUri);else Notify("完整方案位于工程根目录 Docs 文件夹。");
  }
 }
}
