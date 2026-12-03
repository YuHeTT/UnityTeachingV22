using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace Irrigation {
 public class ButtonPressGuard:MonoBehaviour,IPointerDownHandler,IPointerUpHandler {
  public static bool Captured;public static float ReleasedAt=-10;bool holding;
  public void OnPointerDown(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left||!GetComponent<Button>().IsInteractable())return;holding=true;Captured=true;}
  public void OnPointerUp(PointerEventData e){if(!holding)return;holding=false;Captured=false;ReleasedAt=Time.unscaledTime;}
  void OnDisable(){if(holding){holding=false;Captured=false;ReleasedAt=Time.unscaledTime;}}
  public static bool DeferRebuild {get{return Captured||Time.unscaledTime-ReleasedAt<.08f;}}
 }
 public partial class PrototypeUI {
  bool refreshRequested;
  Button persistentSkip;
  void BuildPersistentSkip(){persistentSkip=Button(aside,"跳过动画",22,300,546,42,RequestSkipAnimation,true,true,true);persistentSkip.name="PersistentSkipAnimation";persistentSkip.gameObject.SetActive(false);}
  void PlacePersistentSkip(){var r=persistentSkip.GetComponent<RectTransform>();r.anchoredPosition=new Vector2(22,-(106+cy-detailContent.anchoredPosition.y));persistentSkip.gameObject.SetActive(true);persistentSkip.transform.SetAsLastSibling();cy+=54;}
  void UpdatePersistentSkip(){if(persistentSkip!=null&&persistentSkip.gameObject.activeSelf&&(!measuring||view!="移动站"))persistentSkip.gameObject.SetActive(false);}
  void FlushDeferredRefresh(){if(refreshRequested&&!ButtonPressGuard.DeferRebuild){refreshRequested=false;Refresh();}}
  float AnimationDelta {get{return Time.unscaledDeltaTime*(measuring&&skipMeasurement?24:1);}}
  void RequestSkipAnimation(){if(!measuring)return;skipMeasurement=true;sampleProgress="正在完成采集并返回移动站";Notify(sampleProgress);}
 }
}
