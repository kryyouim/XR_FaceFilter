using UnityEngine;
using UnityEngine.UI;

namespace XRFaceFilter
{
    public sealed class LaptopWebcamFaceTracker : MonoBehaviour
    {
        [SerializeField] private RawImage cameraPreview;
        [SerializeField] private Transform faceAnchor;
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private bool mirrorPreview = true;
        [SerializeField] private int requestedWidth = 1280;
        [SerializeField] private int requestedHeight = 720;
        [SerializeField] private int requestedFps = 30;
        [SerializeField] private int sampleStride = 6;
        [SerializeField] private float smoothing = 22f;
        [SerializeField] private float scaleMultiplier = 2.45f;
        [SerializeField] private float minimumSkinPixels = 130f;
        [SerializeField] private float verticalOffset = 0.03f;
        [SerializeField] private float confidenceFadeSpeed = 5f;

        private WebCamTexture webcamTexture;
        private Color32[] pixels;
        private Vector3 targetPosition;
        private Vector3 targetScale = Vector3.one;
        private bool hasDetection;
        private float confidence;
        private Vector2 lastCenter = new Vector2(0.5f, 0.5f);

        private void Start()
        {
            StartCamera();
        }

        private void OnDestroy()
        {
            if (webcamTexture != null && webcamTexture.isPlaying)
            {
                webcamTexture.Stop();
            }
        }

        private void Update()
        {
            if (webcamTexture == null || !webcamTexture.didUpdateThisFrame || webcamTexture.width <= 16)
            {
                return;
            }

            DetectFaceLikeRegion();
            SmoothAnchor();
        }

        private void StartCamera()
        {
            if (WebCamTexture.devices.Length == 0)
            {
                Debug.LogWarning("No webcam found. Connect or enable a laptop camera, then press Play again.");
                return;
            }

            webcamTexture = new WebCamTexture(WebCamTexture.devices[0].name, requestedWidth, requestedHeight, requestedFps);
            webcamTexture.Play();

            if (cameraPreview != null)
            {
                cameraPreview.texture = webcamTexture;
                cameraPreview.uvRect = mirrorPreview ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
            }
        }

        private void DetectFaceLikeRegion()
        {
            pixels = webcamTexture.GetPixels32(pixels);
            var width = webcamTexture.width;
            var height = webcamTexture.height;

            var count = 0;
            var sumX = 0f;
            var sumY = 0f;
            var minX = width;
            var maxX = 0;
            var minY = height;
            var maxY = 0;

            var searchMinX = Mathf.RoundToInt(Mathf.Clamp01(lastCenter.x - 0.24f) * width);
            var searchMaxX = Mathf.RoundToInt(Mathf.Clamp01(lastCenter.x + 0.24f) * width);
            var searchMinY = Mathf.RoundToInt(Mathf.Clamp01(lastCenter.y - 0.28f) * height);
            var searchMaxY = Mathf.RoundToInt(Mathf.Clamp01(lastCenter.y + 0.28f) * height);

            if (confidence < 0.25f)
            {
                searchMinX = width / 6;
                searchMaxX = width * 5 / 6;
                searchMinY = height / 7;
                searchMaxY = height * 6 / 7;
            }

            for (var y = searchMinY; y < searchMaxY; y += sampleStride)
            {
                for (var x = searchMinX; x < searchMaxX; x += sampleStride)
                {
                    var pixel = pixels[y * width + x];
                    if (!LooksLikeSkin(pixel))
                    {
                        continue;
                    }

                    count++;
                    sumX += x;
                    sumY += y;
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            if (count < minimumSkinPixels)
            {
                hasDetection = false;
                confidence = Mathf.MoveTowards(confidence, 0f, Time.deltaTime * confidenceFadeSpeed);
                return;
            }

            var centerX = sumX / count / width;
            var centerY = sumY / count / height;
            lastCenter = Vector2.Lerp(lastCenter, new Vector2(centerX, centerY), confidence > 0.1f ? 0.4f : 1f);
            if (mirrorPreview)
            {
                centerX = 1f - centerX;
            }

            var detectedHeight = Mathf.Clamp01((maxY - minY) / (float)height);
            var orthographicHeight = sceneCamera != null ? sceneCamera.orthographicSize * 2f : 2f;
            var orthographicWidth = orthographicHeight * Screen.width / Mathf.Max(1f, Screen.height);

            targetPosition = new Vector3((centerX - 0.5f) * orthographicWidth, (centerY - 0.5f + verticalOffset) * orthographicHeight, 0f);
            var scale = Mathf.Clamp(detectedHeight * scaleMultiplier, 0.55f, 1.45f);
            targetScale = Vector3.one * scale;
            hasDetection = true;
            confidence = Mathf.MoveTowards(confidence, 1f, Time.deltaTime * confidenceFadeSpeed);
        }

        private void SmoothAnchor()
        {
            if (faceAnchor == null)
            {
                return;
            }

            if (!hasDetection)
            {
                targetPosition = Vector3.Lerp(targetPosition, Vector3.zero, Time.deltaTime * 1.5f);
                targetScale = Vector3.Lerp(targetScale, Vector3.one * 0.8f, Time.deltaTime * 1.5f);
            }

            var damp = Time.deltaTime * smoothing * Mathf.Lerp(0.45f, 1f, confidence);
            faceAnchor.localPosition = Vector3.Lerp(faceAnchor.localPosition, targetPosition, damp);
            faceAnchor.localScale = Vector3.Lerp(faceAnchor.localScale, targetScale, damp);
        }

        private static bool LooksLikeSkin(Color32 pixel)
        {
            var r = pixel.r;
            var g = pixel.g;
            var b = pixel.b;
            var max = Mathf.Max(r, Mathf.Max(g, b));
            var min = Mathf.Min(r, Mathf.Min(g, b));

            if (r > 95 && g > 40 && b > 20 && max - min > 15 && r > g && r > b && Mathf.Abs(r - g) > 12)
            {
                return true;
            }

            var y = 0.299f * r + 0.587f * g + 0.114f * b;
            var cb = 128f - 0.168736f * r - 0.331264f * g + 0.5f * b;
            var cr = 128f + 0.5f * r - 0.418688f * g - 0.081312f * b;
            return y > 55f && cb >= 77f && cb <= 135f && cr >= 133f && cr <= 180f;
        }
    }
}
