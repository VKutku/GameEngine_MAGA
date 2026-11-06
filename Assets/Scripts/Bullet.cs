using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bullet : MonoBehaviour
{
    [Header("Bullet Settings")]
    [SerializeField] private float speed = 40f;
    [Tooltip("Merminin hiçbir şeye çarpmazsa kaç saniye sonra kaybolacağı")]
    [SerializeField] private float lifeTime = 3f;

    private Rigidbody rb;
    private Coroutine deactivateCoroutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }


    private void OnEnable()
    {
       
        rb.linearVelocity = transform.forward * speed;
      
        deactivateCoroutine = StartCoroutine(DeactivateRoutine());
    }

   
    private void OnDisable()
    {
       
        if (deactivateCoroutine != null)
        {
            StopCoroutine(deactivateCoroutine);
            deactivateCoroutine = null;
        }

       
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

   
    private IEnumerator DeactivateRoutine()
    {
        yield return new WaitForSeconds(lifeTime);
        gameObject.SetActive(false); 
    }

  
    private void OnTriggerEnter(Collider other)
    {
      
        if (other.CompareTag("Player")) return;

       
        gameObject.SetActive(false);
    }
}