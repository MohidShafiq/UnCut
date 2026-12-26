
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class BodycamVignette : MonoBehaviour
{
    [Header("References")]
    public Transform playerCamera;
    public Volume postProcessVolume;

    [Header("Vignette")]
    [Range(0f, 1f)]
    public float baseIntensity = 0.36f;

    [Range(0f, 1f)]
    public float maxIntensity = 0.48f;

    [Range(0f, 1f)]
    public float smoothness = 0.15f;

    [Header("Look Movement")]
    public float lookInfluence = 0.12f;
    public float lookSmoothSpeed = 4f;

    [Header("Movement")]
    public float movementInfluence = 0.04f;
    public float movementSmoothSpeed = 3f;

    private Vignette vignette;

    private Vector3 lastPosition;
    private Quaternion lastRotation;

    private Vector2 currentCenter = Vector2.zero;
    private Vector2 targetCenter = Vector2.zero;

    private float currentIntensity;

    void Start()
    {
        if (postProcessVolume == null ||
            playerCamera == null)
        {
            Debug.LogError("Bodycam Vignette references missing!");
            enabled = false;
            return;
        }

        if (!postProcessVolume.profile.TryGet(
            out vignette))
        {
            Debug.LogError("No Vignette found in Volume!");
            enabled = false;
            return;
        }

        lastPosition = playerCamera.position;
        lastRotation = playerCamera.rotation;

        currentIntensity = baseIntensity;

        vignette.center.overrideState = true;
        vignette.intensity.overrideState = true;
        vignette.smoothness.overrideState = true;

        vignette.smoothness.value = smoothness;
        vignette.rounded.value = true;
    }

    void LateUpdate()
    {
        if (vignette == null) return;

        // Detect camera rotation
        Quaternion rotationDifference =
            Quaternion.Inverse(lastRotation) *
            playerCamera.rotation;

        Vector3 rotationDelta =
            rotationDifference.eulerAngles;

        float yaw = Mathf.DeltaAngle(
            0f, rotationDelta.y);

        float pitch = Mathf.DeltaAngle(
            0f, rotationDelta.x);

        // Move vignette opposite to camera look
        targetCenter.x = Mathf.Clamp(
            0.5f - yaw * lookInfluence,
            0.25f, 0.75f);

        targetCenter.y = Mathf.Clamp(
            0.5f + pitch * lookInfluence,
            0.25f, 0.75f);

        // Smooth center movement
        currentCenter = Vector2.Lerp(
            currentCenter,
            targetCenter,
            Time.deltaTime * lookSmoothSpeed
        );

        vignette.center.value = currentCenter;

        // Detect physical camera movement
        float movement = Vector3.Distance(
            playerCamera.position,
            lastPosition
        );

        float targetIntensity = Mathf.Clamp(
            baseIntensity + movement * movementInfluence,
            baseIntensity,
            maxIntensity
        );

        currentIntensity = Mathf.Lerp(
            currentIntensity,
            targetIntensity,
            Time.deltaTime * movementSmoothSpeed
        );

        vignette.intensity.value = currentIntensity;

        // Update previous frame
        lastPosition = playerCamera.position;
        lastRotation = playerCamera.rotation;
    }
}
