using System;
using System.Linq;
namespace Irrigation {
 public partial class Sim {
  public bool[] ValveCommands=new bool[6],ValveFeedbacks=new bool[6];
  public void CloseValves(){for(int i=0;i<6;i++)ValveCommands[i]=ValveFeedbacks[i]=false;}
  public bool RequestValve(int id){
   CloseValves();ValveCommands[id]=true;ValveFeedbacks[id]=id!=ValveFault;
   Messages.Add(new DeviceMessage{epoch=SessionEpoch,sequence=CommandSeq,version=PlanVersion,day=Day,source=SourceMeter,zone=ZoneMeter,leak=LeakMeter,result=Zones[id].id+"阀：命令开启 / 反馈"+(ValveFeedbacks[id]?"开启":"关闭")});
   return ValveFeedbacks[id];
  }
 }
}
