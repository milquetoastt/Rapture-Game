using UnityEngine;
[DefaultExecutionOrder(100)]
//so this script runs after squash and stretch
public class HaloFollower : MonoBehaviour
{
    private SpriteRenderer spr;
    
    [Header("target")]
    [SerializeField] Transform anchor;
    [SerializeField] WraithController player;
    [SerializeField] Vector2 offset = new Vector2(0f, 0.25f);

    [Header("spring")]
    [SerializeField] float frequency = 4f;
    [SerializeField] float damping = 0.68f;
    [SerializeField] float maxDistance = 0.5f;

    [Header("tilt")]
    [SerializeField] float tiltPerUnit = 50f;
    [SerializeField] float maxTilt = 20f;
    [SerializeField] float tiltFrequency = 5f;
    [SerializeField] float tiltDamping = 0.5f;

    [Header("bob")]
    [SerializeField] float bobAmplitude = 0.03f;
    [SerializeField] float bobSpeed = 0.8f;

    Vector2 pos, vel;
    float angle, angVel;

    void Start()
    {
        if (!player) player = WraithController.instance;
        spr = GetComponent<SpriteRenderer>();
        Snap();
    }

    public void Snap()
    {
        pos = Target();
        vel = Vector2.zero;
        angle = angVel = 0f;
    }

    Vector2 Target()
    {
        Vector2 o = player.FacingRight ? offset : new Vector2(-offset.x, offset.y);
        if(player.FacingRight) spr.flipX = false;
        else spr.flipX = true;
        float bob = Mathf.Sin(Time.time * bobSpeed * 2f * Mathf.PI) * bobAmplitude;
        return (Vector2)anchor.position + o + Vector2.up * bob;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        Vector2 target = Target();

        pos += (vel += Spring(target - pos, vel, frequency, damping) * dt) * dt;
        pos = target + Vector2.ClampMagnitude(pos - target, maxDistance);

        float targetAngle = Mathf.Clamp((target.x - pos.x) * tiltPerUnit, -maxTilt, maxTilt);
        angle += (angVel += Spring(targetAngle - angle, angVel, tiltFrequency, tiltDamping) * dt) * dt;

        transform.SetPositionAndRotation(new Vector3(pos.x, pos.y, transform.position.z), Quaternion.Euler(0f, 0f, angle));
    }

    static Vector2 Spring(Vector2 offset, Vector2 velocity, float freq, float damp)
    {
        float w = 2f * Mathf.PI * freq;
        return w * w * offset - 2f * damp * w * velocity;
    }

    static float Spring(float offset, float velocity, float freq, float damp)
    {
        float w = 2f * Mathf.PI * freq;
        return w * w * offset - 2f * damp * w * velocity;
    }
}