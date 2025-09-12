using JetBrains.Annotations;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UIDistance : MonoBehaviour
{
    [Header("Distation to object")]
    public int UIObjectDistance = 16;
    public bool isEnabled = true;

    public void DisableButtons()
    {
        GameObject[] gameObjects = GameObject.FindGameObjectsWithTag("UIButton");

        foreach (GameObject button in gameObjects)
        {
            Animator anim = button.GetComponent<Animator>();
            anim.Play("Destroy");
            button.GetComponent<LookAt>().isActive = false;
            this.enabled = false;
            //isEnabled = false;
        }
    }

    void Update()
    {
        /*if (!isEnabled)
            return;*/

        GameObject[] gameObjects = GameObject.FindGameObjectsWithTag("UIButton");

        foreach (GameObject button in gameObjects)
        {
            float DistanceHit = Vector3.Distance(transform.position, button.transform.position);

            float showDistance = button.GetComponent<LookAt>().distanceToShow;

            if (DistanceHit > showDistance || button.GetComponent<LookAt>().isLocked)
            {
                if (button.GetComponent<LookAt>().isActive)
                {
                    Animator anim = button.GetComponent<Animator>();
                    anim.Play("Destroy");
                    button.GetComponent<LookAt>().isActive = false;
                }

                //button.SetActive(false);
            }
            else
            {
                if (!button.GetComponent<LookAt>().isActive)
                {
                    Animator anim = button.GetComponent<Animator>();
                    if (button.activeSelf)
                    {
                        if (!button.GetComponent<LookAt>().isLocked)
                        {
                            anim.Play("CreateButton");
                            button.GetComponent<LookAt>().isActive = true;
                        }
                    }

                    //button.SetActive(true);
                }
            }
        }
    }
}
