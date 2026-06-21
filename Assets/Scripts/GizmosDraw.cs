using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GizmosDraw : MonoBehaviour
{
    public Vector3 target = new Vector3(2, 3, 4);
    public Vector3 from = new Vector3(1,1,1);

    public bool multiDraw = false;
    private List<Vector3[]> allDraws = new List<Vector3[]>();


    // Update is called once per frame
    void OnDrawGizmos()
    {
        if (multiDraw)
        {
            Gizmos.color = Color.red;
            for(int i = 0; i < allDraws.Count; i++) {
                Gizmos.DrawLine(allDraws[i][0], allDraws[i][1]);
            }
            allDraws.Clear();
        } else
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(from, target);
        }
    }

    public void SetGismos(Vector3 f, Vector3 tar)
    {
        from = f;
        target = tar;
    }

    public void AddGismos(Vector3 f, Vector3 tar)
    {
        Vector3[] array = new Vector3[2];
        array[0] = f;
        array[1] = tar;
        allDraws.Add(array);
    }
}
