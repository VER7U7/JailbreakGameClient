using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonConnector : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public GameObject target;
    [Header("Function for call")]
    public string functionNameDown;
    public string functionNameUp;

    public void OnPointerDown(PointerEventData eventData)
    {
        target.SendMessage(functionNameDown, SendMessageOptions.DontRequireReceiver);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        target.SendMessage(functionNameUp, SendMessageOptions.DontRequireReceiver);
    }
}
