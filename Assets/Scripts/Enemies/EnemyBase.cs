using UnityEngine;
using System.Collections;

public class EnemyBase : MonoBehaviour
{
    [Header("stats")]
    public int hp = 30;
    public int contactDamage = 10;
    public Animator anim;
    public Rigidbody2D rb;
    [Header("detection")]
    public float detectionRadius = 6f;
    public bool alerted = false;
    private SpriteRenderer spr;
    
    [Header("unravel")]
    public bool isLinked = false;
    private bool isUnraveling = false;
    private Coroutine unravelCoroutine;
    public Animator unravelAnim;

    protected bool isDead = false;
    public bool IsDead => isDead;

    public bool spriteFacesRight = true;
    protected virtual void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        spr = GetComponent<SpriteRenderer>();
    }

    protected void FaceDirection(float dirX)
    {
        if (spr == null || Mathf.Approximately(dirX, 0f)) return;

        bool wantRight = dirX > 0f;
        spr.flipX = (wantRight != spriteFacesRight);
    }

    // trigger collider on this gameobject that deals contact damage
    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            WraithController.instance.TakeHit(contactDamage, 2f, transform.position);
        }
    }

    protected virtual void CheckForPlayer()
    {

        float dist = Vector2.Distance(transform.position, WraithController.instance.transform.position);

        if (dist <= detectionRadius)
        {
            alerted = true;
        }
    }

    public virtual void SetLink(bool linkStatus)
    {
        // dead enemies can't start unraveling, but can still be unlinked
        if (isDead && linkStatus) return;

        isLinked = linkStatus;
        
        //if link is established, start unravelCoroutine
        if (linkStatus && unravelCoroutine == null)
        {
            isUnraveling = true;
            Debug.Log("starting unravel routine");
            unravelCoroutine = StartCoroutine(UnravelTickDamage());
            
        }
        
        // if link is broken, stop unraveling, stop coroutine for 
        // unravel damage, and maybe play an animation or smth idk *shrug*
        if (!linkStatus)
        {
            if (unravelCoroutine != null)
            {
                StopCoroutine(unravelCoroutine);
                unravelCoroutine = null;
                Debug.Log("stopped coroutine");
            }
            isUnraveling = false;
        }
    }

    private IEnumerator UnravelTickDamage()
    {
        //windup for 1 sec
        Debug.Log("hp: " + hp);
        Debug.Log("establishing unravel with enemy");
        //yield return new WaitForSeconds(1f);
        
        //start dealing damage
        while (isUnraveling)
        {
            
            hp -= 10;
            unravelAnim.SetTrigger("Hurt");
            Debug.Log("hp: " + hp);
            if (hp <= 0)
            {
                Die();
                unravelCoroutine = null;
                yield break;
            }
            yield return new WaitForSeconds(1f);
        }
    }

    protected virtual void Die()
    {
        if (isDead) return;
        isDead = true;
        isUnraveling = false;
        anim.SetTrigger("Die");
    }
    
    void DestroySelf()
    {
        Destroy(gameObject);
    }
}