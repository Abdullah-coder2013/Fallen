using UnityEngine;

public class ColliderBridge : MonoBehaviour
{
    ColliderListener _listener;
    public void Initialize(ColliderListener l)
    {
        _listener = l;
    }
    void OnCollisionEnter2D(Collision2D collision)
    {
        _listener.OnCollisionEnter2D(collision);
    }
    void OnCollisionExit2D(Collision2D other)
    {
        _listener.OnCollisionExit2D(other);
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        _listener.OnTriggerEnter2D(other);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        _listener.OnTriggerExit2D(other);
    }
}
