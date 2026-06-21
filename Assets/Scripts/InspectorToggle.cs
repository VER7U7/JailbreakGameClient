using UnityEngine;

public class InspectorToggle : MonoBehaviour
{
    public GameObject inspectorCanvas;
    public GameObject hierarhyCanvas;

    public bool hasEnabled = false;

    public void Start()
    {
        inspectorCanvas.SetActive(hasEnabled);
        hierarhyCanvas.SetActive(hasEnabled);
    }
    
    public void Toggle()
    {
        hasEnabled = !hasEnabled;
        inspectorCanvas.SetActive(hasEnabled);
        hierarhyCanvas.SetActive(hasEnabled);
    }
}
