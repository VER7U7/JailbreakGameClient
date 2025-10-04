using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

public class PanelCamRotate : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public bool pressed;
    public float xDeltaAngle;
    public float yDeltaAngle;
    private int touchID;
   
    void Update()
    {
        if (!pressed)
            return;
        
        if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.touchId.ReadValue() == touchID)
                {
                    var phase = touch.phase.ReadValue();

                    if (phase == UnityEngine.InputSystem.TouchPhase.Moved)
                    {
                        Vector2 delta = touch.delta.ReadValue();
                        xDeltaAngle = delta.x;
                        yDeltaAngle = delta.y;
                    }
                    else if (phase == UnityEngine.InputSystem.TouchPhase.Stationary)
                    {
                        xDeltaAngle = 0;
                        yDeltaAngle = 0;
                    }
                    else if (phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                             phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                    {
                        pressed = false;
                        touchID = -1;
                    }
                }
            }
        }
        else if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            xDeltaAngle = delta.x;
            yDeltaAngle = delta.y;
        }
    }

    private int GetValidPointerID(PointerEventData eventData)
    {
        ExtendedPointerEventData extendedEventData = eventData as ExtendedPointerEventData;
        switch (extendedEventData.pointerType)
        {
            case UIPointerType.MouseOrPen:
                return -(int)extendedEventData.button;
            case UIPointerType.Touch:
                return extendedEventData.touchId;
            default:
                throw new ArgumentOutOfRangeException($"Can't handle pointer type {extendedEventData.pointerType}");
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        touchID = GetValidPointerID(eventData);
        pressed = true;
    }
    
    public void OnPointerUp(PointerEventData eventData)
    {
        if (GetValidPointerID(eventData) == touchID)
        {
            pressed = false;
            touchID = -1;
        }
    }
}