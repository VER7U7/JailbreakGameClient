using NetworkDirect.Directors;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        [SerializeField] private ConnectionManager connectionManager; 
        
        private void Start()
        {
            mainNetworkUI = GameObject.Find("NetControls");
            netHeaderUI = GameObject.Find("NetHeader");
            netConnectingUI = GameObject.Find("NetConnecting");
            netDisconnectedUI = GameObject.Find("NetDisconnected");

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
            } else if (connectionManager.currentConnectionState == ConnectionState.Error ||
                       connectionManager.currentConnectionState == ConnectionState.Disconnected)
            {
                ToggleMainNetworkUI(true);
                ToggleNetConnectingUI(false);
                ToggleNetDisconnectedUI(true);

                GameObject.Find("NetDisconnectReason").GetComponent<TextMeshProUGUI>().text = PlayStateDirector.Instance().disconnectReason.ToString();
                GameObject.Find("NetReconnect").GetComponent<Button>().onClick.AddListener(() =>
                {
                    connectionManager.StartHandshakeProcess();
                });
            }
            else
            {
                ToggleMainNetworkUI(false);
                ToggleNetConnectingUI(false);
                ToggleNetDisconnectedUI(false);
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