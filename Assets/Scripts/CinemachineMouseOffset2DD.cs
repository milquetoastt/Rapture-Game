using UnityEngine;


public class CinemachineMouseOffset2D : MonoBehaviour
{
    public Transform player;
    public Camera mainCam;
    
    public bool mouseInfluenceInUse = false;
    [Header("feel")]
    public float maxOffset = 2.5f;
    public float mouseInfluence = 0.35f;
    public float smoothTime = 0.12f;
    public float yMouseInfluence = 0.15f;

    private Unity.Cinemachine.CinemachineVirtualCamera vcam;
    private Unity.Cinemachine.CinemachineFramingTransposer framing;
    private Vector3 offsetVel;
    private Vector3 currentOffset;
    private Vector3 appliedOffset;


    void Awake()
    {
        vcam = GetComponent<Unity.Cinemachine.CinemachineVirtualCamera>();
        framing = vcam.GetCinemachineComponent<Unity.Cinemachine.CinemachineFramingTransposer>();

        if (mainCam == null)
        {
            Debug.Log("finding camera");
            mainCam = Camera.main;
        }

        if (player == null && WraithController.instance != null)
        {
            Debug.Log("finding player");
            player = WraithController.instance.transform;
        }
    }
    
    void Start()
    {
        if (vcam == null)
            vcam = GetComponent<Unity.Cinemachine.CinemachineVirtualCamera>();

        if (vcam.Follow == null && WraithController.instance != null)
        {
            vcam.Follow = WraithController.instance.transform;
        }
    }

    void LateUpdate()
    {
        if (framing == null) return;

        Vector3 targetOffset = Vector3.zero;

        if (mouseInfluenceInUse && player && mainCam)
        {
            // mouse position in world
            Vector3 mouseWorld = mainCam.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = player.position.z;

            // direction from player to mouse
            Vector3 toMouse = mouseWorld - player.position;

            targetOffset = new Vector3(toMouse.x * mouseInfluence, toMouse.y * yMouseInfluence, 0f);
            targetOffset = Vector3.ClampMagnitude(targetOffset, maxOffset);
        }

        currentOffset = Vector3.SmoothDamp(currentOffset, targetOffset, ref offsetVel, smoothTime);

        // only add our own part so shake isnt overwritten
        framing.m_TrackedObjectOffset += currentOffset - appliedOffset;
        appliedOffset = currentOffset;
    }

    void OnDisable()
    {
        if (framing != null)
            framing.m_TrackedObjectOffset -= appliedOffset;

        appliedOffset = Vector3.zero;
        currentOffset = Vector3.zero;
        offsetVel = Vector3.zero;
    }
}