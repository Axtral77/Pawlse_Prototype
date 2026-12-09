using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Keeps ShelterExterior and ShelterInterior scenes locked to clean 2D Orthographic projection,
/// confines CinemachineCamera strictly to the shelter background bounds, and clamps PlayerMovement.
/// </summary>
public class ShelterSceneController : MonoBehaviour
{
    [Header("Scene Bounds")]
    [SerializeField] private SpriteRenderer backgroundRenderer;
    [SerializeField] private PolygonCollider2D cameraBoundsCollider;
    [SerializeField] private float minX = -19.69f;
    [SerializeField] private float maxX = 19.69f;
    [SerializeField] private float minY = -7.10f;
    [SerializeField] private float maxY = 15.05f;
    [SerializeField] private float playerHorizontalMargin = 1.1f;

    [Header("2D Camera Settings")]
    [SerializeField] private float orthoSize = 5.5f;
    [SerializeField] private Color cameraBackgroundColor = new Color32(0x1E, 0x33, 0x1A, 0xFF);
    [SerializeField] private Vector3 followOffset2D = new Vector3(0f, 1.0f, -10f);

    private Camera cachedMainCam;
    private CinemachineCamera cachedCmCam;

    public void Configure(
        SpriteRenderer bgRenderer,
        PolygonCollider2D boundsPoly,
        float leftX,
        float rightX,
        float bottomY,
        float topY,
        float cameraOrthoSize,
        Color bgColor,
        Vector3 followOffset)
    {
        backgroundRenderer = bgRenderer;
        cameraBoundsCollider = boundsPoly;
        minX = leftX;
        maxX = rightX;
        minY = bottomY;
        maxY = topY;
        orthoSize = cameraOrthoSize;
        cameraBackgroundColor = bgColor;
        followOffset2D = followOffset;
    }

    private void Start()
    {
        Apply2DCameraAndBounds();
    }

    private void LateUpdate()
    {
        if (cachedCmCam != null && cachedCmCam.transform.rotation != Quaternion.identity)
        {
            cachedCmCam.transform.rotation = Quaternion.identity;
        }

        if (cachedMainCam != null)
        {
            if (cachedMainCam.transform.rotation != Quaternion.identity)
                cachedMainCam.transform.rotation = Quaternion.identity;

            if (!cachedMainCam.orthographic)
                cachedMainCam.orthographic = true;
        }
    }

    public void Apply2DCameraAndBounds()
    {
        if (backgroundRenderer != null && backgroundRenderer.sprite != null)
        {
            Bounds b = backgroundRenderer.bounds;
            minX = b.min.x;
            maxX = b.max.x;
            minY = b.min.y;
            maxY = b.max.y;
        }

        cachedMainCam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cachedMainCam != null)
        {
            cachedMainCam.orthographic = true;
            cachedMainCam.orthographicSize = orthoSize;
            cachedMainCam.rect = new Rect(0f, 0f, 1f, 1f);
            cachedMainCam.backgroundColor = cameraBackgroundColor;
            cachedMainCam.transform.rotation = Quaternion.identity;
            cachedMainCam.transform.localScale = Vector3.one;
        }

        cachedCmCam = Object.FindAnyObjectByType<CinemachineCamera>();
        if (cachedCmCam != null)
        {
            cachedCmCam.transform.rotation = Quaternion.identity;
            cachedCmCam.transform.localScale = Vector3.one;

            CinemachineRotationComposer rot = cachedCmCam.GetComponent<CinemachineRotationComposer>();
            if (rot != null) rot.enabled = false;

            CinemachineFollow follow = cachedCmCam.GetComponent<CinemachineFollow>();
            if (follow != null) follow.FollowOffset = followOffset2D;

            var lens = cachedCmCam.Lens;
            lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            lens.OrthographicSize = orthoSize;
            lens.Dutch = 0f;
            cachedCmCam.Lens = lens;

            if (cameraBoundsCollider != null)
            {
                cameraBoundsCollider.SetPath(0, new Vector2[]
                {
                    new Vector2(minX, minY),
                    new Vector2(maxX, minY),
                    new Vector2(maxX, maxY),
                    new Vector2(minX, maxY)
                });

                CinemachineConfiner2D confiner = cachedCmCam.GetComponent<CinemachineConfiner2D>();
                if (confiner == null)
                {
                    confiner = cachedCmCam.gameObject.AddComponent<CinemachineConfiner2D>();
                }
                confiner.BoundingShape2D = cameraBoundsCollider;
                confiner.Damping = 0f;
                confiner.InvalidateBoundingShapeCache();
            }
        }

        PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
        if (player != null)
        {
            player.SetHorizontalBounds(minX + playerHorizontalMargin, maxX - playerHorizontalMargin);
        }
    }
}
