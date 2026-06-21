using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CustomUtils;
using UnityEngine.Serialization;

public class CarController : MonoBehaviour
{
    /*#region Variables

    [Header("Sit Buttons")]
    public GameObject sitDriverButton;
    public GameObject[] sitPassengersButtons;

    [Header("Sit Players")]
    public GameObject sitDriver;
    public GameObject[] sitPassengers;

    [Header("Exit Triggers")]
    public ExitTriggerPool forDriver;
    public ExitTriggerPool[] forPassanger;
    public LayerMask layersForTrigger;

    [Header("Main Player Objects")]
    private GameObject _mainCamera;
    private GameObject _mainPlayer;
    private GameObject _mainCanvas;
    private GameObject _uiDistance;
    public float characterBaseHeight;
    public float characterBaseRadius;

    [Header("Control device")]
    public Joystick joystick;

    [Header("Local Childrens")]
    public GameObject camCarTarget;
    private float _yCamTargetPref;

    //private RCC_CarControllerV3 _carController;

    [Header("Car Current Info")] 
    private float CurrentMaxRPM;
    private float CurrentMinRPM;
    private float CurrentSpeed = 0;
    private float CurrentRPM = 0;
    private int CurrentGear = 0;
    private float CurrentLoadEngine = -1;
    private float m_loadEngine = -1;
    private bool isEngineRunning = false;

    [Header("Physics")]
    private Vector3 _centerOfMass;
    private Rigidbody _carRigidBody;

    
    [System.Serializable]
    public class CarRawControls
    {
        public float ForceData = 0;
        public float BrakeData = 0;
        public float SteerData = 0;
        public float ClutchData = 0;
        public float HandbrakeData = 0;
        public float BoostData = 0;
        public float IdleData = 0;
    }
    [Header("Control")]
    [SerializeField] private CarRawControls _carRawControls = new CarRawControls();

    //LayerID
    public const int LayerID = 7;

    [Header("GUI")]
    private TextMeshProUGUI _speedGUI;
    private TextMeshProUGUI _transmissionGUI;
    private Image _rpmGUI;
    public float minRPMGUI = 0.200f;
    public float maxRPMGUI = 0.910f;

    [Header("Exit vars")]
    public LayerMask obstacleLayers;
    private GameObject[] _allBodyParts;

    //[Header("Audio")]
    /*public FMODUnity.StudioEventEmitter exhaustEmitter;
    public FMODUnity.StudioEventEmitter gearEmitter;#1#

    #endregion




    #region Unity Functions
    void Start()
    {
        //_carController = GetComponent<RCC_CarControllerV3>();
        
        _carRigidBody = GetComponent<Rigidbody>();
        _centerOfMass = Utils.GetChildByName("CenterOfMass", this.gameObject).transform.localPosition;
        _carRigidBody.centerOfMass = _centerOfMass;
        _yCamTargetPref = camCarTarget.transform.localPosition.y;

        _mainPlayer = Utils.FindObjectsByName("MainPlayer")[0];
        _uiDistance = Utils.GetChildByName("CamTarget", _mainPlayer);
        sitPassengers = new GameObject[sitPassengersButtons.Length];

        

        InitializeBodyParts();
        //Coroutines
        StartCoroutine(CheckSitPlayersCoroutine());
    }

    void Update()
    {
        float _horizontalAxis = 0;
        float _verticalAxis = 0;

#if UNITY_STANDALONE
        if (sitDriver != null && sitDriver.tag == "Player")
        {
            _horizontalAxis = Input.GetAxis("Horizontal");
            _verticalAxis = Input.GetAxis("Vertical");

        }
#endif
#if UNITY_ANDROID || UNITY_IPHONE//|| UNITY_IOS

        /*if (joystick != null)
            _horizontalAxis = joystick.Horizontal;#1#

#endif
        

        _horizontalAxis = _carRawControls.SteerData;
        _verticalAxis = _carRawControls.ForceData;
        
        float rawForceData = 0;
        float rawBrakeData = 0;
        
        if (_carRawControls.ForceData > 0 && _carRawControls.BrakeData < 1)
            rawForceData = _carRawControls.ForceData;
        else if (CurrentSpeed > 0 && _carRawControls.ForceData < 1 && _carRawControls.BrakeData > 0)
        {
            rawForceData = 0;
            rawBrakeData = 1;
        } else if (CurrentSpeed < 1 && _carRawControls.ForceData < 1 && _carRawControls.BrakeData > 0)
        {
            rawForceData = _carRawControls.BrakeData;
            rawBrakeData = 0;
        } else if (CurrentSpeed < 1 && _carRawControls.ForceData > 1 && _carRawControls.BrakeData < 0)
        {
            rawForceData = 0;
            rawBrakeData = 1;
        }

        
        _carRawControls.ClutchData = 0;

        /*_carController._gasInput = rawForceData;
        _carController._steerInput = _horizontalAxis;
        _carRawControls.SteerData = _horizontalAxis;
        _carController._brakeInput = rawBrakeData;
        _carController.clutchInput = _carRawControls.ClutchData;
        #1#

        //Functions
        UpdateGUI();
        UpdateButtons();
        UpdateCarInfo();
        //FmodUpdateRPM();
    }

    private void FixedUpdate()
    {
        //CAMERA
        UpdateCarCamera();
    }

    #endregion


    #region Initializers
    
    private void InitializeBodyParts()
    {
        GameObject bodyColliders = Utils.GetChildByName("CarCollider", this.gameObject);
        _allBodyParts = new GameObject[bodyColliders.transform.childCount];
        for (int i = 0; i < bodyColliders.transform.childCount; i++)
            _allBodyParts[i] = bodyColliders.transform.GetChild(i).gameObject;
    }


    #endregion


    #region CarPhysics


    void UpdateCarCamera()
    {
        if (_mainCamera != null)
        {
            if (_mainCamera.GetComponent<CamControl>().carCameraState == 0)
            {
                camCarTarget.transform.localPosition = new Vector3(camCarTarget.transform.localPosition.x,
                    Mathf.Lerp(camCarTarget.transform.localPosition.y, _yCamTargetPref, 0.1f),
                    camCarTarget.transform.localPosition.z);
                _mainCamera.GetComponent<CamControl>().offsetBuff = (float)Math.Round(Mathf.Lerp(_mainCamera.GetComponent<CamControl>().offsetBuff, -6f, 3f * Time.fixedDeltaTime), 7);
                _mainCamera.GetComponent<CamControl>().currentMinLimit = 18;
            }
            else
            {
                camCarTarget.transform.localPosition = new Vector3(camCarTarget.transform.localPosition.x,
                    Mathf.Lerp(camCarTarget.transform.localPosition.y, _yCamTargetPref + 1f * _mainCamera.GetComponent<CamControl>().carCameraState, 0.1f),
                    camCarTarget.transform.localPosition.z);
                if (_mainCamera.GetComponent<CamControl>().carCameraState == 1)
                {
                    _mainCamera.GetComponent<CamControl>().offsetBuff = (float)Math.Round(Mathf.Lerp(_mainCamera.GetComponent<CamControl>().offsetBuff, -7.5f, 3f * Time.fixedDeltaTime), 7);
                    _mainCamera.GetComponent<CamControl>().limit = 30;
                    _mainCamera.GetComponent<CamControl>().currentMinLimit = 30;
                }
            }

            if (CurrentSpeed > 10 && _mainCamera.GetComponent<CamControl>().panelCamIsPressed == false && _mainCamera.GetComponent<CamControl>().panelNotPressedTime / 2 >= 1)
            {
                float currentAngle = transform.rotation.eulerAngles.y;
                float startAngle = _mainCamera.GetComponent<CamControl>().yAngleTemp;
                float interpolatedAngle = Mathf.LerpAngle(startAngle, currentAngle, 3f * Time.fixedDeltaTime);
                _mainCamera.GetComponent<CamControl>().yAngleTemp = interpolatedAngle;
            }
            else if (CurrentSpeed < -10 && _mainCamera.GetComponent<CamControl>().panelCamIsPressed == false && _mainCamera.GetComponent<CamControl>().panelNotPressedTime / 2 >= 1)
            {
                float currentAngle = transform.rotation.eulerAngles.y;
                currentAngle = currentAngle + 180f;
                if (currentAngle > 360f)
                {
                    currentAngle -= 360f;
                }
                float startAngle = _mainCamera.GetComponent<CamControl>().yAngleTemp;
                float interpolatedAngle = Mathf.LerpAngle(startAngle, currentAngle, 3f * Time.fixedDeltaTime);
                _mainCamera.GetComponent<CamControl>().yAngleTemp = interpolatedAngle;
            }


            if (CurrentSpeed > 70)
            {
                if (_mainCamera.GetComponent<CamControl>().carCameraState == 0)
                    _mainCamera.GetComponent<CamControl>().offsetBuff = Mathf.Lerp(_mainCamera.GetComponent<CamControl>().offsetBuff, -10f, (float)((_carRigidBody.linearVelocity.magnitude - (70 / 3.6)) * 0.1f * Time.fixedDeltaTime));
                else if (_mainCamera.GetComponent<CamControl>().carCameraState == 1)
                    _mainCamera.GetComponent<CamControl>().offsetBuff = Mathf.Lerp(_mainCamera.GetComponent<CamControl>().offsetBuff, -11.5f, (float)((_carRigidBody.linearVelocity.magnitude - (70 / 3.6)) * 0.1f * Time.fixedDeltaTime));
            }
        }
    }

    public void UpdateCarInfo()
    {
        /*CurrentRPM = _carController.engineRPM;
        CurrentSpeed = _carController.speed;
        CurrentGear = _carController.currentGear;
        CurrentMaxRPM = _carController.maxEngineRPM;
        CurrentMinRPM = _carController.minEngineRPM;#1#
    }
    

    private float _oldRPM;
    public void UpdateGUI()
    {
        if (_speedGUI != null && _transmissionGUI != null)
        {
            _speedGUI.text = Math.Round(CurrentSpeed, 0) + "";
            _transmissionGUI.text = CurrentGear + "";
            if (_oldRPM < CurrentRPM)
                _rpmGUI.fillAmount = (float)ConvertRange(CurrentRPM, CurrentMinRPM, CurrentMaxRPM, minRPMGUI, maxRPMGUI);
            else
                _rpmGUI.fillAmount = (float)ConvertRange(CurrentRPM, CurrentMinRPM, CurrentMaxRPM, minRPMGUI, maxRPMGUI);

            _oldRPM = CurrentRPM;
        }
    }

    public static double ConvertRange(double oldValue, double oldMin, double oldMax, double newMin, double newMax)
    {
        if (oldMax == oldMin)
            return 0;
        double newValue = newMin + (oldValue - oldMin) * (newMax - newMin) / (oldMax - oldMin);
        return newValue;
    }

    public void UpdateButtons()
    {
        if (sitDriver != null && sitDriver != _mainPlayer)
        {
            sitDriverButton.GetComponentInChildren<ButtonLoad>().isBlocked = true;
            sitDriverButton.GetComponentInChildren<LookAt>().isLocked = true;
        }
        else
        {
            sitDriverButton.GetComponentInChildren<ButtonLoad>().isBlocked = false;
            sitDriverButton.GetComponentInChildren<LookAt>().isLocked = false;
        }


        for (int i = 0; i < sitPassengersButtons.Length; i++)
        {
            if (sitPassengers[i] != null && sitPassengers[i] != _mainPlayer)
            {
                sitPassengersButtons[i].GetComponentInChildren<ButtonLoad>().isBlocked = true;
                sitPassengersButtons[i].GetComponentInChildren<LookAt>().isLocked = true;
            }
            else
            {
                sitPassengersButtons[i].GetComponentInChildren<ButtonLoad>().isBlocked = false;
                sitPassengersButtons[i].GetComponentInChildren<LookAt>().isLocked = false;
            }
        }

        float distanceCurrent = 0f;
        GameObject minButton = null;
        for (int i = -1; i < sitPassengersButtons.Length; i++)
        {
            if (i == -1)
            {
                float distanceHit = Vector3.Distance(_uiDistance.transform.position, sitDriverButton.transform.position);

                if (distanceCurrent == 0)
                {
                    distanceCurrent = distanceHit;
                    minButton = sitDriverButton;
                }
                else if (distanceCurrent > distanceHit)
                {
                    distanceCurrent = distanceHit;
                    minButton = sitDriverButton;
                }

            }
            else
            {
                float distanceHit = Vector3.Distance(_uiDistance.transform.position, sitPassengersButtons[i].transform.position);

                if (distanceCurrent == 0)
                {
                    distanceCurrent = distanceHit;
                    minButton = sitPassengersButtons[i];
                }
                else if (distanceCurrent > distanceHit)
                {
                    distanceCurrent = distanceHit;
                    minButton = sitPassengersButtons[i];
                }
            }
        }
        for (int i = -1; i < sitPassengersButtons.Length; i++)
        {
            if (i == -1)
            {
                if (sitDriverButton.gameObject == minButton)
                    sitDriverButton.GetComponentInChildren<LookAt>().isLocked = false;
                else
                    sitDriverButton.GetComponentInChildren<LookAt>().isLocked = true;
            }
            else
            {
                if (sitPassengersButtons[i].gameObject == minButton)
                    sitPassengersButtons[i].GetComponentInChildren<LookAt>().isLocked = false;
                else
                    sitPassengersButtons[i].GetComponentInChildren<LookAt>().isLocked = true;
            }
        }
    }


    #endregion


    #region Events

    public void OnSit(int buttonInstanceID)
    {
        if (sitDriverButton.GetComponentInChildren<ButtonLoad>().GetInstanceID() == buttonInstanceID)
        {
            if (sitDriver == null)
            {
                if (InitializeSitVars(0))
                {
                    sitDriver = _mainPlayer;
                    isEngineRunning = true;
                    PlayDoorSound();
                }
                
            }
        }
        else
        {
            for (int i = 0; i < sitPassengersButtons.Length; i++)
            {
                GameObject passengerButton = sitPassengersButtons[i];
                if (passengerButton.GetComponentInChildren<ButtonLoad>().GetInstanceID() == buttonInstanceID)
                {
                    if (sitPassengers[i] == null)
                    {
                        if (InitializeSitVars(i + 1))
                        {
                            sitPassengers[i] = _mainPlayer;
                            PlayDoorSound();
                        }
                    }
                }
            }
        }
    }

    public void OnPlayerExit()
    {
        if (_mainPlayer.GetComponent<ScriptPlay>().inCarState == 0)
        {
            if (DestructorExit(0))
            {
                isEngineRunning = false;
                PlayDoorSound();
                PlayShutdownSound();
            }
            
        }
        else if (_mainPlayer.GetComponent<ScriptPlay>().inCarState > 0)
        {
            if (DestructorExit(_mainPlayer.GetComponent<ScriptPlay>().inCarState))
                PlayDoorSound();
        }
    }


    public void PlaySwitchGearSound()
    {
        GameObject switchGearSound = Utils.GetChildByName("SwitchGearSound", transform.gameObject);
        switchGearSound.SendMessage("Play");
    }
    public void PlayDoorSound()
    {
        GameObject doorSound = Utils.GetChildByName("DoorSound", transform.gameObject);
        doorSound.SendMessage("Play");
    }
    public void PlayShutdownSound()
    {
        GameObject exhaustSound = Utils.GetChildByName("ExhaustSound", transform.gameObject);
        exhaustSound.SendMessage("Play");
    }

    #endregion


    #region Coroutines

    IEnumerator CheckSitPlayersCoroutine()
    {
        while (true) 
        {
            if (sitDriver != _mainPlayer && sitDriver != null)
            {
                Collider[] colList = sitDriver.GetComponentsInChildren<Collider>();
                foreach (Collider col in colList)
                {
                    col.enabled = false;
                }
                sitDriver.transform.position = Utils.GetChildByName("SitButtons", this.gameObject).transform.position;
                Debug.Log(sitDriver.transform.position + " " + sitDriverButton.transform.position);
                sitDriver.transform.localScale = Vector3.zero;
            }
            else if (sitDriver != null)
            {
                sitDriver.transform.position = sitDriverButton.transform.position;
            }
            for (int i = 0; i < sitPassengers.Length; i++)
                if (sitPassengers[i] != null)
                    sitPassengers[i].transform.position = sitPassengersButtons[i].transform.position;

            yield return new WaitForSeconds(0.1f);
        }
    }

    #endregion


    #region Controll Buttons
    
    public void OnForceDown()
    {
        _carRawControls.ForceData += 1.0f;
        
    }

    public void OnForceUp()
    {
        _carRawControls.ForceData = 0;
    }

    public void OnBreakDown()
    {
        _carRawControls.BrakeData += 1f;
    }

    public void OnBreakUp()
    {
        _carRawControls.BrakeData = 0;
    }

    public void OnLeftDown()
    {
        _carRawControls.SteerData -= 1.0f;
    }

    public void OnLeftUp()
    {
        _carRawControls.SteerData += 1.0f;
    }

    public void OnRightDown()
    {
        _carRawControls.SteerData += 1.0f;
    }

    public void OnRightUp()
    {
        _carRawControls.SteerData -= 1.0f;
    }

    public void OnCameraButtonDown()
    {
        if (_mainCamera != null)
        {
            if (_mainCamera.GetComponent<CamControl>().carCameraState >= 1)
                _mainCamera.GetComponent<CamControl>().carCameraState = 0;
            else
                _mainCamera.GetComponent<CamControl>().carCameraState++;
        }
    }
    #endregion


    #region FMOD_Engine
    
    /*public void FmodUpdateRPM()
    {
        if (exhaustEmitter != null)
        {
            exhaustEmitter.enabled = isEngineRunning;
        }
        

        if (exhaustEmitter != null && exhaustEmitter.enabled)
        {
            exhaustEmitter.SetParameter("RPM", CurrentRPM);
            exhaustEmitter.SetParameter("Load", CurrentLoadEngine);
            gearEmitter.SetParameter("Load", CurrentLoadEngine);
        }

    }#1#

    #endregion


    #region Utils

    

    public bool DestructorExit(int state)
    {
        Vector3 exitCoord = Vector3.positiveInfinity;
        if (state == 0)
            exitCoord = ExitCoordByTriggers(forDriver);
        else
            exitCoord = ExitCoordByTriggers(forPassanger[state - 1]);

        if (exitCoord.x == Vector3.positiveInfinity.x)
            return false;

        int buttonID = state - 1;
        _mainPlayer.GetComponent<ScriptPlay>().inCarState = -1;

        _mainPlayer.GetComponentInChildren<UIDistance>().enabled = true;        
        Utils.GetChildByTagName("CarButtons", this.gameObject).SetActive(true);
        _mainCamera.GetComponent<CamControl>().target = Utils.GetChildByName("CamTarget", _mainPlayer).transform;

        GameObject footControlsObject = Utils.GetChildByName("FootControls", _mainCanvas);
        footControlsObject.SetActive(true);
        GameObject carControlsObject = Utils.GetChildByName("CarControls", _mainCanvas);
        carControlsObject.SetActive(false);

        GameObject exitButton = Utils.GetChildByName("ExitCarButton", carControlsObject);
        exitButton.GetComponent<ButtonConnector>().target = null;

        if (state > 0)
        {
            Utils.GetChildByName("ForceButton", carControlsObject).GetComponent<ButtonConnector>().gameObject.SetActive(true);
            Utils.GetChildByName("BreakButton", carControlsObject).GetComponent<ButtonConnector>().gameObject.SetActive(true);
            Utils.GetChildByName("CarJoystick", carControlsObject).gameObject.SetActive(true);
            Utils.GetChildByName("CameraCarButton", carControlsObject).GetComponent<ButtonConnector>().target = null;

            GameObject speedometer = Utils.GetChildByName("Speedometer", carControlsObject);
            speedometer.SetActive(true);

            sitPassengers[buttonID] = null;
        }
        else
        {
            Utils.GetChildByName("ForceButton", carControlsObject).GetComponent<ButtonConnector>().target = null;
            Utils.GetChildByName("BreakButton", carControlsObject).GetComponent<ButtonConnector>().target = null;
            Utils.GetChildByName("LeftButton", carControlsObject).GetComponent<ButtonConnector>().target = null;
            Utils.GetChildByName("RightButton", carControlsObject).GetComponent<ButtonConnector>().target = null;

            _speedGUI = null;
            _transmissionGUI = null;
            _rpmGUI = null;
            joystick = null;

            sitDriver = null;
        }

        int origObstacles = _mainCamera.GetComponent<CamControl>().obstacles;
        int offCurrentLayer = 1 << LayerID;
        _mainCamera.GetComponent<CamControl>().obstacles = origObstacles ^ offCurrentLayer;
        _mainCamera.GetComponent<CamControl>().currentCarSit = null;
        _mainCamera.GetComponent<CamControl>().limit = 80;
        _mainCamera.GetComponent<CamControl>().offsetBuff = -5;

        _mainPlayer.SendMessage("OnExitCar");
        _mainPlayer.GetComponent<CharacterController>().radius = characterBaseRadius;
        _mainPlayer.GetComponent<CharacterController>().height = characterBaseHeight;

        _mainPlayer.GetComponent<ScriptPlay>().toTeleport = exitCoord;

        _mainCamera = null;
        _mainCanvas = null;
        return true;
    }

    public bool InitializeSitVars(int state)
    {
        _mainCamera = Utils.FindObjects("MainCamera")[0];
        _mainCanvas = Utils.FindObjects("Canvas")[0];
        if (_mainPlayer.GetComponent<ScriptPlay>().inCarState < 0)
        {
            _mainPlayer.GetComponent<ScriptPlay>().inCarState = state;

            _mainPlayer.GetComponentInChildren<UIDistance>().DisableButtons();
            Utils.GetChildByTagName("CarButtons", this.gameObject).SetActive(false);
            _mainCamera.GetComponent<CamControl>().target = camCarTarget.transform;

            GameObject footControlsObject = Utils.GetChildByName("FootControls", _mainCanvas);
            footControlsObject.SetActive(false);
            GameObject carControlsObject = Utils.GetChildByName("CarControls", _mainCanvas);
            carControlsObject.SetActive(true);

            GameObject exitButton = Utils.GetChildByName("ExitCarButton", carControlsObject);
            exitButton.GetComponent<ButtonConnector>().target = this.gameObject;
            exitButton.GetComponent<ButtonConnector>().functionNameDown = "OnPlayerExit";

            if (state > 0)
            {
                Utils.GetChildByName("ForceButton", carControlsObject).GetComponent<ButtonConnector>().gameObject.SetActive(false);
                Utils.GetChildByName("BreakButton", carControlsObject).GetComponent<ButtonConnector>().gameObject.SetActive(false);
                Utils.GetChildByName("LeftButton", carControlsObject).GetComponent<ButtonConnector>().gameObject.SetActive(false);
                Utils.GetChildByName("RightButton", carControlsObject).GetComponent<ButtonConnector>().gameObject.SetActive(false);
                Utils.GetChildByName("CameraCarButton", carControlsObject).GetComponent<ButtonConnector>().target = this.gameObject;

                GameObject speedometer = Utils.GetChildByName("Speedometer", carControlsObject);
                speedometer.SetActive(false);

                Utils.GetChildByName("CarJoystick", carControlsObject).gameObject.SetActive(false);
            }
            else
            {
                Utils.GetChildByName("ForceButton", carControlsObject).GetComponent<ButtonConnector>().target = this.gameObject;
                Utils.GetChildByName("BreakButton", carControlsObject).GetComponent<ButtonConnector>().target = this.gameObject;
                Utils.GetChildByName("LeftButton", carControlsObject).GetComponent<ButtonConnector>().target = this.gameObject;
                Utils.GetChildByName("RightButton", carControlsObject).GetComponent<ButtonConnector>().target = this.gameObject;
                Utils.GetChildByName("CameraCarButton", carControlsObject).GetComponent<ButtonConnector>().target = this.gameObject;

                GameObject speedometer = Utils.GetChildByName("Speedometer", carControlsObject);
                _speedGUI = Utils.GetChildByName("Speed", speedometer).GetComponent<TextMeshProUGUI>();
                _transmissionGUI = Utils.GetChildByName("Transmission", speedometer).GetComponent<TextMeshProUGUI>();
                _rpmGUI = Utils.GetChildByName("RPM", speedometer).GetComponent<Image>();

                joystick = Utils.GetChildByName("CarJoystick", carControlsObject).GetComponent<FixedJoystick>();
            }


            int origObstacles = _mainCamera.GetComponent<CamControl>().obstacles;
            int offCurrentLayer = 1 << LayerID;
            _mainCamera.GetComponent<CamControl>().obstacles = origObstacles ^ offCurrentLayer;
            _mainCamera.GetComponent<CamControl>().currentCarSit = this.transform.gameObject;
            _mainCamera.GetComponent<CamControl>().xAngleTemp = 16f;

            _carRawControls.SteerData = 0;
            _carRawControls.ForceData = 0;

            _mainPlayer.SendMessage("OnSitCar");
            characterBaseHeight = _mainPlayer.GetComponent<CharacterController>().height;
            characterBaseRadius = _mainPlayer.GetComponent<CharacterController>().radius;
            _mainPlayer.GetComponent<CharacterController>().radius = 0;
            _mainPlayer.GetComponent<CharacterController>().height = 0;
            return true;
        }
        return false;
    }

    public Vector3 ExitCoordByTriggers(ExitTriggerPool pool)
    {
        GameObject[] triggers = pool.triggers;

        for (int i = 0; i < triggers.Length; i++)
        {
            BoxCollider trigger = triggers[i].GetComponent<BoxCollider>();
            Vector3 center = trigger.transform.position + trigger.center;
            Vector3 halfExtents = trigger.size / 2;

            Collider[] results = Physics.OverlapBox(center, halfExtents, trigger.transform.rotation);

            bool isBlocked = false;
            if (results.Length > 0)
            {
                foreach (Collider collidedCollider in results)
                {
                    if (isBlocked)
                        continue;

                    bool itsBodyPart = false;
                    if (collidedCollider == trigger) continue;
                    if (collidedCollider.isTrigger) continue;

                    foreach (GameObject bodyPart in _allBodyParts)
                    {
                        if (itsBodyPart)
                            continue;

                        if (collidedCollider.gameObject == bodyPart)
                            itsBodyPart = true;

                    }

                    int currLayer = (layersForTrigger.value >> collidedCollider.gameObject.layer & 1);

                    if (!itsBodyPart && currLayer == 1)
                        isBlocked = true;

                }
            }
            if (!isBlocked)
                return center;

        }

        return Vector3.positiveInfinity;
    }
    
    #endregion
    */

}