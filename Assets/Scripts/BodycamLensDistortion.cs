
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class BodycamLensDistortion : MonoBehaviour
{
    [Header("References")]
    public Transform playerCamera;
    public Volume postProcessVolume;

    [Header("Lens Distortion")]
    [Range(-1f, 1f)]
    public float baseIntensity = -0.12f;

    [Range(-1f, 1f)]
    public float maxIntensity = -0.25f;

    [Range(0f, 1f)]
    public float baseScale = 1f;

    [Range(0f, 1f)]
    public float smoothness = 0.15f;

    [Header("Look Movement")]
    public float lookInfluence = 0.003f;
    public float lookSmoothSpeed = 4f;

    [Header("Physical Movement")]
    public float movementInfluence = 0.08f;
    public float movementSmoothSpeed = 3f;

    private LensDistortion lensDistortion;

    private Vector3 lastPosition;
    private Quaternion lastRotation;

    private float currentIntensity;
    private float targetIntensity;

    void Start()
    {
        if (postProcessVolume == null ||
            playerCamera == null)
        {
            Debug.LogError("Bodycam Lens Distortion references missing!");
            enabled = false;
            return;
        }

        if (!postProcessVolume.profile.TryGet(
            out lensDistortion))
        {
            Debug.LogError("No Lens Distortion found in Volume!");
            enabled = false;
            return;
        }

        lastPosition = playerCamera.position;
        lastRotation = playerCamera.rotation;

        currentIntensity = baseIntensity;

        lensDistortion.intensity.overrideState = true;
        lensDistortion.scale.overrideState = true;

        lensDistortion.intensity.value = baseIntensity;
        lensDistortion.scale.value = baseScale;
    }

    void LateUpdate()
    {
        if (lensDistortion == null) return;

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

        // Calculate look intensity
        float lookAmount =
            (Mathf.Abs(yaw) + Mathf.Abs(pitch))
            * lookInfluence;

        // Detect physical movement
        float movement = Vector3.Distance(
            playerCamera.position,
            lastPosition
        );

        // Calculate target distortion
        targetIntensity = Mathf.Clamp(
            baseIntensity -
            lookAmount -
            movement * movementInfluence,
            maxIntensity,
            baseIntensity
        );

        // Smooth distortion
        currentIntensity = Mathf.Lerp(
            currentIntensity,
            targetIntensity,
            Time.deltaTime * movementSmoothSpeed
        );

        lensDistortion.intensity.value =
            currentIntensity;

        // Update previous frame
        lastPosition = playerCamera.position;
        lastRotation = playerCamera.rotation;
    }
}
