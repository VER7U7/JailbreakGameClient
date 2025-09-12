using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class FPScounter : MonoBehaviour
{
    private TextMeshProUGUI fpsText;
    private float deltaTime;
    private StringBuilder sb = new StringBuilder(); // �������� StringBuilder ��� ������������ ������
    public CarController controller;

    // �������� ���������� ������ (� ��������)
    private float updateInterval = 0.2f;
    private float nextUpdate = 0f; // ����� ���������� ����������

    void Start()
    {
        fpsText = GetComponent<TextMeshProUGUI>();
        Application.targetFrameRate = 120;
        nextUpdate = Time.time + updateInterval;
    }

    void Update()
    {
        deltaTime += (Time.deltaTime - deltaTime) * 0.1f;

        // ��������� ����� ������ ���� �������� ��������
        if (Time.time >= nextUpdate)
        {
            float fps = 1.0f / deltaTime;
            sb.Clear(); // ������� StringBuilder ����� ��������������
            sb.Append("FPS: ").Append(Mathf.Ceil(fps).ToString());
            //sb.Append(" \nRPM: ").Append(controller.CurrentRPM);
            fpsText.text = sb.ToString();
            // ������������� ����� ���������� ����������
            nextUpdate = Time.time + updateInterval;
        }
    }
}
