using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PanelCamRotate : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public bool pressed;
    public float xDeltaAngle;
    public float yDeltaAngle;

    void Update()
    {
        if (!pressed) return;

#if UNITY_EDITOR || UNITY_STANDALONE
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            xDeltaAngle = delta.x;
            yDeltaAngle = delta.y;
        }
        else
        {
            xDeltaAngle = 0;
            yDeltaAngle = 0;
        }
#else
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.press.isPressed)
                {
                    Vector2 delta = touch.delta.ReadValue();
                    xDeltaAngle = delta.x;
                    yDeltaAngle = delta.y;
                    return;
                }
            }
            xDeltaAngle = 0;
            yDeltaAngle = 0;
        }
#endif
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }
}