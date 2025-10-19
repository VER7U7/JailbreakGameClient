using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

public class CamControl : MonoBehaviour
{

    public Transform target;
    public Vector3 offset;
    public float distanceActual;
    public float offsetBuff;
    public float sensitivity = 3;
    public float limit = 80;
    public float zoom = 0.25f; 
    public float zoomMax = 10;
    public float zoomMin = 3;
    private float X, Y;
    public LayerMask obstacles;
    public Camera cam;
#if UNITY_ANDROID
    public float xAngle;
    public float yAngle;
    public float xAngleTemp;
    public float yAngleTemp;
    private PanelCamRotate panelCam;
    public GameObject panel;
#endif

    [Header("Car state")]
    public float minZoomCar = 1.5f;
    public GameObject currentCarSit = null;
    public int carCameraState = 0;
    public float currentMinLimit = 18;
    public bool panelCamIsPressed;
    public float panelNotPressedTime;

    public Vector3 _position
    {
        get { return transform.position + new Vector3(0,-0.2f,0); }
    }


    void Start()
    {

        limit = Mathf.Abs(limit);
        if (limit > 90) limit = 90;
        offset = new Vector3(offset.x, offset.y, -Mathf.Abs(zoomMax) / 2);
        offsetBuff = -Mathf.Abs(zoomMax) / 2;
        transform.position = target.position + offset;
        offsetBuff = -5;
        
#if UNITY_ANDROID
        panelCam = panel.GetComponent<PanelCamRotate>();
#endif
        target.GetComponent<GizmosDraw>().multiDraw = true;
    }

    public void Step()
    {
        var distance = Vector3.Distance(transform.position, target.position);
        if (Input.GetAxis("Mouse ScrollWheel") > 0 && distance > zoomMin) offsetBuff += zoom;
        else if (Input.GetAxis("Mouse ScrollWheel") < 0 && offsetBuff < zoomMax) offsetBuff -= zoom;
        ObstaclesReact();
        offsetBuff = Mathf.Clamp(offsetBuff, -Mathf.Abs(zoomMax), -Mathf.Abs(zoomMin));

        if (distanceActual < -offsetBuff)
        {
            offset.z = - (distanceActual-0.5f);
        } else
        {
            offset.z = offsetBuff + 0.5f;
        }

#if UNITY_STANDALONE
        X = transform.localEulerAngles.y + Input.GetAxis("Mouse X") * sensitivity;
        Y += Input.GetAxis("Mouse Y") * sensitivity;
        Y = Mathf.Clamp(Y, -limit, limit);
        transform.localEulerAngles = new Vector3(-Y, X, 0);
#endif
#if UNITY_ANDROID

        if (panelCam.pressed)
        {
            panelCamIsPressed = true;
            xAngleTemp = xAngle;
            yAngleTemp = yAngle;
            panelNotPressedTime = 0;
        }
        else
        {
            panelCamIsPressed = false;
            panelNotPressedTime += Time.deltaTime;
        }

        if ((xAngleTemp - ((panelCam.yDeltaAngle) * sensitivity) * 90 / Screen.height) < 81 && (xAngleTemp - ((panelCam.yDeltaAngle) * sensitivity) * 90 / Screen.height) > -81)
        {
            xAngle = xAngleTemp - ((panelCam.yDeltaAngle) * sensitivity) * 90 / Screen.height;
        }

        yAngle = yAngleTemp + ((panelCam.xDeltaAngle) * sensitivity) * 180 / Screen.width;

        yAngle = Mathf.Repeat(yAngle, 360);

        Y = Mathf.Clamp(xAngle, -limit, limit);

        transform.localEulerAngles = new Vector3(Y, yAngle, 0);

        transform.position = transform.localRotation * offset + target.position;

        if (Mathf.Abs(xAngle) > limit)
        {
            if (xAngle < 0)
                xAngle = -limit;
            else if (xAngle > 0)
                xAngle = limit;
        }
#endif
    }

    

    void ObstaclesReact()
    {
        var distance = Vector3.Distance(_position, target.position);
        RaycastHit hit;

        if (Physics.Raycast(target.position, _position - target.position, out hit, zoomMax, obstacles))
        {
            var distanceHit = Vector3.Distance(target.position, hit.point);
            distanceActual = distanceHit;
        }
        else if (distance < -offsetBuff && !Physics.Raycast(_position, -transform.forward, .1f, obstacles))
        {
            distanceActual = -offsetBuff;
        }

        if (currentCarSit != null)
        {
            LayerMask localMask = obstacles;
            //int carLayer = 1 << CarController.LayerID;
            //localMask = localMask ^ carLayer;

            if (Physics.Raycast(transform.position, target.position - _position, out hit, Vector3.Distance(target.position, transform.position), localMask))
            {
                var distanceHit = Vector3.Distance(transform.position, hit.point);
                var distanceCenterHit = Vector3.Distance(target.position, hit.point);

                if (xAngle < 0)
                {
                    limit = currentMinLimit;
                }
                else
                {
                    limit = 40;
                }

                target.GetComponent<GizmosDraw>().AddGismos(transform.position, target.position);
            }

            if (IsInsideCar())
            {
                transform.position = target.position - transform.forward * minZoomCar; 
            }
        }
    }
    bool IsInsideCar()
    {
        Collider[] colliders = Physics.OverlapSphere(_position, 0.5f, obstacles);
        foreach (Collider collider in colliders)
        {
            if (IsCar(collider.gameObject))
            {
                return true;
            }
        }
        return false;
    }

    bool IsCar(GameObject obj)
    {
        return currentCarSit == obj;
    }

}
