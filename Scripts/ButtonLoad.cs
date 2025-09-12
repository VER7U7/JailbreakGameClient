using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonLoad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public Image loadImage;
    public float targetTime;
    public float pressTime;
    public bool onPress;
    public bool isBlocked;

    public GameObject target;
    private Animator anim;
    public string targetName = "onClick";

    private void Start()
    {
        anim = loadImage.GetComponent<Animator>();
    }

    private void Update()
    {
        if (onPress)
        {
            pressTime += Time.deltaTime;
        } else
        {
            pressTime = 0;
        }

        if (onPress)
        {
            loadImage.fillAmount = pressTime / targetTime;
        }

        if (pressTime / targetTime >= 1)
        {
            onPress = false;
            loadImage.fillAmount = 1f;
            target.SendMessage(targetName, this.GetInstanceID(), SendMessageOptions.RequireReceiver);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isBlocked)
        {
            anim.SetTrigger("Play");
        }
        else
        {
            onPress = true;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressTime = 0f;
        loadImage.fillAmount = 1f;
        onPress = false;
    }
}
