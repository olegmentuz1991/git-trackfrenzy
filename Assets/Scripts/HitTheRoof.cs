using UnityEngine;

public class HitTheRoof : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    private void OnTriggerEnter(Collider other)
    {
        GameManager.instance.HitTheRoof();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
