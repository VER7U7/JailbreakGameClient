using NetworkDirect.Directors;
using TMPro;
using UnityEngine;
using UnityEngine.Diagnostics;
using UnityEngine.UI;
using CustomUtils;
using Utils = CustomUtils.Utils;

namespace NetworkDirect.Gameplay.Directors
{
    public class NetworkUIDirector : MonoBehaviour
    {
        [SerializeField] private GameObject mainNetworkUI;
        [SerializeField] private GameObject netHeaderUI;
        [SerializeField] private GameObject netConnectingUI;
        [SerializeField] private GameObject netDisconnectedUI;
        
        [SerializeField] private bool netMainEnabled = false;
        [SerializeField] private bool netConnectingEnabled = false;
        [SerializeField] private bool netDisconnectedEnabled = false;
        [SerializeField] private bool netReconnectHandlerAdded = false;
        [SerializeField] private bool onceReasonUpdate = false;

        [SerializeField] private ConnectionManager connectionManager; 
        
        private void Start()
        {
            mainNetworkUI = Utils.GetChildByName("NetPanel", GameObject.Find("NetControls"));
            
            netHeaderUI = Utils.GetChildByName("NetHeader", mainNetworkUI);
            netConnectingUI = Utils.GetChildByName("NetConnecting", mainNetworkUI);
            netDisconnectedUI = Utils.GetChildByName("NetDisconnected", mainNetworkUI);

            netDisconnectedUI.SetActive(false);
            netConnectingUI.SetActive(false);
            mainNetworkUI.SetActive(false);

        }

        void Update()
        {
            if (connectionManager == null)
                return;
            
            if (connectionManager.currentConnectionState == ConnectionState.Connecting)
            {
                ToggleMainNetworkUI(true);
                ToggleNetConnectingUI(true);
                ToggleNetDisconnectedUI(false);
                ResetReasonUpdateText();
            } else if (connectionManager.currentConnectionState == ConnectionState.Error ||
                       connectionManager.currentConnectionState == ConnectionState.Disconnected)
            {
                ToggleMainNetworkUI(true);
                ToggleNetConnectingUI(false);
                ToggleNetDisconnectedUI(true);

                UpdateReasonText();
                
                SetupReconnectListener();
            }
            else
            {
                ToggleMainNetworkUI(false);
                ToggleNetConnectingUI(false);
                ToggleNetDisconnectedUI(false);
                ResetReasonUpdateText();
            }
        }

        private void ResetReasonUpdateText()
        {
            onceReasonUpdate = false;
        }

        private void UpdateReasonText()
        {
            if (!onceReasonUpdate)
            {
                Utils.GetChildByName("NetDisconnectReason", netDisconnectedUI).GetComponent<TextMeshProUGUI>().text = PlayStateDirector.Instance().disconnectReason.ToString();
                onceReasonUpdate = true;
            }
        }

        private void SetupReconnectListener()
        {
            if (!netReconnectHandlerAdded)
            {
                Utils.GetChildByName("NetReconnect", netDisconnectedUI).GetComponent<Button>().onClick.AddListener(() =>
                {
                    connectionManager.StartHandshakeProcess();
                });
                netReconnectHandlerAdded = true;
            }
        }

        private void ToggleMainNetworkUI(bool propEnabled)
        {
            if (netMainEnabled != propEnabled)
            {
                mainNetworkUI.SetActive(propEnabled);
                netMainEnabled = propEnabled;
            }
        }
        
        private void ToggleNetConnectingUI(bool propEnabled)
        {
            if (netConnectingEnabled != propEnabled)
            {
                netConnectingUI.SetActive(propEnabled);
                netConnectingEnabled = propEnabled;
            }
        }
        
        private void ToggleNetDisconnectedUI(bool propEnabled)
        {
            if (netDisconnectedEnabled != propEnabled)
            {
                netDisconnectedUI.SetActive(propEnabled);
                netDisconnectedEnabled = propEnabled;
            }
        }
        
    }
}