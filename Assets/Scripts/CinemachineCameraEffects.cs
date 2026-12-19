using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal; 

public class CinemachineCameraEffects : MonoBehaviour
{
    public Transform player;
    [Header("port pull dutch")]
    public float maxAngle = -45f;
    private bool isDutching = false;
    public AnimationCurve curve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public float duration = 1.5f;
    public float elapsed;
    private float dutchStart;
    private float dutchTarget;
    public Volume globalVolume;
    private Bloom bloom;
    private ChromaticAberration cAberration;
    public float defaultAberrationIntensity = 0.195f;
    
    [Header("screen shake")]
    public float shakeDuration = 0f;
    public float shakeMagnitude = 0.2f;
    public float shakeFrequency = 25f;

    private Unity.Cinemachine.CinemachineVirtualCamera vcam;
    private Unity.Cinemachine.CinemachineFramingTransposer framing;
    

    private float currentShakeTime;
    private float currentShakeMagnitude;
    private Vector3 appliedShake;
    public static CinemachineCameraEffects instance;

    void Awake()
    {
        vcam = GetComponent<Unity.Cinemachine.CinemachineVirtualCamera>();
        framing = vcam.GetCinemachineComponent<Unity.Cinemachine.CinemachineFramingTransposer>();

        if (player == null && WraithController.instance != null)
        {
            Debug.Log("finding player");
            player = WraithController.instance.transform;
        }
        if (globalVolume.profile.TryGet(out cAberration))
        {
            cAberration.intensity.overrideState = true;
        }
        instance = this;
    }

    void LateUpdate()
    {
        if (isDutching)
        {
            elapsed += Time.deltaTime;
            float linearT = Mathf.Clamp01(elapsed / duration);
            float curvedT = curve.Evaluate(linearT);
            vcam.m_Lens.Dutch = Mathf.LerpUnclamped(dutchStart, dutchTarget, curvedT);
            cAberration.intensity.value = Mathf.LerpUnclamped(defaultAberrationIntensity, 1f, curvedT);

            if (linearT >= 1f) isDutching = false;
        }

        if (framing == null) return;

        Vector3 shakeOffset = Vector3.zero;

        if (currentShakeTime > 0)
        {
            float damper = currentShakeTime / shakeDuration;

            float shakeX = (Mathf.PerlinNoise(Time.time * shakeFrequency, 0f) - 0.5f) * 2f;
            float shakeY = (Mathf.PerlinNoise(0f, Time.time * shakeFrequency) - 0.5f) * 2f;

            shakeOffset = new Vector3(shakeX, shakeY, 0f) * currentShakeMagnitude * damper;

            currentShakeTime -= Time.deltaTime;
        }

        framing.m_TrackedObjectOffset += shakeOffset - appliedShake;
        appliedShake = shakeOffset;
    }

    void OnDisable()
    {
        if (framing != null)
            framing.m_TrackedObjectOffset -= appliedShake;

        appliedShake = Vector3.zero;
        currentShakeTime = 0f;
    }

    public void ShakeCamera(float duration, float magnitude)
    {
        shakeDuration = duration;
        currentShakeTime = duration;
        currentShakeMagnitude = magnitude;
    }

    // full maxAngle when port is directly right, opposite when left, none when above/below
    public void PortPullDutchTilt(Vector3 playerPos, Vector3 portPos)
    {
        Vector3 direction = portPos - playerPos;

        float angle = Mathf.Atan2(direction.y, direction.x);
        StartDutch(maxAngle * Mathf.Cos(angle));
    }

    public void ResetDutchTilt()
    {
        StartDutch(0f);
    }

    private void StartDutch(float target)
    {
        dutchStart = vcam.m_Lens.Dutch;
        dutchTarget = target;
        elapsed = 0f;
        isDutching = true;
    }
}