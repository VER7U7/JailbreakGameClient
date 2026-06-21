using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LookAt : MonoBehaviour
{
    public Camera lookAtTo;
    public bool isActive = true;
    public bool isLocked = false;
    [Header("ButtonShowControl")]
    public float distanceToShow = 4;

    void Update()
    {
        if (isActive)
            transform.LookAt(lookAtTo.transform);
    }
}
