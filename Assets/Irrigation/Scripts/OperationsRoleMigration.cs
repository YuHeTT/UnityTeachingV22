using System;
namespace Irrigation {
 public partial class Sim {
  public void UpgradeOperationsRoles(){if(OperationsRoleVersion>=2)return;OperationsRoleVersion=2;NextRandomEventDay=Math.Max(Math.Max(8,Day+7),NextRandomEventDay);if(!WorkOpen||WorkOrder.stage==WorkStage.Verified)return;
   if(WorkOrder.inspectionRobot==1||WorkOrder.repairRobot==0){WorkOrder.stage=WorkStage.Reported;WorkOrder.inspectionRobot=WorkOrder.repairRobot=WorkOrder.retestRobot=-1;WorkOrder.diagnosis="";WorkOrder.trust="停用";WorkOrder.result="设备职责已更新，请派R1重新排查";HasFault=true;Stop("重新派遣巡检设备");}
  }
 }
}
