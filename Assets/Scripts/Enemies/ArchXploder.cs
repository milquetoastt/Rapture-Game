using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ArchXploder : EnemyBase
{

    public float timeBetweenMarkers = .75f;
    public int numMarkers = 1;
    public float castExplodeTime = .75f;
    public int numXplosions = 1;
    
    public float castCooldown = 3f;
    public bool isCasting = false;
    private float timer;
    public Animator chargeAnim;

    public GameObject marker;
    private List<MarkerXploder> markers = new List<MarkerXploder>();
    
    void Update()
    {
        timer += Time.deltaTime;
        if (alerted && timer >= castCooldown && !isCasting)
        {
            isCasting = true;
            StartCoroutine(CastSpell());
        }
        CheckForPlayer();
    }

    private IEnumerator CastSpell()
    {
        //Debug.Log("CastSpell started");

        for (int i = 0; i < numMarkers; i++)
        {
            yield return new WaitForSeconds(timeBetweenMarkers);
            chargeAnim.SetTrigger("Charge");

            //Debug.Log("spawning marker");
            GameObject markerObj = Instantiate(marker, WraithController.instance.transform.position, Quaternion.identity);
            MarkerXploder mark = markerObj.GetComponent<MarkerXploder>();

            //Debug.Log("marker added");
            markers.Add(mark);
        }
    
        yield return new WaitForSeconds(castExplodeTime);
    
        foreach (MarkerXploder mark in markers)
        {
            if (mark == null)
            {
                //Debug.LogError("marker in list is null");
                continue;
            }

            //Debug.Log("calling detonate");
            mark.Detonate();
            chargeAnim.SetTrigger("Detonate");
        }

        markers.Clear();
        timer = 0;
        isCasting = false;
    }
    
    protected virtual void CheckForPlayer()
    {

        float dist = Vector2.Distance(transform.position, WraithController.instance.transform.position);

        if (dist <= detectionRadius)
        {
            alerted = true;
        }
    }
}
