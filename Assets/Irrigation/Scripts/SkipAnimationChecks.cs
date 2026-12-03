using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace Irrigation {
 public partial class PrototypeUI {
  IEnumerator ClickAndVerifySkip(){yield return null;Canvas.ForceUpdateCanvases();var button=persistentSkip;if(!button.IsInteractable())throw new Exception("Skip disabled while measuring");var rect=button.GetComponent<RectTransform>();var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);if(hits.Count==0||!hits[0].gameObject.transform.IsChildOf(button.transform))throw new Exception("Skip button covered at "+e.position+" by "+string.Join(",",hits.Take(6).Select(x=>x.gameObject.name).ToArray()));
   ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerDownHandler);Refresh();yield return new WaitForSeconds(.42f);if(button==null||!button.gameObject.activeInHierarchy)throw new Exception("Refresh destroyed pressed skip button");ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerUpHandler);float start=Time.unscaledTime;ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerClickHandler);if(!skipMeasurement)throw new Exception("Skip click did not reach handler");while(measuring&&Time.unscaledTime-start<1)yield return null;if(measuring||!sim.Prepared||!sim.Sample.published||!FleetStowed)throw new Exception("Skip did not publish batch and stow devices within 1 second");if(sim.ClockSeconds!=0)throw new Exception("Animation skip advanced supply clock");
  }
 }
}
