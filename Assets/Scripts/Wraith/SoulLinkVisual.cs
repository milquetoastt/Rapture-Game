using UnityEngine;
using System;

public class SoulLinkVisual : MonoBehaviour
{
    public SpriteRenderer sr;
    public float extendSpeed = 60f; // units per second

    private Transform origin;
    private Collider2D target;
    private Action onReached;
    private float length;
    private float height;
    private bool reached;

    public void Init(Transform origin, Collider2D target, Action onReached = null)
    {
        this.origin = origin;
        this.target = target;
        this.onReached = onReached;
        length = 0f;
        reached = false;
        height = sr.sprite.bounds.size.y; // native sprite height

        transform.position = origin.position;
        sr.size = new Vector2(0f, height);
    }

    private void LateUpdate()
    {
        // target or player gone: nothing to connect
        if (origin == null || target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 start = origin.position;
        Vector2 end = target.bounds.center;
        Vector2 toTarget = end - start;
        float dist = toTarget.magnitude;

        if (!reached)
        {
            length = Mathf.MoveTowards(length, dist, extendSpeed * Time.deltaTime);
            if (length >= dist)
            {
                //
                reached = true;
                
                onReached?.Invoke();
                if (this == null) return;
            }
        }
        else
        {
            length = dist;
        }

        transform.position = start;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg);
        sr.size = new Vector2(length / transform.lossyScale.x, height);
    }
}