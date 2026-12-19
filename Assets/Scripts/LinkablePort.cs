using UnityEngine;
using System.Collections;

public class LinkablePort : MonoBehaviour
{
    public bool canLink;
    [Header("Pull")]
    public bool pullTowards = false;
    public float pullStrength = 10f;
    public float shakeDuration = .75f, shakeMagnitude = 10f;
    public void ActivatePort()
    {
        Debug.Log("Activating port");
        if (pullTowards)
            PullPlayer();
    }

    private void PullPlayer()
    {
        Vector3 wraithPos = WraithController.instance.transform.position;
        Vector3 portPos = this.transform.position;
        StartCoroutine(DisableCollider());
        Rigidbody2D rb = WraithController.instance.GetComponent<Rigidbody2D>();
        Vector2 dir = (transform.position - WraithController.instance.transform.position).normalized;
        rb.linearVelocity = Vector2.zero;
        rb.AddForce(dir * pullStrength, ForceMode2D.Impulse);
        WraithController.instance.indicatorCanMove = true;
        
        CinemachineCameraEffects.instance.PortPullDutchTilt(wraithPos, portPos);
        WraithController.instance.JumpStarParticleCaller(false);
    }

    IEnumerator DisableCollider()
    {
        Collider2D selfCollider = GetComponent<Collider2D>();
        selfCollider.enabled = false;
        yield return new WaitForSeconds(.02f);
        CinemachineCameraEffects.instance.ShakeCamera(shakeDuration, shakeMagnitude);
        yield return new WaitForSeconds(2f);
        selfCollider.enabled = true;
    }
}
