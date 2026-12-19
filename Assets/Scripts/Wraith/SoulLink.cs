using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

public class SoulLink : MonoBehaviour
{
    public float lengthOfLink = 15f;
    public float angleOfLink = 30f;
    public float linkCooldown = 1f;
    public int maxLinks = 3;
    public Transform indicatorOrigin;
    
    [Header("visual")]
    public SoulLinkVisual linkVisualPrefab;
    public float connectHoldTime = 0.3f;
    public float linkPauseTime;
    
    public class Link
    {
        public GameObject target;
        
        public Collider2D targetCollider;
        public SoulLinkVisual visual;
        public EnemyBase enemy;

        public Link(GameObject target, Collider2D targetCollider)
        {
            this.target = target;
            this.targetCollider = targetCollider;
        }
    }

    public List<string> linkableTags = new List<string>{};
    public List<Collider2D> candidates = new List<Collider2D>();
    public List<Link> links = new List<Link>();
    public LayerMask sightMask;

    public UnityEvent<GameObject> onLinkCreated;
    public UnityEvent<GameObject> onLinkBroken;

    private Transform wraith;
    private Dictionary<Collider2D, float> cooldowns = new Dictionary<Collider2D, float>();
    private HashSet<Collider2D> pendingPorts = new HashSet<Collider2D>();

    void Start()
    {
        wraith = WraithController.instance.transform;
    }

    void Update()
    {
        MaintainLinks();
    }

    // ----- LINK CREATION -----

    public void LookForTarget()
    {
        Debug.Log("Looking for soul link");
        candidates.RemoveAll(c => c == null);
        pendingPorts.RemoveWhere(c => c == null);

        foreach (Collider2D candidate in candidates)
        {
            if (links.Count >= maxLinks) break;
            if (IsLinked(candidate) || IsOnCooldown(candidate)) continue;
            if (candidate.TryGetComponent(out EnemyBase deadCheck) && deadCheck.IsDead) continue;

            if (InRange(candidate) && InAngle(candidate) && HasLineOfSight(candidate))
            {
                WraithController.instance.indicatorCanMove = false;
                CreateLink(candidate);
            }
        }
    }

    void CreateLink(Collider2D target)
    {
        SoulLinkVisual visual = Instantiate(linkVisualPrefab);

        if (target.TryGetComponent(out LinkablePort port))
        {
            
            Rigidbody2D wraithRB = wraith.GetComponent<Rigidbody2D>();
            wraithRB.linearVelocity = wraithRB.linearVelocity / 2;
            
            //JuiceManager.instance.PauseTime(linkPauseTime);
            pendingPorts.Add(target);
            visual.Init(indicatorOrigin, target, () => StartCoroutine(PortConnectRoutine(target, port, visual)));
            
            return;
        }

        Link link = new Link(target.gameObject, target);
        link.visual = visual;
        target.TryGetComponent(out link.enemy);

        // damage starts once the visual actually reaches the enemy
        visual.Init(indicatorOrigin, target, () =>
        {
            WraithController.instance.LockInput(connectHoldTime);
            if (link.enemy != null)
                link.enemy.SetLink(true);
        });
        links.Add(link);

        Debug.Log("Soul link created: " + target.gameObject.name);
        onLinkCreated?.Invoke(target.gameObject);
    }

    // link reached the port: activate immediately, then hold the link + lock movement, then remove the link
    IEnumerator PortConnectRoutine(Collider2D target, LinkablePort port, SoulLinkVisual visual)
    {
        Debug.Log("activating port");
        JuiceManager.instance.PauseTime(.25f);
        if (port != null) port.ActivatePort();
        WraithController.instance.LockInput(connectHoldTime);

        yield return new WaitForSeconds(connectHoldTime);
        

        pendingPorts.Remove(target);
        if (visual != null) Destroy(visual.gameObject);
    }

    bool IsLinked(Collider2D target)
    {
        if (pendingPorts.Contains(target)) return true;
        foreach (Link link in links)
            if (link.target == target.gameObject) return true;
        return false;
    }

    bool IsOnCooldown(Collider2D target)
    {
        return cooldowns.TryGetValue(target, out float readyTime) && Time.time < readyTime;
    }

    // ----- LINK MAINTENANCE -----

    void MaintainLinks()
    {
        for (int i = links.Count - 1; i >= 0; i--)
        {
            Link link = links[i];
            if (link.target == null
                || (link.enemy != null && link.enemy.IsDead)
                || !InRange(link.targetCollider)
                || !HasLineOfSight(link.targetCollider))
                BreakLink(i);
        }
    }

    void BreakLink(int index)
    {
        Link link = links[index];
        if (link.enemy != null)
            link.enemy.SetLink(false);
        links.RemoveAt(index);

        if (link.visual != null)
        {
            // broke before reaching: onReached never fires, so no input lock will unfreeze the indicator
            if (!link.visual.Reached)
                WraithController.instance.indicatorCanMove = true;
            Destroy(link.visual.gameObject);
        }

        if (link.targetCollider != null)
        {
            cooldowns[link.targetCollider] = Time.time + linkCooldown;
            Debug.Log("Soul link broken: " + link.target.name);
        }

        onLinkBroken?.Invoke(link.target);
    }

    // ----- CANDIDATE SELECTION -----

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (candidates.Contains(collision)) return;

        foreach (string tag in linkableTags)
        {
            if (collision.CompareTag(tag))
            {
                candidates.Add(collision);
                break;
            }
        }
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        candidates.Remove(collision);
    }

    // ----- CHECKS -----

    bool InRange(Collider2D target)
    {
        if (wraith == null)
            return false;
        Vector2 toTarget = (Vector2)target.bounds.center - (Vector2)wraith.position;
        return toTarget.sqrMagnitude <= lengthOfLink * lengthOfLink;
    }

    bool InAngle(Collider2D target)
    {
        if (wraith == null) return false;
        Vector2 facing = transform.parent.up;
        Vector2 toTarget = (Vector2)target.bounds.center - (Vector2)wraith.position;
        return Vector2.Angle(facing, toTarget) <= angleOfLink;
    }

    bool HasLineOfSight(Collider2D target)
    {
        if (wraith == null) return false;
        Vector2 origin = wraith.position;
        Vector2 dir = (Vector2)target.bounds.center - origin;
        RaycastHit2D hit = Physics2D.Raycast(origin, dir, dir.magnitude + 0.1f, sightMask);

        
        Debug.DrawLine(origin, origin + dir, Color.red, 1f);

        return hit.collider == target;
    }

    // ----- DEBUG -----

    void OnDrawGizmosSelected()
    {
        Transform origin = wraith != null ? wraith : transform;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(origin.position, lengthOfLink);

        Gizmos.color = Color.green;
        foreach (Link link in links)
            if (link.target != null)
                Gizmos.DrawLine(origin.position, link.targetCollider.bounds.center);
    }
}