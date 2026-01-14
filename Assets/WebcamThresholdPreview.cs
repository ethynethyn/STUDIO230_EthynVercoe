using UnityEngine;

public class WebcamThresholdPreview : MonoBehaviour
{
    [Header("Webcam")]
    public int width = 640;
    public int height = 480;
    public int fps = 30;

    [Header("Thresholding")]
    [Range(0, 255)]
    public int threshold = 100;

    [Header("Debug")]
    public bool showRawFeed = false;

    WebCamTexture webcam;
    Texture2D processedTexture;
    Renderer quadRenderer;

    void Start()
    {
        quadRenderer = GetComponent<Renderer>();

        webcam = new WebCamTexture(width, height, fps);
        webcam.Play();

        processedTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
        processedTexture.filterMode = FilterMode.Point;

        quadRenderer.material.mainTexture = processedTexture;
    }

    void Update()
    {
        if (!webcam.isPlaying || webcam.width < 100)
            return;

        Color32[] pixels = webcam.GetPixels32();

        for (int i = 0; i < pixels.Length; i++)
        {
            if (showRawFeed)
            {
                // Just display raw webcam
                continue;
            }

            byte gray = (byte)((pixels[i].r + pixels[i].g + pixels[i].b) / 3);
            byte value = (gray < threshold) ? (byte)0 : (byte)255;

            pixels[i] = new Color32(value, value, value, 255);
        }

        processedTexture.SetPixels32(pixels);
        processedTexture.Apply();
    }

    void OnDisable()
    {
        if (webcam != null)
            webcam.Stop();
    }
}
