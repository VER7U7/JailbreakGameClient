using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class UnderwaterEffect : MonoBehaviour
{
    [Header("Post-Processing")]
    public Material waterMaterial;
    
    public WaterRuntime waterRuntime;
    public float waterHeightOffset;
    public float occupancyRate = 0;

    private Camera mainCamera;
    public Camera uiCamera;

    [Range(0, 2)]
    public int downsample = 1;
    
    [Header("RenderTexture Settings")]
    public int width = 1920;
    public int height = 1080;
    public int depthBuffer = 16;
    public RenderTextureFormat format = RenderTextureFormat.ARGB32;

    private RenderTexture renderTexture;
    private CommandBuffer commandBuffer1;
    private CommandBuffer commandBuffer2;
    
    

    private void Start()
    {
        mainCamera = GetComponent<Camera>();
        width = Screen.width / downsample;
        height = Screen.height / downsample;
        
        renderTexture = new RenderTexture(Screen.width, Screen.height, 16);
        //mainCamera.targetTexture = renderTexture;
        renderTexture.name = "Custom Render Texture";
        
        commandBuffer1 = new CommandBuffer();
        commandBuffer1.name = "Custom Set Target";
        
        commandBuffer2 = new CommandBuffer();
        commandBuffer2.name = "Set New Texture";

        // Добавляем команду: рендерить в рендер-текстуру
        //commandBuffer1.Blit(BuiltinRenderTextureType.CameraTarget, renderTexture);
        commandBuffer1.SetRenderTarget(renderTexture);
        commandBuffer1.ClearRenderTarget(true, true, Color.clear);
        mainCamera.AddCommandBuffer(CameraEvent.BeforeForwardOpaque, commandBuffer1);

        // Добавляем команду: применять шейдер
        commandBuffer2.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        commandBuffer2.Blit(renderTexture, BuiltinRenderTextureType.CameraTarget, waterMaterial);


        // Добавляем командный буфер после рендера
        mainCamera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, commandBuffer2);
        

        // Создаём временную текстуру для хранения кадра
        /*tempRenderTexture = new RenderTexture(width, height, 0);
        
        underwaterBuffer = new CommandBuffer { name = "UnderwaterEffect" };

        // Сначала копируем текущее изображение в tempRenderTexture
        //underwaterBuffer.Blit(BuiltinRenderTextureType.CameraTarget, tempRenderTexture);
        
        // Затем применяем подводный эффект, используя tempRenderTexture как источник
        underwaterBuffer.Blit(BuiltinRenderTextureType.CameraTarget, BuiltinRenderTextureType.CameraTarget, waterMaterial);

        mainCamera.AddCommandBuffer(CameraEvent.AfterImageEffects, underwaterBuffer);*/
    }

    /*void OnPreRender()
    {
        
        sharedRT = RenderTexture.GetTemporary(width, height, depthBuffer, format);
        mainCamera.targetTexture = sharedRT;
        Debug.Log("Pre render");
    }
    
    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (waterMaterial != null)
            Graphics.Blit(source, destination, waterMaterial);
        else
            Graphics.Blit(source, destination);
        
        Debug.Log("Render image");
    }

    void OnPostRender()
    {
        mainCamera.targetTexture = null;
        
        RenderTexture.ReleaseTemporary(sharedRT);
        
        Debug.Log("Post render");
    }*/


    /*public RenderTexture renderTexture;

    void OnPreRender()
    {
        renderTexture = RenderTexture.GetTemporary(width, height, 16, RenderTextureFormat.ARGB32);
        mainCamera.targetTexture = renderTexture;
        
        Debug.Log("MAIN Pre Render");
    }

    private void OnPostRender()
    {
        mainCamera.targetTexture = null;
        if (waterMaterial != null)
            Graphics.Blit(renderTexture, null as RenderTexture, waterMaterial);
        else
            Graphics.Blit(renderTexture, null as RenderTexture);
        
        
        Debug.Log("MAIN Post Render");
        
        //RenderTexture.ReleaseTemporary(renderTexture);
    }*/

    void Update()
    {
        int x = (int)(transform.position.x / waterRuntime.chunkSize);
        int z = (int)(transform.position.z / waterRuntime.chunkSize);

        if (z >= waterRuntime.getAllChunks().Length || x >= waterRuntime.getAllChunks()[0].Length)
        {
            occupancyRate = 0;
            return;
        }

        WaterRuntime.Chunk currentChunk = waterRuntime.getAllChunks()[z][x];

        if (currentChunk.hasBlocked)
            return;

        if (transform.position.y + waterHeightOffset < currentChunk.chunk.transform.position.y)
        {
            occupancyRate = Mathf.Lerp(occupancyRate, 1, Time.deltaTime * 3f);
        }
        else
        {
            if (occupancyRate > 0.001f)
            {
                occupancyRate = Mathf.Lerp(occupancyRate, 0, Time.deltaTime * 3f);
            }
        }

        waterMaterial.SetFloat("_OccupancyRate", occupancyRate);
        //waterMaterial.SetTexture("_MainTex", tempRenderTexture); // Передаём текстуру в шейдер
    }
    
    private void OnDestroy()
    {
        // Clean up the RenderTexture when done
        if (commandBuffer1 != null)
        {
            mainCamera.RemoveCommandBuffer(CameraEvent.AfterImageEffects, commandBuffer1);
            commandBuffer1.Release();
        }
        if (commandBuffer2 != null)
        {
            mainCamera.RemoveCommandBuffer(CameraEvent.AfterImageEffects, commandBuffer2);
            commandBuffer2.Release();
        }
        if (renderTexture != null)
        {
            renderTexture.Release();
        }
    }

    /*private void OnDestroy()
    {
        if (underwaterBuffer != null)
        {
            mainCamera.RemoveCommandBuffer(CameraEvent.AfterImageEffects, underwaterBuffer);
            underwaterBuffer.Release();
        }

        if (tempRenderTexture != null)
        {
            tempRenderTexture.Release();
            Destroy(tempRenderTexture);
        }
    }*/
}
