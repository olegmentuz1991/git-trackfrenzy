using UnityEngine;

public class Loot : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            GameManager.instance.CollectCoins();

            var col = GetComponent<Collider>();
            col.enabled = false; // чтобы больше не триггерилась

            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity = true;

            rb.AddForce(Vector3.up * 26f, ForceMode.Impulse); // ← сила подбирается

            Destroy(gameObject, 1f);
        }
    }
}
