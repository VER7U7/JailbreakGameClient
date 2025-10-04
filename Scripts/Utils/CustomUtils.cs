using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CustomUtils
{
    public class Utils : MonoBehaviour
    { 
        public static bool IsValid(Vector3 v)
        {
             return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                    float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
        }
        
        public static GameObject[] FindObjects(string tag)
        {
            GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
            GameObject[] objectsRes = new GameObject[0];

            foreach (GameObject obj in objects)
            {
                if (obj.tag == tag)
                {
                    GameObject[] buffer = objectsRes;
                    objectsRes = new GameObject[objectsRes.Length + 1];
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        objectsRes[i] = buffer[i];
                    }
                    objectsRes[buffer.Length] = obj;
                }
            }
            return objectsRes;
        }

        public static float NormalizeAngle(float angle)
        {
            if (angle > 180) angle -= 360;
            return angle;
        }

        public static GameObject[] FindObjectsByName(string name)
        {
            GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
            GameObject[] objectsRes = new GameObject[0];

            foreach (GameObject obj in objects)
            {
                if (obj.name == name)
                {
                    GameObject[] buffer = objectsRes;
                    objectsRes = new GameObject[objectsRes.Length + 1];
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        objectsRes[i] = buffer[i];
                    }
                    objectsRes[buffer.Length] = obj;
                }
            }
            return objectsRes;
        }
        
        public static GameObject FindFirstObjectByName(string name)
        {
            GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();

            foreach (GameObject obj in objects)
            {
                if (obj.name == name)
                {
                    return obj;
                }
            }
            return null;
        }

        public static GameObject GetChildByTagName(String childTagName, GameObject whereLookFor)
        {
            for (int i = 0; i < whereLookFor.transform.childCount; i++)
            {
                if (whereLookFor.transform.GetChild(i).tag == childTagName)
                {
                    return whereLookFor.transform.GetChild(i).gameObject;
                }
            }
            return null;
        }

        public static GameObject[] GetChildsByTagName(String childTagName, GameObject whereLookFor)
        {
            List<GameObject> all_objects = new List<GameObject>();
            for (int i = 0; i < whereLookFor.transform.childCount; i++)
            {
                if (whereLookFor.transform.GetChild(i).tag == childTagName)
                {
                    all_objects.Add(whereLookFor.transform.GetChild(i).gameObject);
                }
            }
            return all_objects.ToArray();
        }

        public static GameObject GetChildByName(String childName, GameObject whereLookFor)
        {
            for (int i = 0; i < whereLookFor.transform.childCount; i++)
            {
                if (whereLookFor.transform.GetChild(i).name == childName)
                {
                    return whereLookFor.transform.GetChild(i).gameObject;
                }
            }
            return null;
        }

        public static GameObject[] GetChildsByName(String childName, GameObject whereLookFor)
        {
            List<GameObject> all_objects = new List<GameObject>();
            for (int i = 0; i < whereLookFor.transform.childCount; i++)
            {
                if (whereLookFor.transform.GetChild(i).name == childName)
                {
                    all_objects.Add(whereLookFor.transform.GetChild(i).gameObject);
                }
            }
            return all_objects.ToArray();
        }

        public static float Interpolate(float y1, float y2, float x1, float x2, float x)
        {
            float y = y1 + (y2 - y1) * (x - x1) / (x2 - x1);
            return y;
        }


    }



}
