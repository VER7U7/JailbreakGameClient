using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

public class PanelCamRotate : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public bool pressed;
    public float xDeltaAngle;
    public float yDeltaAngle;
    private int touchID;

    void Update()
    {
        if (pressed)
        {
            foreach (Touch touch in Input.touches)
            {
                //Debug.Log(touch.fingerId + " " + touchID);
                if (touch.fingerId == touchID)
                {
                    if (touch.position.x > gameObject.transform.position.x && touch.phase == TouchPhase.Moved)
                    {
                        xDeltaAngle = touch.deltaPosition.x;
                        yDeltaAngle = touch.deltaPosition.y;
                    }
                    if (touch.phase == TouchPhase.Stationary)
                    {
                        xDeltaAngle = 0;
                        yDeltaAngle = 0;
                    }
                }
            }
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        touchID = eventData.pointerId;
        pressed = true;
    }
    
    public void OnPointerUp(PointerEventData eventData)
    {
        if (touchID == eventData.pointerId)
        {
            pressed = false;
        }
    }
}
